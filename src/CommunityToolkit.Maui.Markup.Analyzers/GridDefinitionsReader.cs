using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reads the row heights or column widths from the value that an initializer gives to a Grid's RowDefinitions or ColumnDefinitions.</summary>
sealed class GridDefinitionsReader(SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
{
	/// <summary>Whether the value is <c>Rows.Define(...)</c> or <c>Columns.Define(...)</c>, whose arguments the Markup method takes as they are.</summary>
	public bool TryGetDefineCall(ExpressionSyntax value, [NotNullWhen(true)] out InvocationExpressionSyntax? call, [NotNullWhen(true)] out IMethodSymbol? method)
	{
		call = value as InvocationExpressionSyntax;
		method = call is { ArgumentList.Arguments.Count: > 0 } && !HasCommentInFrontOf(call, call.ArgumentList)
			? semanticModel.GetSymbolInfo(call, cancellationToken).Symbol as IMethodSymbol
			: null;

		return call is not null
			&& method is { Name: "Define" }
			&& SymbolEqualityComparer.Default.Equals(method.ContainingType.ContainingType, symbols.GridRowsColumns);
	}

	/// <summary>Gets one length for each new definition in the list, or fails when an element is anything else, such as a definition with a binding or a name.</summary>
	public bool TryGetLengths(ExpressionSyntax value, out IReadOnlyList<ExpressionSyntax> lengths)
	{
		var definitions = FindList(value)?.Expressions ?? [];
		lengths = [.. definitions.Select(GetLength).OfType<ExpressionSyntax>()];
		return lengths.Count > 0 && lengths.Count == definitions.Count;
	}

	/// <summary>Gets the list in <c>{ a, b }</c>, <c>[a, b]</c>, <c>new RowDefinitionCollection { a, b }</c> and <c>new RowDefinitionCollection(a, b)</c>.</summary>
	public static CollectionElements? FindList(ExpressionSyntax value) => value switch
	{
		InitializerExpressionSyntax list => new(list.Expressions, list.Expressions.GetSeparators(), list.OpenBraceToken, list.CloseBraceToken),
		BaseObjectCreationExpressionSyntax { Initializer: null, ArgumentList: ArgumentListSyntax list }
			=> new([.. list.Arguments.Select(static argument => argument.Expression)], list.Arguments.GetSeparators(), list.OpenParenToken, list.CloseParenToken),
		_ => CollectionElements.TryGet(value, out var elements) ? elements : null
	};

	/// <summary>Finds the length in <c>new RowDefinition { Height = length }</c> and <c>new RowDefinition(length)</c>.</summary>
	public static ExpressionSyntax? FindLength(ExpressionSyntax definition) => definition switch
	{
		BaseObjectCreationExpressionSyntax { Initializer.Expressions: [AssignmentExpressionSyntax { Right: ExpressionSyntax length }] } => length,
		BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [ArgumentSyntax { Expression: ExpressionSyntax length }] } => length,
		_ => null
	};

	ExpressionSyntax? GetLength(ExpressionSyntax element)
	{
		if (element is not BaseObjectCreationExpressionSyntax definition
			|| semanticModel.GetTypeInfo(definition, cancellationToken).Type is not INamedTypeSymbol type
			|| !(SymbolEqualityComparer.Default.Equals(type, symbols.RowDefinition) || SymbolEqualityComparer.Default.Equals(type, symbols.ColumnDefinition)))
		{
			return null;
		}

		return (definition.ArgumentList?.Arguments, definition.Initializer?.Expressions) switch
		{
			// A definition without a length is a star
			(null or { Count: 0 }, null or { Count: 0 }) when !HasCommentInside(definition) => GetStar(definition.SpanStart),
			({ Count: 1 } arguments, null) when HasCommentsOnlyIn(definition, arguments[0].Expression) => Simplify(arguments[0].Expression),
			(null or { Count: 0 }, [AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "Height" or "Width" }, Right: ExpressionSyntax length }]) when HasCommentsOnlyIn(definition, length) => Simplify(length),
			_ => null
		};
	}

	// `new GridLength(1, GridUnitType.Star)` is GridLength.Star. The short names Auto, Star and Stars(2) need a `using static`, so they are used only where the code can use them already.
	ExpressionSyntax? Simplify(ExpressionSyntax length)
	{
		if (semanticModel.GetTypeInfo(length, cancellationToken).Type is IErrorTypeSymbol or IDynamicTypeSymbol)
		{
			return null;
		}

		if (semanticModel.GetSymbolInfo(length, cancellationToken).Symbol is IFieldSymbol { Name: "Auto" or "Star" } field && IsGridLength(field.ContainingType))
		{
			return IsInScope(field.Name, length.SpanStart) ? SyntaxFactory.IdentifierName(field.Name) : length.WithoutTrivia();
		}

		if (length is not BaseObjectCreationExpressionSyntax { Initializer: null, ArgumentList: ArgumentListSyntax { Arguments: [ArgumentSyntax { NameColon: null } number, ..] arguments } } creation
			|| !IsGridLength(semanticModel.GetTypeInfo(creation, cancellationToken).Type)
			|| HasCommentInside(creation))
		{
			return length.WithoutTrivia();
		}

		var unit = arguments.Count is 1 ? "Absolute" : (semanticModel.GetSymbolInfo(arguments[1].Expression, cancellationToken).Symbol as IFieldSymbol)?.Name;
		// A named constant keeps its name, because the row or column follows its value.
		var isOne = number.Expression is LiteralExpressionSyntax { Token.Value: 1 or 1d or 1f };

		return unit switch
		{
			"Star" when isOne => GetStar(length.SpanStart),
			"Auto" when isOne => GetNamedLength("Auto", length.SpanStart),
			"Star" when IsInScope("Stars", length.SpanStart) => SyntaxFactory.InvocationExpression(SyntaxFactory.IdentifierName("Stars"), SyntaxFactory.ArgumentList([SyntaxFactory.Argument(number.Expression.WithoutTrivia())])),
			"Absolute" when semanticModel.GetTypeInfo(number.Expression, cancellationToken).Type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Single or SpecialType.System_Double => number.Expression.WithoutTrivia(),
			// `new(2, GridUnitType.Star)` could be any of the types that the method's overloads take
			_ => creation is ImplicitObjectCreationExpressionSyntax ? SyntaxFactory.ParseExpression($"new {GetGridLengthName(length.SpanStart)}{creation.ArgumentList}") : length.WithoutTrivia()
		};
	}

	ExpressionSyntax GetStar(int position) => GetNamedLength("Star", position);

	ExpressionSyntax GetNamedLength(string name, int position)
		=> SyntaxFactory.ParseExpression(IsInScope(name, position) ? name : $"{GetGridLengthName(position)}.{name}");

	string GetGridLengthName(int position) => symbols.GridLength!.ToMinimalDisplayString(semanticModel, position);

	bool IsInScope(string name, int position)
		=> semanticModel.LookupSymbols(position, name: name) is [{ ContainingType: INamedTypeSymbol type }]
			&& (SymbolEqualityComparer.Default.Equals(type, symbols.GridRowsColumns) || IsGridLength(type));

	bool IsGridLength(ITypeSymbol? type) => SymbolEqualityComparer.Default.Equals(type, symbols.GridLength);

	static bool HasCommentsOnlyIn(SyntaxNode node, SyntaxNode inner) => GetCommentsInside(node).All(comment => inner.Span.Contains(comment.Span));

	static bool HasCommentInFrontOf(SyntaxNode node, SyntaxNode inner) => GetCommentsInside(node).Any(comment => comment.SpanStart < inner.SpanStart);

	static bool HasCommentInside(SyntaxNode node) => GetCommentsInside(node).Any();

	static IEnumerable<SyntaxTrivia> GetCommentsInside(SyntaxNode node)
		=> node.DescendantTrivia().Where(trivia => node.Span.Contains(trivia.Span) && trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia);
}