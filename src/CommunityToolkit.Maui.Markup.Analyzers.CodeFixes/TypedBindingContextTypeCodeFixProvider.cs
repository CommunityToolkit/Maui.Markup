using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Simplification;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers two fixes for MCTM001 and MCTM002: change the binding's type to the BindingContext's type, or pass a relative source or an object in scope as the source to bind to.
/// A fix is offered only when the changed call compiles and the analyzer no longer reports it.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(TypedBindingContextTypeCodeFixProvider)), Shared]
public sealed class TypedBindingContextTypeCodeFixProvider : CodeFixProvider
{
	public const string ChangeBindingContextTypeEquivalenceKey = "ChangeBindingContextType";
	public const string PassSourceEquivalenceKeyPrefix = "PassSource_";

	// More candidates would bury the fix that changes the type, which is the right one most often.
	const int maximumSourceFixes = 3;

	static readonly SyntaxAnnotation changedInvocationAnnotation = new(nameof(changedInvocationAnnotation));

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [TypedBindingContextTypeAnalyzer.DiagnosticId, TypedBindingContextTypeAnalyzer.TemplateSubclassDiagnosticId];

	public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var cancellationToken = context.CancellationToken;
		var root = await context.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await context.Document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return;
		}

		foreach (var diagnostic in context.Diagnostics)
		{
			if (!diagnostic.Properties.TryGetValue(TypedBindingContextTypeAnalyzer.TypeParameterNameProperty, out var typeParameterName)
				|| typeParameterName is null
				|| !diagnostic.Properties.TryGetValue(TypedBindingContextTypeAnalyzer.BindingContextTypeIdProperty, out var bindingContextTypeId)
				|| bindingContextTypeId is null
				|| !diagnostic.Properties.TryGetValue(TypedBindingContextTypeAnalyzer.SourceParameterNameProperty, out var sourceParameterName)
				|| sourceParameterName is null
				|| DocumentationCommentId.GetFirstSymbolForReferenceId(bindingContextTypeId, semanticModel.Compilation) is not ITypeSymbol bindingContextType
				|| root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<InvocationExpressionSyntax>() is not InvocationExpressionSyntax invocation
				|| semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method)
			{
				continue;
			}

			var changedTypeDocument = await CreateDocumentWithChangedTypeAsync(context.Document, root, semanticModel, invocation, method, typeParameterName, bindingContextType, cancellationToken).ConfigureAwait(false);
			if (changedTypeDocument is not null)
			{
				var title = string.Format(CultureInfo.InvariantCulture, CodeFixResources.ChangeBindingContextTypeTitle, MarkupSymbols.GetDisplayName(bindingContextType));
				context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(changedTypeDocument), ChangeBindingContextTypeEquivalenceKey), diagnostic);
			}

			if (GetTypeArgument(method, typeParameterName) is not ITypeSymbol expectedType)
			{
				continue;
			}

			var candidates = FindSourceCandidates(semanticModel, invocation, expectedType, cancellationToken);
			if (diagnostic.Properties.TryGetValue(TypedBindingContextTypeAnalyzer.RelativeSourceProperty, out var relativeSource) && relativeSource is not null)
			{
				candidates = candidates.Prepend(relativeSource);
			}

			var sourceFixCount = 0;
			foreach (var candidate in candidates)
			{
				if (sourceFixCount is maximumSourceFixes)
				{
					break;
				}

				var changedSourceDocument = await CreateFixedDocumentAsync(context.Document, root, invocation, AddSourceArgument(invocation, sourceParameterName, candidate), typeParameterName, cancellationToken).ConfigureAwait(false);
				if (changedSourceDocument is null)
				{
					continue;
				}

				sourceFixCount++;
				var title = string.Format(CultureInfo.InvariantCulture, CodeFixResources.PassSourceTitle, candidate, sourceParameterName);
				context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(changedSourceDocument), string.Concat(PassSourceEquivalenceKeyPrefix, candidate)), diagnostic);
			}
		}
	}

	static ITypeSymbol? GetTypeArgument(IMethodSymbol method, string typeParameterName)
	{
		var index = IndexOfName(method.OriginalDefinition.TypeParameters, typeParameterName);
		return index < 0 ? null : method.TypeArguments[index];
	}

	static async Task<Document?> CreateDocumentWithChangedTypeAsync(
		Document document,
		SyntaxNode root,
		SemanticModel semanticModel,
		InvocationExpressionSyntax invocation,
		IMethodSymbol method,
		string typeParameterName,
		ITypeSymbol bindingContextType,
		CancellationToken cancellationToken)
	{
		if (bindingContextType.IsAnonymousType || GetTypeArgument(method, typeParameterName) is not ITypeSymbol oldType)
		{
			return null;
		}

		var typeSyntaxes = FindBindingContextTypeSyntaxes(invocation, method, typeParameterName).ToList();
		typeSyntaxes.AddRange(FindNameofTypeSyntaxes(invocation, oldType, semanticModel, cancellationToken));
		if (typeSyntaxes.Count is 0)
		{
			return null;
		}

		var newTypeSyntax = (TypeSyntax)SyntaxGenerator.GetGenerator(document).TypeExpression(bindingContextType.WithNullableAnnotation(NullableAnnotation.NotAnnotated));
		var changedInvocation = invocation.ReplaceNodes(typeSyntaxes, (original, _) => (original is NullableTypeSyntax ? SyntaxFactory.NullableType(newTypeSyntax) : newTypeSyntax)
			.WithAdditionalAnnotations(Simplifier.Annotation, Simplifier.AddImportsAnnotation)
			.WithTriviaFrom(original));

		return await CreateFixedDocumentAsync(document, root, invocation, changedInvocation, typeParameterName, cancellationToken).ConfigureAwait(false);
	}

	static IEnumerable<TypeSyntax> FindNameofTypeSyntaxes(InvocationExpressionSyntax invocation, ITypeSymbol oldType, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> invocation.ArgumentList.DescendantNodes()
			.OfType<InvocationExpressionSyntax>()
			.Where(static nameofCall => nameofCall.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" } && nameofCall.ArgumentList.Arguments is [{ Expression: MemberAccessExpressionSyntax }])
			.Select(static nameofCall => ((MemberAccessExpressionSyntax)nameofCall.ArgumentList.Arguments[0].Expression).Expression)
			.OfType<TypeSyntax>()
			.Where(typeSyntax => semanticModel.GetSymbolInfo(typeSyntax, cancellationToken).Symbol is ITypeSymbol type && SymbolEqualityComparer.Default.Equals(type, oldType));

	// Locals and parameters first: an object the method was handed is the likeliest thing to bind to.
	static IEnumerable<string> FindSourceCandidates(SemanticModel semanticModel, InvocationExpressionSyntax invocation, ITypeSymbol expectedType, CancellationToken cancellationToken)
	{
		var position = invocation.SpanStart;
		var compilation = semanticModel.Compilation;

		var namedCandidates = semanticModel.LookupSymbols(position)
			.Select(symbol => (Symbol: symbol, Type: GetValueType(symbol)))
			.Where(candidate => candidate.Type is ITypeSymbol type && IsImplicitReferenceConversion(compilation.ClassifyCommonConversion(type, expectedType)))
			.OrderBy(static candidate => candidate.Symbol is ILocalSymbol or IParameterSymbol ? 0 : 1)
			.ThenBy(static candidate => candidate.Symbol.Name, StringComparer.Ordinal)
			.Select(static candidate => candidate.Symbol.Name);

		foreach (var name in namedCandidates)
		{
			cancellationToken.ThrowIfCancellationRequested();
			yield return name;
		}

		if (semanticModel.GetEnclosingSymbol(position, cancellationToken) is ISymbol { IsStatic: false } enclosingMember
			&& enclosingMember.ContainingType is INamedTypeSymbol containingType
			&& IsImplicitReferenceConversion(compilation.ClassifyCommonConversion(containingType, expectedType)))
		{
			yield return "this";
		}
	}

	static ITypeSymbol? GetValueType(ISymbol symbol) => symbol switch
	{
		ILocalSymbol local => local.Type,
		IParameterSymbol parameter => parameter.Type,
		IFieldSymbol field => field.Type,
		IPropertySymbol { IsIndexer: false } property => property.Type,
		_ => null
	};

	static bool IsImplicitReferenceConversion(CommonConversion conversion)
		=> conversion.Exists && conversion.IsImplicit && !conversion.IsUserDefined && (conversion.IsIdentity || conversion.IsReference);

	static InvocationExpressionSyntax AddSourceArgument(InvocationExpressionSyntax invocation, string sourceParameterName, string candidate)
	{
		var argumentList = invocation.ArgumentList;

		// Parsed rather than built from SyntaxFactory parts, whose elastic trivia would make the code action reformat the call with default indentation.
		var sourceArgument = SyntaxFactory.ParseArgumentList(string.Concat("(", sourceParameterName, ": ", candidate, ")")).Arguments[0];

		var arguments = argumentList.Arguments;
		if (arguments.Count is 0)
		{
			return invocation.WithArgumentList(argumentList.WithArguments(SyntaxFactory.SingletonSeparatedList(sourceArgument)));
		}

		var lastArgument = arguments.Last();
		var separators = arguments.GetSeparators().ToList();
		var isOneArgumentPerLine = separators.Count > 0 && separators.All(static separator => separator.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia));
		var newSeparator = SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.CommaToken, isOneArgumentPerLine ? separators[separators.Count - 1].TrailingTrivia : SyntaxFactory.TriviaList(SyntaxFactory.Space));
		if (isOneArgumentPerLine)
		{
			sourceArgument = sourceArgument.WithLeadingTrivia(lastArgument.GetLeadingTrivia());
		}

		var items = arguments.Replace(lastArgument, lastArgument.WithoutTrailingTrivia()).GetWithSeparators().ToList();
		items.Add(newSeparator);
		items.Add(sourceArgument.WithTrailingTrivia(lastArgument.GetTrailingTrivia()));

		return invocation.WithArgumentList(argumentList.WithArguments(SyntaxFactory.SeparatedList<ArgumentSyntax>(items)));
	}

	// Returns null when the fix would not compile or would leave the call reported: it would trade one error for another.
	static async Task<Document?> CreateFixedDocumentAsync(
		Document document,
		SyntaxNode root,
		InvocationExpressionSyntax originalInvocation,
		InvocationExpressionSyntax changedInvocation,
		string typeParameterName,
		CancellationToken cancellationToken)
	{
		var changedDocument = document.WithSyntaxRoot(root.ReplaceNode(originalInvocation, changedInvocation.WithAdditionalAnnotations(changedInvocationAnnotation)));
		changedDocument = await ImportAdder.AddImportsAsync(changedDocument, Simplifier.AddImportsAnnotation, cancellationToken: cancellationToken).ConfigureAwait(false);
		changedDocument = await Simplifier.ReduceAsync(changedDocument, Simplifier.Annotation, cancellationToken: cancellationToken).ConfigureAwait(false);

		var changedRoot = await changedDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var changedModel = await changedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (changedRoot is null || changedModel is null
			|| changedRoot.GetAnnotatedNodes(changedInvocationAnnotation).OfType<InvocationExpressionSyntax>().FirstOrDefault() is not InvocationExpressionSyntax checkedInvocation
			|| changedModel.GetDiagnostics(checkedInvocation.Span, cancellationToken).Any(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
			|| !MarkupSymbols.TryCreate(changedModel.Compilation, out var changedSymbols)
			|| TypedBindingContextTypeAnalyzer.FindMismatches(checkedInvocation, changedModel, changedSymbols, new BindingContextWriterCache(changedSymbols), cancellationToken)
				.Any(mismatch => string.Equals(mismatch.Use.TypeParameterName, typeParameterName, StringComparison.Ordinal)))
		{
			return null;
		}

		return changedDocument.WithSyntaxRoot(changedRoot.ReplaceNode(checkedInvocation, checkedInvocation.WithoutAnnotations(changedInvocationAnnotation)));
	}

	/// <summary>Finds every type written in the call that names this binding's TBindingContext: an explicit type argument and the typed lambda parameters.</summary>
	static IReadOnlyList<TypeSyntax> FindBindingContextTypeSyntaxes(InvocationExpressionSyntax invocation, IMethodSymbol method, string typeParameterName)
	{
		var definition = method.OriginalDefinition;
		var typeParameterIndex = IndexOfName(definition.TypeParameters, typeParameterName);
		if (typeParameterIndex < 0)
		{
			return [];
		}

		var typeSyntaxes = new List<TypeSyntax>();

		if (invocation.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax genericName }
			&& typeParameterIndex < genericName.TypeArgumentList.Arguments.Count)
		{
			typeSyntaxes.Add(genericName.TypeArgumentList.Arguments[typeParameterIndex]);
		}

		var arguments = invocation.ArgumentList.Arguments;
		for (var position = 0; position < arguments.Count; position++)
		{
			var argument = arguments[position];
			var parameterIndex = argument.NameColon is NameColonSyntax nameColon
				? IndexOfName(definition.Parameters, nameColon.Name.Identifier.ValueText)
				: position;

			if (parameterIndex < 0 || parameterIndex >= definition.Parameters.Length)
			{
				continue;
			}

			foreach (var (lambda, delegateType) in FindLambdas(argument.Expression, definition.Parameters[parameterIndex].Type))
			{
				var delegateParameters = delegateType.DelegateInvokeMethod?.Parameters ?? [];
				var lambdaParameters = lambda switch
				{
					ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized.ParameterList.Parameters,
					_ => default
				};

				for (var index = 0; index < lambdaParameters.Count && index < delegateParameters.Length; index++)
				{
					if (lambdaParameters[index].Type is TypeSyntax parameterType
						&& delegateParameters[index].Type is ITypeParameterSymbol { Name: var name }
						&& string.Equals(name, typeParameterName, StringComparison.Ordinal))
					{
						typeSyntaxes.Add(parameterType);
					}
				}
			}
		}

		return typeSyntaxes;
	}

	static int IndexOfName<TSymbol>(ImmutableArray<TSymbol> symbols, string name) where TSymbol : ISymbol
	{
		for (var index = 0; index < symbols.Length; index++)
		{
			if (string.Equals(symbols[index].Name, name, StringComparison.Ordinal))
			{
				return index;
			}
		}

		return -1;
	}

	static IEnumerable<(LambdaExpressionSyntax Lambda, INamedTypeSymbol DelegateType)> FindLambdas(ExpressionSyntax expression, ITypeSymbol parameterType)
	{
		var unwrappedType = parameterType is INamedTypeSymbol { Name: "Expression", TypeArguments: [INamedTypeSymbol expressionDelegate] } expressionType
			&& string.Equals(expressionType.ContainingNamespace?.ToDisplayString(), "System.Linq.Expressions", StringComparison.Ordinal)
				? expressionDelegate
				: parameterType;

		switch (expression, unwrappedType)
		{
			case (LambdaExpressionSyntax lambda, INamedTypeSymbol { TypeKind: TypeKind.Delegate } delegateType):
				yield return (lambda, delegateType);
				break;

			case (CollectionExpressionSyntax collection, IArrayTypeSymbol arrayType):
				foreach (var element in collection.Elements.OfType<ExpressionElementSyntax>())
				{
					foreach (var found in FindLambdas(element.Expression, arrayType.ElementType))
					{
						yield return found;
					}
				}

				break;

			case (ArrayCreationExpressionSyntax { Initializer: InitializerExpressionSyntax initializer }, IArrayTypeSymbol arrayType):
				foreach (var element in initializer.Expressions)
				{
					foreach (var found in FindLambdas(element, arrayType.ElementType))
					{
						yield return found;
					}
				}

				break;

			case (ImplicitArrayCreationExpressionSyntax implicitArray, IArrayTypeSymbol arrayType):
				foreach (var element in implicitArray.Initializer.Expressions)
				{
					foreach (var found in FindLambdas(element, arrayType.ElementType))
					{
						yield return found;
					}
				}

				break;

			case (TupleExpressionSyntax tuple, INamedTypeSymbol { IsTupleType: true } tupleType):
				for (var index = 0; index < tuple.Arguments.Count && index < tupleType.TupleElements.Length; index++)
				{
					foreach (var found in FindLambdas(tuple.Arguments[index].Expression, tupleType.TupleElements[index].Type))
					{
						yield return found;
					}
				}

				break;
		}
	}
}