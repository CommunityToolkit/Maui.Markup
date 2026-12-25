using System.Collections.Immutable;
using System.Composition;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Fixes MCTM016 for a lambda that chooses with <c>?:</c>: each condition becomes a <c>When</c> of a <c>TemplateSelector</c>, which keeps one template for each case.
/// It offers nothing where the result could behave differently or would not compile.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NewTemplatePerItemCodeFixProvider)), Shared]
public sealed class NewTemplatePerItemCodeFixProvider : CodeFixProvider
{
	public const string UseTemplateSelectorEquivalenceKey = "UseTemplateSelector";

	const string itemTemplate = "ItemTemplate";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [NewTemplatePerItemAnalyzer.DiagnosticId];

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
			var span = diagnostic.Location.SourceSpan;
			foreach (var node in root.FindNode(span, getInnermostNodeForTie: true).AncestorsAndSelf())
			{
				if (!SelectorLambda.TryFindWithNewTemplates(node, semanticModel, symbols, cancellationToken, out var found) || !found.Value.Lambda.Span.Contains(span))
				{
					continue;
				}

				var selectorLambda = found.Value;
				if (TryWriteReplacement(selectorLambda, semanticModel, symbols, cancellationToken, out var replacement))
				{
					var fixedDocument = context.Document.WithSyntaxRoot(root.ReplaceNode(selectorLambda.Place, replacement));
					if (await CompilesAsBeforeAsync(fixedDocument, semanticModel, cancellationToken).ConfigureAwait(false))
					{
						var title = string.Format(CultureInfo.InvariantCulture, CodeFixResources.UseTemplateSelectorTitle, MarkupSymbols.GetDisplayName(selectorLambda.ItemType));
						context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(fixedDocument), UseTemplateSelectorEquivalenceKey), diagnostic);
					}
				}

				break;
			}
		}
	}

	// Covers what the shape of the code doesn't show, such as a field of the type FuncDataTemplateSelector, or a null check that one condition did for the next
	static async Task<bool> CompilesAsBeforeAsync(Document fixedDocument, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		if (await fixedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is not SemanticModel fixedModel)
		{
			return false;
		}

		var knownProblems = GetProblems(semanticModel, cancellationToken).ToList();
		return GetProblems(fixedModel, cancellationToken).All(knownProblems.Remove);
	}

	static IEnumerable<string> GetProblems(SemanticModel semanticModel, CancellationToken cancellationToken)
		=> semanticModel.GetDiagnostics(cancellationToken: cancellationToken)
			.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
			.Select(static diagnostic => $"{diagnostic.Id} {diagnostic.GetMessage(CultureInfo.InvariantCulture)}");

	static bool TryWriteReplacement(SelectorLambda selectorLambda, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken,
		[NotNullWhen(true)] out ExpressionSyntax? replacement)
	{
		replacement = null;

		var place = selectorLambda.Place;
		if (symbols.TemplateSelector is null
			|| selectorLambda.Lambda is not LambdaExpressionSyntax lambda
			|| GetParameter(lambda) is not ParameterSyntax parameter
			|| GetOnlyValue(lambda) is not ConditionalExpressionSyntax value
			|| lambda.DescendantTrivia().Any(static trivia => trivia.IsDirective))
		{
			return false;
		}

		// The lambda, or the `new` of the selector: the line that the calls of the chain are indented from
		SyntaxNode? anchor = place switch
		{
			InvocationExpressionSyntax { ArgumentList.Arguments: var arguments } call when arguments.Count is 1 || arguments.All(static argument => argument.NameColon is null)
				=> arguments.Last(),
			ObjectCreationExpressionSyntax { Initializer: null, ArgumentList.Arguments.Count: 1 } creation => creation,
			_ => null
		};

		if (anchor is null)
		{
			return false;
		}

		var indentation = Alignment.GetLineIndentation(anchor);
		var callIndentation = indentation + Alignment.GetIndentationStep(indentation);
		var newLine = place.SyntaxTree.GetText(cancellationToken).ToString().Contains("\r\n") ? "\r\n" : "\n";

		var selectorName = symbols.TemplateSelector.Construct(selectorLambda.ItemType).ToMinimalDisplayString(semanticModel, place.SpanStart);
		var text = $"new {selectorName}()";
		var conditionStart = $"{(lambda.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static " : "")}{parameter.Identifier.Text} => ";

		ExpressionSyntax remaining = value;
		while (remaining is ConditionalExpressionSyntax conditional)
		{
			if (!TryWriteTemplate(FluentChain.StripParentheses(conditional.WhenTrue), lambda, callIndentation, semanticModel, symbols, cancellationToken, out var template))
			{
				return false;
			}

			var condition = FluentChain.StripParentheses(conditional.Condition);
			var startsLine = condition.GetFirstToken().GetPreviousToken().TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);
			var conditionIndentation = startsLine ? callIndentation + Alignment.GetIndentationStep(indentation) : callIndentation;

			text += $"{newLine}{callIndentation}.When({conditionStart}{Write(condition, conditionIndentation)}, {template})";
			remaining = FluentChain.StripParentheses(conditional.WhenFalse);
		}

		if (!TryWriteTemplate(remaining, lambda, callIndentation, semanticModel, symbols, cancellationToken, out var defaultTemplate))
		{
			return false;
		}

		text += $"{newLine}{callIndentation}.Default({defaultTemplate})";

		var selector = SyntaxFactory.ParseExpression(text, options: place.SyntaxTree.Options);
		replacement = place is InvocationExpressionSyntax invocation
			? UseItemTemplate(invocation, selector)
			: selector.WithTriviaFrom(place);

		return KeepsEveryComment(place, replacement);
	}

	static InvocationExpressionSyntax UseItemTemplate(InvocationExpressionSyntax call, ExpressionSyntax selector)
	{
		var argument = call.ArgumentList.Arguments.Last();
		var renamed = call.WithArgumentList(call.ArgumentList.ReplaceNode(argument, argument.WithNameColon(null).WithExpression(selector.WithTriviaFrom(argument.Expression))));
		var name = (SimpleNameSyntax)GetName(renamed.Expression)!;

		return renamed.WithExpression(renamed.Expression.ReplaceNode(name, SyntaxFactory.IdentifierName(itemTemplate).WithTriviaFrom(name)));
	}

	static SimpleNameSyntax? GetName(ExpressionSyntax method) => method switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
		_ => method as SimpleNameSyntax
	};

	static ParameterSyntax? GetParameter(LambdaExpressionSyntax lambda) => lambda switch
	{
		SimpleLambdaExpressionSyntax simple => simple.Parameter,
		ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [var only] } => only,
		_ => null
	};

	static ExpressionSyntax? GetOnlyValue(LambdaExpressionSyntax lambda)
	{
		var value = lambda.Block is BlockSyntax block
			? block.Statements is [ReturnStatementSyntax statement] ? statement.Expression : null
			: lambda.ExpressionBody;

		return value is null ? null : FluentChain.StripParentheses(value);
	}

	/// <summary>Writes what <c>When</c> or <c>Default</c> gets for one value of the conditional expression.</summary>
	static bool TryWriteTemplate(ExpressionSyntax value, LambdaExpressionSyntax lambda, string indentation, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken, [NotNullWhen(true)] out string? template)
	{
		template = null;

		// The templates are created once, before there is an item
		if (UsesVariableOfLambda(value, lambda, semanticModel, cancellationToken))
		{
			return false;
		}

		if (value is not BaseObjectCreationExpressionSyntax creation)
		{
			if (!IsStored(value, lambda, semanticModel, cancellationToken))
			{
				return false;
			}

			template = Write(value, indentation);
			return true;
		}

		if (creation.Initializer is not null
			|| semanticModel.GetTypeInfo(creation, cancellationToken).Type is not INamedTypeSymbol type)
		{
			return false;
		}

		if (symbols.IsTemplateOfContentType(type))
		{
			template = Write(creation, indentation);
			return true;
		}

		if (!SymbolEqualityComparer.Default.Equals(type, symbols.DataTemplate) || creation.ArgumentList?.Arguments is not [var argument])
		{
			return false;
		}

		var createContent = FluentChain.StripParentheses(argument.Expression);
		if (createContent is TypeOfExpressionSyntax)
		{
			// When and Default take no type, and `new(...)` would not tell which overload is meant
			template = $"new {type.ToMinimalDisplayString(semanticModel, lambda.SpanStart)}({Write(createContent, indentation)})";
			return true;
		}

		if (createContent is AnonymousFunctionExpressionSyntax || IsMethodName(createContent, lambda, semanticModel, cancellationToken))
		{
			template = Write(createContent, indentation);
			return true;
		}

		return false;
	}

	static string Write(ExpressionSyntax code, string indentation)
		=> new Alignment(Alignment.GetLineIndentation(code), indentation, StartsLine: false).MoveLinesOf(code).WithoutTrivia().ToFullString();

	static bool UsesVariableOfLambda(ExpressionSyntax value, LambdaExpressionSyntax lambda, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> value.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
			.Any(name => semanticModel.GetSymbolInfo(name, cancellationToken).Symbol is ILocalSymbol or IParameterSymbol or IRangeVariableSymbol
				&& semanticModel.GetSymbolInfo(name, cancellationToken).Symbol?.DeclaringSyntaxReferences is [var declaration, ..]
				&& declaration.SyntaxTree == lambda.SyntaxTree
				&& lambda.Span.Contains(declaration.Span)
				&& !value.Span.Contains(declaration.Span));

	static bool IsMethodName(ExpressionSyntax value, LambdaExpressionSyntax lambda, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> value is SimpleNameSyntax or MemberAccessExpressionSyntax
			&& !semanticModel.GetMemberGroup(value, cancellationToken).IsEmpty
			// The object of the method is read now, not for each item
			&& (value is not MemberAccessExpressionSyntax memberAccess || IsFixedReceiver(memberAccess.Expression, lambda, semanticModel, cancellationToken));

	static bool IsFixedReceiver(ExpressionSyntax receiver, LambdaExpressionSyntax lambda, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> receiver is ThisExpressionSyntax or BaseExpressionSyntax or PredefinedTypeSyntax
			|| semanticModel.GetSymbolInfo(receiver, cancellationToken).Symbol is INamespaceOrTypeSymbol
			|| IsStored(receiver, lambda, semanticModel, cancellationToken);

	// Reading it once, when the selector is created, gives what reading it for each item gives
	static bool IsStored(ExpressionSyntax value, LambdaExpressionSyntax lambda, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		if (value is not (IdentifierNameSyntax or MemberAccessExpressionSyntax)
			|| (value is MemberAccessExpressionSyntax memberAccess && !IsFixedReceiver(memberAccess.Expression, lambda, semanticModel, cancellationToken)))
		{
			return false;
		}

		var symbol = semanticModel.GetSymbolInfo(value, cancellationToken).Symbol;
		var keepsItsValue = symbol switch
		{
			ILocalSymbol or IParameterSymbol => true,
			IFieldSymbol field => field.IsReadOnly || field.IsConst,
			IPropertySymbol { SetMethod: null, IsAbstract: false, IsVirtual: false, IsOverride: false } property => property.DeclaringSyntaxReferences is [var declaration]
				&& declaration.GetSyntax(cancellationToken) is PropertyDeclarationSyntax { ExpressionBody: null, AccessorList.Accessors: var accessors }
				&& accessors.All(static accessor => accessor.Body is null && accessor.ExpressionBody is null),
			_ => false
		};

		return keepsItsValue && symbol is not null && !IsAssignedLater(symbol, lambda, semanticModel, cancellationToken);
	}

	static bool IsAssignedLater(ISymbol symbol, LambdaExpressionSyntax lambda, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		if (lambda.FirstAncestorOrSelf<MemberDeclarationSyntax>() is not MemberDeclarationSyntax member)
		{
			return true;
		}

		// A field initializer runs before the initializers below it
		if (member is BaseFieldDeclarationSyntax or PropertyDeclarationSyntax { Initializer: not null }
			&& symbol.DeclaringSyntaxReferences is [var declaration]
			&& declaration.SyntaxTree == lambda.SyntaxTree
			&& declaration.Span.Start > lambda.Span.Start)
		{
			return true;
		}

		return member.DescendantNodes()
			.Where(node => node.SpanStart > lambda.Span.End)
			.Select(static node => node switch
			{
				AssignmentExpressionSyntax assignment => assignment.Left,
				ArgumentSyntax argument when argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword => argument.Expression,
				_ => null
			})
			.OfType<ExpressionSyntax>()
			.SelectMany(static target => target.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
			.Any(name => SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(name, cancellationToken).Symbol, symbol));
	}

	static bool KeepsEveryComment(SyntaxNode oldNode, SyntaxNode newNode)
	{
		var newComments = GetComments(newNode).ToList();
		return GetComments(oldNode).All(newComments.Remove);
	}

	static IEnumerable<string> GetComments(SyntaxNode node)
		=> node.DescendantTrivia()
			.Where(static trivia => trivia.Kind()
				is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
				or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia)
			.Select(static trivia => trivia.ToString());
}