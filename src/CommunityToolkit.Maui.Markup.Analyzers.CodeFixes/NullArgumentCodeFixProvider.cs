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
/// Where that side is one item of a list method, it chooses between a list with the item and an empty one instead.
/// For a null <c>Color</c> on one side of <c>?:</c>, it chooses between brushes instead, also in a call with more arguments.
/// It offers none where a comment would go with the call, or where the changed code would not compile.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NullArgumentCodeFixProvider)), Shared]
public sealed class NullArgumentCodeFixProvider : CodeFixProvider
{
	public const string RemoveCallEquivalenceKey = "RemoveCall";
	public const string CallOnlyWithValueEquivalenceKey = "CallOnlyWithValue";
	public const string EmptyListEquivalenceKey = "EmptyList";
	public const string UseBrushEquivalenceKey = "UseBrush";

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
			if (root.FindNode(nullSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is not { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } arguments } argument
				|| semanticModel.GetSymbolInfo(call, context.CancellationToken).Symbol is not IMethodSymbol method)
			{
				continue;
			}

			var expression = NullArgumentFinder.StripNullForgiving(argument.Expression);
			string title, equivalenceKey;
			TextChange? change;

			if (diagnostic.Properties.ContainsKey(NullArgumentAnalyzer.NullColorProperty))
			{
				(title, equivalenceKey, change) = (CodeFixResources.UseBrushTitle, UseBrushEquivalenceKey, UseBrush(argument, semanticModel));
			}
			else if (arguments.Arguments.Count is not 1)
			{
				continue;
			}
			else if (method.Parameters is [{ IsParams: true }]
				&& SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, symbols.MarkupAssembly)
				&& FindOnlyConditionalItem(expression) is ConditionalExpressionSyntax item)
			{
				(title, equivalenceKey, change) = (CodeFixResources.EmptyListTitle, EmptyListEquivalenceKey, UseEmptyList(call, argument, item, nullSpan, semanticModel));
			}
			else if (method.ReducedFrom is IMethodSymbol extension && symbols.IsMarkupFluentMethod(extension))
			{
				(title, equivalenceKey, change) = expression is ConditionalExpressionSyntax choice
					? (CodeFixResources.CallOnlyWithValueTitle, CallOnlyWithValueEquivalenceKey, CallOnlyWithValue(call, choice, extension.Parameters[0].Name, nullSpan, semanticModel))
					: (CodeFixResources.RemoveCallTitle, RemoveCallEquivalenceKey, RemoveCall(call, argument, semanticModel));
			}
			else
			{
				continue;
			}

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

	/// <summary>Gets the condition of <c>flag ? item : null</c>, also in brackets, when it is all that the list method gets.</summary>
	static ConditionalExpressionSyntax? FindOnlyConditionalItem(ExpressionSyntax argument) => argument switch
	{
		ConditionalExpressionSyntax choice => choice,
		CollectionExpressionSyntax { Elements: [ExpressionElementSyntax element] } => NullArgumentFinder.StripNullForgiving(element.Expression) as ConditionalExpressionSyntax,
		_ => null
	};

	/// <summary>Changes <c>.Behaviors(isNumeric ? check : null)</c> to <c>.Behaviors(isNumeric ? [check] : [])</c>.</summary>
	static TextChange? UseEmptyList(InvocationExpressionSyntax call, ArgumentSyntax argument, ConditionalExpressionSyntax choice, TextSpan nullSpan, SemanticModel semanticModel)
	{
		if (SplitOffNull(choice, nullSpan, semanticModel) is not var (value, _) || HasCommentOrDirective(call, call.ArgumentList.Span))
		{
			return null;
		}

		// Only the two sides change, so a condition that is written on several lines keeps them
		var lists = choice.ReplaceNodes([choice.WhenTrue, choice.WhenFalse], (side, _) => SyntaxFactory.ParseExpression(side == value ? $"[{side}]" : "[]").WithTriviaFrom(side));

		return new TextChange(argument.Expression.Span, lists.ToString());
	}

	/// <summary>Changes <c>.Stroke(isActive ? Colors.Red : null)</c> to <c>.Stroke(isActive ? Brush.Red : null)</c>.</summary>
	static TextChange? UseBrush(ArgumentSyntax argument, SemanticModel semanticModel)
	{
		if (NullArgumentFinder.StripNullForgiving(argument.Expression) is not ConditionalExpressionSyntax choice
			|| HasCommentOrDirective(argument, argument.Span))
		{
			return null;
		}

		var (color, nullSide) = IsNull(choice.WhenFalse, semanticModel) ? (choice.WhenTrue, choice.WhenFalse) : (choice.WhenFalse, choice.WhenTrue);

		// A Color that can be null too would still become a brush without a color
		if (!IsNull(nullSide, semanticModel)
			|| FluentChain.StripParentheses(color) is ConditionalExpressionSyntax or SwitchExpressionSyntax
			|| NullArgumentFinder.HasNull(color, semanticModel, CancellationToken.None)
			|| semanticModel.GetTypeInfo(color) is not { Type.Name: "Color", Nullability.FlowState: not NullableFlowState.MaybeNull })
		{
			return null;
		}

		// The null side can be `(Color?)null`, which would turn into a brush without a color again
		var brushes = choice.ReplaceNodes([color, nullSide], (side, _) => SyntaxFactory.ParseExpression(side == color ? CreateBrush(color, semanticModel) : "null").WithTriviaFrom(side));

		return new TextChange(argument.Expression.Span, brushes.ToString());
	}

	/// <summary>Gets <c>Brush.Red</c> for MAUI's <c>Colors.Red</c>, and a new <c>SolidColorBrush</c> for a color without a brush of its own.</summary>
	static string CreateBrush(ExpressionSyntax color, SemanticModel semanticModel)
		=> semanticModel.GetSymbolInfo(color).Symbol is ISymbol { IsStatic: true } namedColor
			&& SymbolEqualityComparer.Default.Equals(namedColor.ContainingType, semanticModel.Compilation.GetTypeByMetadataName("Microsoft.Maui.Graphics.Colors"))
			&& semanticModel.Compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.Brush") is INamedTypeSymbol brush
			&& brush.GetMembers(namedColor.Name).Any(static member => member is IPropertySymbol { IsStatic: true })
				? $"Brush.{namedColor.Name}"
				: $"new SolidColorBrush({color.WithoutTrivia()})";

	static (ExpressionSyntax Value, bool IsNullLast)? SplitOffNull(ConditionalExpressionSyntax choice, TextSpan nullSpan, SemanticModel semanticModel)
	{
		var isNullLast = IsNull(choice.WhenFalse, semanticModel);
		var (value, nullSide) = isNullLast ? (choice.WhenTrue, choice.WhenFalse) : (choice.WhenFalse, choice.WhenTrue);

		// A value that can be null too would keep its error
		return IsNull(nullSide, semanticModel) && nullSide.Span.Contains(nullSpan) && !NullArgumentFinder.HasNull(value, semanticModel, CancellationToken.None)
			? (value, isNullLast)
			: null;
	}

	/// <summary>Changes <c>.ItemTemplate(isWide ? template : null)</c> to <c>.Invoke(page => { if (isWide) { page.ItemTemplate(template); } })</c>.</summary>
	static TextChange? CallOnlyWithValue(InvocationExpressionSyntax call, ConditionalExpressionSyntax choice, string receiverName, TextSpan nullSpan, SemanticModel semanticModel)
	{
		if (SplitOffNull(choice, nullSpan, semanticModel) is not var (value, isNullLast) || HasCommentOrDirective(call, call.ArgumentList.Span))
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
		BinaryExpressionSyntax { RawKind: (int)SyntaxKind.NotEqualsExpression } comparison => $"{comparison.Left} == {comparison.Right}",
		BinaryExpressionSyntax { RawKind: (int)SyntaxKind.IsExpression } comparison => $"{comparison.Left} is not {comparison.Right}",
		IsPatternExpressionSyntax { Pattern: UnaryPatternSyntax { Pattern: ConstantPatternSyntax constant } } comparison => $"{comparison.Expression} is {constant}",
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

		// Not the configured severity: where nullable warnings are errors, the removed null would make room for a new error
		int CountErrors(SemanticModel model) => model.GetDiagnostics(cancellationToken: cancellationToken).Count(static diagnostic => diagnostic.DefaultSeverity is DiagnosticSeverity.Error);
	}
}