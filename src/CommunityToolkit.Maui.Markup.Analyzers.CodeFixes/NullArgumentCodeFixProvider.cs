using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers one fix for MCTM018 when the null is the call's only argument: remove the call, or, when the null is one side of <c>?:</c>, make the call only when there is a value.
/// It offers none where a comment would go with the call, or where the changed code would not compile.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NullArgumentCodeFixProvider)), Shared]
public sealed class NullArgumentCodeFixProvider : CodeFixProvider
{
	public const string RemoveCallEquivalenceKey = "RemoveCall";
	public const string CallOnlyWithValueEquivalenceKey = "CallOnlyWithValue";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [NullArgumentAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
		var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return;
		}

		foreach (var diagnostic in context.Diagnostics)
		{
			var nullSpan = diagnostic.Location.SourceSpan;
			if (root.FindNode(nullSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is not { Parent: ArgumentListSyntax { Arguments.Count: 1, Parent: InvocationExpressionSyntax call } } argument
				|| semanticModel.GetSymbolInfo(call, context.CancellationToken).Symbol is not IMethodSymbol { ReducedFrom: IMethodSymbol method }
				|| !symbols.IsMarkupFluentMethod(method))
			{
				continue;
			}

			var (title, equivalenceKey, change) = NullArgumentFinder.StripNullForgiving(argument.Expression) is ConditionalExpressionSyntax choice
				? (CodeFixResources.CallOnlyWithValueTitle, CallOnlyWithValueEquivalenceKey, CallOnlyWithValue(call, choice, method.Parameters[0].Name, nullSpan, semanticModel))
				: (CodeFixResources.RemoveCallTitle, RemoveCallEquivalenceKey, RemoveCall(call, argument, semanticModel));

			if (change is TextChange textChange && await ChangeAsync(context.Document, textChange, semanticModel, context.CancellationToken).ConfigureAwait(false) is Document changedDocument)
			{
				context.RegisterCodeFix(CodeAction.Create(string.Format(CultureInfo.InvariantCulture, title, method.Name), _ => Task.FromResult(changedDocument), equivalenceKey), diagnostic);
			}
		}
	}

	static TextChange? RemoveCall(InvocationExpressionSyntax call, ArgumentSyntax argument, SemanticModel semanticModel)
	{
		if (!IsNull(argument.Expression, semanticModel) || call.Expression is not MemberAccessExpressionSyntax { Expression: ExpressionSyntax receiver })
		{
			return null;
		}

		// `page;` alone is no statement
		var removed = receiver is IdentifierNameSyntax or ThisExpressionSyntax or MemberAccessExpressionSyntax && call.Parent is ExpressionStatementSyntax { Parent: BlockSyntax } statement
			? statement.FullSpan
			: TextSpan.FromBounds(receiver.Span.End, call.Span.End);

		return HasCommentOrDirective(call, TextSpan.FromBounds(removed.Start, Math.Max(removed.End, call.FullSpan.End))) ? null : new TextChange(removed, string.Empty);
	}

	/// <summary>Changes <c>.ItemTemplate(isWide ? template : null)</c> to <c>.Invoke(page => { if (isWide) { page.ItemTemplate(template); } })</c>.</summary>
	static TextChange? CallOnlyWithValue(InvocationExpressionSyntax call, ConditionalExpressionSyntax choice, string receiverName, TextSpan nullSpan, SemanticModel semanticModel)
	{
		var isNullLast = IsNull(choice.WhenFalse, semanticModel);
		var (value, nullSide) = isNullLast ? (choice.WhenTrue, choice.WhenFalse) : (choice.WhenFalse, choice.WhenTrue);
		if (!IsNull(nullSide, semanticModel) || !nullSide.Span.Contains(nullSpan) || HasCommentOrDirective(call, call.ArgumentList.Span))
		{
			return null;
		}

		var methodName = call.Expression is MemberAccessExpressionSyntax memberAccess ? memberAccess.Name : ((MemberBindingExpressionSyntax)call.Expression).Name;
		var condition = isNullLast ? FluentChain.StripParentheses(choice.Condition).ToString() : Negate(choice.Condition);
		// The condition or the value can use a variable of that name already
		var controlName = AsyncEventHandlerCodeFixProvider.GetUnusedName(receiverName, choice);

		return new TextChange(TextSpan.FromBounds(methodName.SpanStart, call.Span.End), $"Invoke({controlName} => {{ if ({condition}) {{ {controlName}.{methodName}({value}); }} }})");
	}

	static string Negate(ExpressionSyntax condition) => FluentChain.StripParentheses(condition) switch
	{
		PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression } not => FluentChain.StripParentheses(not.Operand).ToString(),
		IsPatternExpressionSyntax { Pattern: ConstantPatternSyntax constant } comparison => $"{comparison.Expression} is not {constant}",
		BinaryExpressionSyntax { RawKind: (int)SyntaxKind.EqualsExpression } comparison => $"{comparison.Left} != {comparison.Right}",
		SimpleNameSyntax or MemberAccessExpressionSyntax or InvocationExpressionSyntax => $"!{FluentChain.StripParentheses(condition)}",
		var other => $"!({other})"
	};

	static bool IsNull(ExpressionSyntax value, SemanticModel semanticModel) => semanticModel.GetConstantValue(value) is { HasValue: true, Value: null };

	static bool HasCommentOrDirective(SyntaxNode code, TextSpan span)
		=> code.SyntaxTree.GetRoot().DescendantTrivia(span).Any(trivia => span.Contains(trivia.Span) && !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia));

	// Covers what the shape of the code doesn't show, such as an await in the condition, a variable that later code uses, or `Action reset = () => page.ItemTemplate(null)`
	static async Task<Document?> ChangeAsync(Document document, TextChange change, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
		var changedDocument = document.WithText(text.WithChanges(change));

		return await changedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is SemanticModel changedModel && CountErrors(changedModel) <= CountErrors(semanticModel)
			? changedDocument
			: null;

		int CountErrors(SemanticModel model) => model.GetDiagnostics(cancellationToken: cancellationToken).Count(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error);
	}
}