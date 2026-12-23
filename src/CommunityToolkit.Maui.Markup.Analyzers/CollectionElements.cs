using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The elements of a collection that a value creates right there and that holds nothing else, such as <c>[a, b]</c> or <c>new FormattedString { Spans = { a, b } }</c>. The braces are the innermost ones.</summary>
sealed record CollectionElements(IReadOnlyList<ExpressionSyntax> Expressions, IEnumerable<SyntaxToken> Separators, SyntaxToken OpenBrace, SyntaxToken CloseBrace)
{
	public static bool TryGet(ExpressionSyntax value, [NotNullWhen(true)] out CollectionElements? elements)
	{
		elements = value switch
		{
			BaseObjectCreationExpressionSyntax { Initializer: InitializerExpressionSyntax initializer } creation when creation.ArgumentList is null or { Arguments.Count: 0 } => Create(GetList(initializer)),
			ArrayCreationExpressionSyntax { Type.RankSpecifiers: var ranks, Initializer: InitializerExpressionSyntax initializer } when ranks[0].Sizes is [OmittedArraySizeExpressionSyntax] => Create(initializer),
			ImplicitArrayCreationExpressionSyntax { Commas.Count: 0, Initializer: InitializerExpressionSyntax initializer } => Create(initializer),
			CollectionExpressionSyntax collection when collection.Elements.All(static element => element is ExpressionElementSyntax)
				=> new([.. collection.Elements.Cast<ExpressionElementSyntax>().Select(static element => element.Expression)], collection.Elements.GetSeparators(), collection.OpenBracketToken, collection.CloseBracketToken),
			_ => null
		};

		return elements is not null;
	}

	// `Spans = { ... }` is the only member that FormattedString's params method can set.
	static InitializerExpressionSyntax? GetList(InitializerExpressionSyntax initializer) => initializer.Kind() switch
	{
		SyntaxKind.CollectionInitializerExpression => initializer,
		SyntaxKind.ObjectInitializerExpression when initializer.Expressions is [AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "Spans" }, Right: InitializerExpressionSyntax spans }]
			&& spans.IsKind(SyntaxKind.CollectionInitializerExpression) => spans,
		_ => null
	};

	static CollectionElements? Create(InitializerExpressionSyntax? initializer)
		=> initializer is null ? null : new(initializer.Expressions, initializer.Expressions.GetSeparators(), initializer.OpenBraceToken, initializer.CloseBraceToken);
}