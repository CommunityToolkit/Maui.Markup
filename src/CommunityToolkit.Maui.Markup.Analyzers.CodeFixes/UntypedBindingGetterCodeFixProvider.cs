using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Simplification;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Fixes MCTM104: gives the getter's parameter its type, so the call binds the typed binding method that takes a BindingSource.
/// A fix is offered only when the changed call compiles and no longer uses an obsolete signature.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UntypedBindingGetterCodeFixProvider)), Shared]
public sealed class UntypedBindingGetterCodeFixProvider : CodeFixProvider
{
	public const string DiagnosticId = "MCTM104";
	public const string EquivalenceKey = "TypeTheGetterParameter";

	static readonly ImmutableArray<(string Getter, string TypeParameter)> getters =
	[
		("getter", "TBindingContext"),
		("getter", "TCommandBindingContext"),
		("parameterGetter", "TParameterBindingContext")
	];

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [DiagnosticId];

	// The batch fixer drops a fix whose new using directive lands where another fix adds a different one.
	public override FixAllProvider GetFixAllProvider()
		=> FixAllProvider.Create(static async (context, document, diagnostics) => await FixAsync(document, diagnostics, context.CancellationToken).ConfigureAwait(false) ?? document);

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		foreach (var diagnostic in context.Diagnostics)
		{
			var fixedDocument = await FixAsync(context.Document, [diagnostic], context.CancellationToken).ConfigureAwait(false);
			if (fixedDocument is not null)
			{
				context.RegisterCodeFix(CodeAction.Create(CodeFixResources.TypeTheGetterParameterTitle, _ => Task.FromResult(fixedDocument), EquivalenceKey), diagnostic);
			}
		}
	}

	// Returns null when no call can be fixed.
	static async Task<Document?> FixAsync(Document document, ImmutableArray<Diagnostic> diagnostics, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null)
		{
			return null;
		}

		var generator = SyntaxGenerator.GetGenerator(document);
		var fixes = new List<CallFix>();

		foreach (var diagnostic in diagnostics)
		{
			if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<InvocationExpressionSyntax>() is InvocationExpressionSyntax invocation
				&& semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol method
				&& FindUntypedGetters(invocation, method, generator).ToList() is { Count: > 0 } lambdas)
			{
				fixes.Add(new(invocation, method, lambdas, new SyntaxAnnotation(), CountErrors(semanticModel, invocation.Span, cancellationToken)));
			}
		}

		while (fixes.Count > 0)
		{
			var changedDocument = await ApplyAsync(document, root, fixes, addsUsings: true, cancellationToken).ConfigureAwait(false);
			var qualifiedDocument = await ApplyAsync(document, root, fixes, addsUsings: false, cancellationToken).ConfigureAwait(false);
			if (await changedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is SemanticModel importedModel
				&& await qualifiedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is SemanticModel qualifiedModel
				&& CountErrors(importedModel, span: null, cancellationToken) > CountErrors(qualifiedModel, span: null, cancellationToken))
			{
				// The new using directive made another name in the file ambiguous
				changedDocument = qualifiedDocument;
			}

			var changedRoot = await changedDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
			var changedModel = await changedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
			if (changedRoot is null || changedModel is null)
			{
				return null;
			}

			// A call that would still be obsolete or not compile keeps its warning, and the others are fixed without it.
			if (fixes.RemoveAll(fix => !IsFixed(changedRoot, changedModel, fix, cancellationToken)) is 0)
			{
				return changedDocument;
			}
		}

		return null;
	}

	static async Task<Document> ApplyAsync(Document document, SyntaxNode root, IReadOnlyList<CallFix> fixes, bool addsUsings, CancellationToken cancellationToken)
	{
		var lambdas = fixes.SelectMany(static fix => fix.Lambdas).ToDictionary(static lambda => (SyntaxNode)lambda.Lambda, static lambda => lambda.ParameterType);
		var invocations = fixes.ToDictionary(static fix => (SyntaxNode)fix.Invocation, static fix => fix.Annotation);

		var changedRoot = root.ReplaceNodes(invocations.Keys.Concat(lambdas.Keys), (original, rewritten) =>
		{
			if (invocations.TryGetValue(original, out var annotation))
			{
				return rewritten.WithAdditionalAnnotations(annotation);
			}

			return TypeParameter((LambdaExpressionSyntax)rewritten, lambdas[original]);
		});

		var changedDocument = document.WithSyntaxRoot(changedRoot);
		if (addsUsings)
		{
			changedDocument = await ImportAdder.AddImportsAsync(changedDocument, Simplifier.AddImportsAnnotation, cancellationToken: cancellationToken).ConfigureAwait(false);
		}

		return await Simplifier.ReduceAsync(changedDocument, Simplifier.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);
	}

	static bool IsFixed(SyntaxNode changedRoot, SemanticModel changedModel, CallFix fix, CancellationToken cancellationToken)
		=> changedRoot.GetAnnotatedNodes(fix.Annotation).FirstOrDefault() is InvocationExpressionSyntax invocation
			&& changedModel.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol method
			&& !IsUntypedGetterSignature(method)
			&& KeepsEachArgumentsParameter(fix, method)
			// The chain up to this call can have errors of its own, such as a name that doesn't exist yet.
			&& CountErrors(changedModel, invocation.Span, cancellationToken) <= fix.ErrorCount;

	// The typed methods have a converterParameter before stringFormat, so a string source passed by position could become the format.
	static bool KeepsEachArgumentsParameter(CallFix fix, IMethodSymbol changedMethod)
		=> fix.Invocation.ArgumentList.Arguments
			.Select(static (argument, position) => (argument, position))
			.All(item => item.argument.NameColon is not null
				|| string.Equals(fix.Method.Parameters[item.position].Name, changedMethod.Parameters[item.position].Name, StringComparison.Ordinal));

	// With TreatWarningsAsErrors, MCTM104 is an error too, and the one that a fix removes would hide a new error.
	static int CountErrors(SemanticModel semanticModel, TextSpan? span, CancellationToken cancellationToken)
		=> semanticModel.GetDiagnostics(span, cancellationToken).Count(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error && diagnostic.Id is not DiagnosticId);

	static bool IsUntypedGetterSignature(IMethodSymbol method)
		=> method.OriginalDefinition.GetAttributes().Any(static attribute => attribute.NamedArguments.Any(static argument => argument.Key is "DiagnosticId" && argument.Value.Value is DiagnosticId));

	static IEnumerable<(LambdaExpressionSyntax Lambda, TypeSyntax ParameterType)> FindUntypedGetters(InvocationExpressionSyntax invocation, IMethodSymbol method, SyntaxGenerator generator)
	{
		foreach (var (getterName, typeParameterName) in getters)
		{
			var typeParameterIndex = method.TypeParameters.Select(static typeParameter => typeParameter.Name).ToList().IndexOf(typeParameterName);
			if (typeParameterIndex < 0
				|| TypedBindingCall.FindArgument(invocation, method, getterName)?.Expression is not LambdaExpressionSyntax lambda
				|| !HasUntypedParameter(lambda))
			{
				continue;
			}

			var type = method.TypeArguments[typeParameterIndex];
			if (CanBeNamed(type))
			{
				var typeSyntax = (TypeSyntax)generator.TypeExpression(type.WithNullableAnnotation(NullableAnnotation.NotAnnotated));
				yield return (lambda, typeSyntax.WithAdditionalAnnotations(Simplifier.Annotation, Simplifier.AddImportsAnnotation));
			}
		}
	}

	static bool HasUntypedParameter(LambdaExpressionSyntax lambda) => lambda switch
	{
		SimpleLambdaExpressionSyntax => true,
		ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [{ Type: null }] } => true,
		_ => false
	};

	static bool CanBeNamed(ITypeSymbol type) => type switch
	{
		{ IsAnonymousType: true } => false,
		IArrayTypeSymbol array => CanBeNamed(array.ElementType),
		INamedTypeSymbol named => named.CanBeReferencedByName || named.IsTupleType || named.SpecialType is not SpecialType.None
			? named.TypeArguments.All(CanBeNamed)
			: false,
		_ => true
	};

	static LambdaExpressionSyntax TypeParameter(LambdaExpressionSyntax lambda, TypeSyntax parameterType)
	{
		var typeWithSpace = parameterType.WithTrailingTrivia(SyntaxFactory.Space);

		if (lambda is ParenthesizedLambdaExpressionSyntax parenthesized)
		{
			var untyped = parenthesized.ParameterList.Parameters[0];
			var typed = untyped
				.WithIdentifier(untyped.Identifier.WithLeadingTrivia())
				.WithType(typeWithSpace.WithLeadingTrivia(untyped.GetLeadingTrivia()));

			return parenthesized.ReplaceNode(untyped, typed);
		}

		var simple = (SimpleLambdaExpressionSyntax)lambda;
		var identifier = simple.Parameter.Identifier;
		var parameter = simple.Parameter
			.WithIdentifier(identifier.WithLeadingTrivia().WithTrailingTrivia())
			.WithType(typeWithSpace);

		// Tokens without trivia of their own are elastic, which would let the formatter move the lambda's line breaks.
		var parameterList = SyntaxFactory.ParameterList(
			SyntaxFactory.Token(identifier.LeadingTrivia, SyntaxKind.OpenParenToken, SyntaxFactory.TriviaList()),
			SyntaxFactory.SingletonSeparatedList(parameter),
			SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.CloseParenToken, identifier.TrailingTrivia));

		return SyntaxFactory.ParenthesizedLambdaExpression(simple.AttributeLists, simple.Modifiers, returnType: null, parameterList, simple.ArrowToken, simple.Block, simple.ExpressionBody);
	}

	readonly record struct CallFix(InvocationExpressionSyntax Invocation, IMethodSymbol Method, IReadOnlyList<(LambdaExpressionSyntax Lambda, TypeSyntax ParameterType)> Lambdas, SyntaxAnnotation Annotation, int ErrorCount);
}