using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Writes the code that builds the UI, so that it means the same in an init accessor of another file</summary>
/// <param name="keptValues">The member access that replaces each constructor parameter and local that the copy can't reach</param>
sealed class CopyWriter(CodeSymbols symbols, ImmutableDictionary<ISymbol, string> keptValues) : CSharpSyntaxWalker(SyntaxWalkerDepth.Token)
{
	const string hiddenClass = "CommunityToolkit.Maui.Markup.__GetOnlyProperty";

	readonly StringBuilder text = new();

	// Written once more code follows, because the copy of a statement doesn't end with its comments
	SyntaxTriviaList triviaAfterLastToken;

	// What the next token starts with
	string nameToInsert = "";

	public static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) is SyntaxKind.None && name is not "field" ? name : $"@{name}";

	/// <summary>Comments and line breaks don't make two copies different</summary>
	public static string GetTokenText(RebuildCopy copy) =>
		string.Join(" ", copy.Parts.SelectMany(static part => part.Statements).Select(GetTokenText));

	public static string GetTokenText(string statement) => string.Join(" ", SyntaxFactory.ParseTokens(statement).Select(static token => token.Text));

	/// <summary>A method that sets Content runs again as a whole, and Resources.Add throws when the key is already there</summary>
	public static string WriteRemovalOfResource(string key) => $"{ObjectReference.Resources}.Remove({key});";

	/// <summary>Takes everything out of the collection, one after the other: after Clear(), .NET MAUI leaves the page as the parent of an old ToolbarItem</summary>
	public static string WriteRemovalOfItems(string collection) =>
		$"var {GetNameOfOldItems(collection)} = global::System.Linq.Enumerable.ToArray({collection}); while ({collection}.Count > 0) {{ {collection}.RemoveAt(0); }}";

	/// <summary>Puts everything back when the method added nothing: <c>if (isBuilt) { return; }</c></summary>
	public static string WriteReturnOfItems(string collection) =>
		$"if ({collection}.Count is 0) {{ foreach (var __item in {GetNameOfOldItems(collection)}) {{ {collection}.Add(__item); }} }}";

	public static string WriteKeepViews(string owner, INamedTypeSymbol declaringType) =>
		$"{(owner is ObjectReference.Page ? "KeepViewsAndCollections" : "KeepViews")}({WriteAccess(owner)}, typeof({declaringType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}))";

	public static string WriteKeepItems(string collection) => $"KeepItems({collection})";

	public static string WriteKeepResource(string key) => $"KeepResource({ObjectReference.Resources}, {key})";

	public static string WriteKeepContent(ISymbol bindableProperty) => $"KeepContent(this, {bindableProperty.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{bindableProperty.Name})";

	/// <summary>The member, or null when an object on the way to it is null: the page can have no view model any more</summary>
	public static string WriteAccess(string place)
	{
		var names = place.Split('.').Skip(1).Select(Escape).ToList();

		return names.Count is 0 ? ObjectReference.Page : $"{ObjectReference.Page}.{string.Join("?.", names)}";
	}

	/// <summary>Declares a parameter or local of the constructor for code that never runs. Null for a local function</summary>
	public static string? WriteDeclaration(ISymbol value) =>
		KeptValues.GetTypeOf(value) is ITypeSymbol type ? $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)} {Escape(value.Name)} = default;" : null;

	/// <param name="node">A statement, the expression of an expression-bodied constructor, the arguments of one call of a chain, the declaration of a field or property, or a method to call</param>
	public string Write(SyntaxNode node) => node switch
	{
		MethodDeclarationSyntax method => $"this.{Escape(method.Identifier.ValueText)}();",
		VariableDeclaratorSyntax { Initializer: EqualsValueClauseSyntax initializer } field => WriteAssignment(field.Identifier, (field.Parent as VariableDeclarationSyntax)?.Type, initializer.Value),
		PropertyDeclarationSyntax { Initializer: EqualsValueClauseSyntax initializer } property => WriteAssignment(property.Identifier, property.Type, initializer.Value),
		ArgumentListSyntax { Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } } arguments => WriteCallOnPage(access, arguments),
		ExpressionSyntax => $"{WriteCode(node)};",
		_ => WriteCode(node)
	};

	public override void VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
	{
		if (node is { Expression: ThisExpressionSyntax, Name: IdentifierNameSyntax name } && FindAssignedGetOnlyProperty(name) is string property)
		{
			WriteText(node.GetLeadingTrivia(), property, node.GetTrailingTrivia());
		}
		else
		{
			base.VisitMemberAccessExpression(node);
		}
	}

	public override void VisitInvocationExpression(InvocationExpressionSyntax node)
	{
		// nameof keeps its text, although the parameter doesn't exist in the copy and the local can get another name
		if (StatementReader.IsNameOf(node) && symbols.GetSymbol(FindRootOfName(node.ArgumentList.Arguments[0].Expression)) is IParameterSymbol or ILocalSymbol)
		{
			WriteText(node.GetLeadingTrivia(), SymbolDisplay.FormatLiteral(GetLastName(node.ArgumentList.Arguments[0].Expression), quote: true), node.GetTrailingTrivia());
		}
		else
		{
			base.VisitInvocationExpression(node);
		}

		static ExpressionSyntax FindRootOfName(ExpressionSyntax expression) => expression is MemberAccessExpressionSyntax access ? FindRootOfName(access.Expression) : expression;

		static string GetLastName(ExpressionSyntax expression) =>
			(expression is MemberAccessExpressionSyntax access ? access.Name : expression as SimpleNameSyntax)?.Identifier.ValueText ?? "";
	}

	// new { title } names its property after the parameter or local
	public override void VisitAnonymousObjectMemberDeclarator(AnonymousObjectMemberDeclaratorSyntax node)
	{
		if (node.NameEquals is null && FindReplacedName(node.Expression) is string name)
		{
			nameToInsert = $"{Escape(name)} = ";
		}

		base.VisitAnonymousObjectMemberDeclarator(node);
	}

	// (title, 1) names its first element after the parameter or local, but (title, title) names none
	public override void VisitArgument(ArgumentSyntax node)
	{
		if (node is { Parent: TupleExpressionSyntax, NameColon: null }
			&& FindReplacedName(node.Expression) is string name
			&& string.Equals(symbols.GetDeclaredSymbol(node)?.Name, name, StringComparison.Ordinal))
		{
			nameToInsert = $"{Escape(name)}: ";
		}

		base.VisitArgument(node);
	}

	public override void VisitToken(SyntaxToken token)
	{
		var newText = token.IsKind(SyntaxKind.IdentifierToken) ? FindNewText(token) : null;
		WriteText(token.LeadingTrivia, $"{nameToInsert}{newText ?? token.Text}", token.TrailingTrivia);
		nameToInsert = "";
	}

	static string GetNameOfOldItems(string collection) => $"__old{collection.Substring(ObjectReference.Page.Length + 1)}";

	// C# assigns a get-only property in a constructor only, not in an init accessor
	static string WriteGetOnlyProperty(IPropertySymbol property) =>
		$"new global::{hiddenClass}<{property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}>(this, typeof({property.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}), {SymbolDisplay.FormatLiteral(property.MetadataName, quote: true)}).Value";

	static string? FindNewTextForValue(IdentifierNameSyntax? name, ISymbol? symbol)
	{
		if (symbol is ILocalSymbol or IRangeVariableSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction })
		{
			return "__value";
		}

		if (name is null || symbol is not (IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary }) || !IsUnqualified(name))
		{
			return null;
		}

		if (!symbol.IsStatic)
		{
			return "this.value";
		}

		var qualified = $"{symbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.value";

		// The colons of global:: would start the format of an interpolation
		return name.Parent is InterpolationSyntax ? $"({qualified})" : qualified;
	}

	static bool IsUnqualified(IdentifierNameSyntax name) => name.Parent switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Expression == name,
		AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Left != name,
		MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => false,
		_ => true
	};

	string WriteCode(SyntaxNode node)
	{
		text.Clear();
		Visit(node);

		return text.ToString();
	}

	// this.Content(grid); for the last call of this.BindingContext(vm).Content(grid);
	string WriteCallOnPage(MemberAccessExpressionSyntax access, ArgumentListSyntax arguments)
	{
		text.Clear();
		Visit(ObjectReferenceFinder.FindStartOfChain(access.Expression));
		VisitToken(access.OperatorToken);
		Visit(access.Name);
		Visit(arguments);

		return $"{text};";
	}

	string WriteAssignment(SyntaxToken member, TypeSyntax? type, ExpressionSyntax value)
	{
		// Only a declaration can start an array with { a, b }
		var creation = value is InitializerExpressionSyntax ? $"new {type} " : "";
		var target = member.Parent is PropertyDeclarationSyntax declaration && symbols.GetDeclaredSymbol(declaration) is IPropertySymbol { SetMethod: null } property
			? WriteGetOnlyProperty(property)
			: $"this.{Escape(member.ValueText)}";

		return $"{target} = {creation}{WriteCode(value)};";
	}

	string? FindAssignedGetOnlyProperty(IdentifierNameSyntax name) =>
		KeptValues.IsWritten(name) && symbols.GetSymbol(name) is IPropertySymbol { SetMethod: null, RefKind: RefKind.None, IsStatic: false } property && symbols.IsOwnMember(property)
			? WriteGetOnlyProperty(property)
			: null;

	// (title, subtitle) = ... names nothing: C# doesn't allow element names there
	string? FindReplacedName(ExpressionSyntax expression) =>
		expression is IdentifierNameSyntax name && !KeptValues.IsWritten(name) && FindNewText(name.Identifier) is not null ? name.Identifier.ValueText : null;

	void WriteText(SyntaxTriviaList leadingTrivia, string code, SyntaxTriviaList trailingTrivia)
	{
		if (text.Length > 0)
		{
			WriteTrivia(triviaAfterLastToken);
			WriteTrivia(leadingTrivia);
		}

		text.Append(code);
		triviaAfterLastToken = trailingTrivia;
	}

	// The directives were already applied, and the generated file doesn't have the #define lines of this one
	void WriteTrivia(SyntaxTriviaList triviaList)
	{
		foreach (var trivia in triviaList.Where(static trivia => !trivia.IsDirective && !trivia.IsKind(SyntaxKind.DisabledTextTrivia)))
		{
			text.Append(trivia.ToFullString());
		}
	}

	string? FindNewText(SyntaxToken identifier)
	{
		var name = identifier.Parent as IdentifierNameSyntax;
		var symbol = name is not null
			? symbols.GetSymbol(name)
			: identifier.Parent is SyntaxNode declaration ? symbols.GetDeclaredSymbol(declaration) : null;

		// The name of a named argument stays, also when it names a parameter of this constructor
		if (name is { Parent: not NameColonSyntax } && symbol is not null && keptValues.TryGetValue(symbol, out var member))
		{
			return member;
		}

		if (name is not null && FindAssignedGetOnlyProperty(name) is string property)
		{
			return property;
		}

		// The accessor has a parameter named value
		if (identifier.ValueText is "value" && FindNewTextForValue(name, symbol) is string text)
		{
			return text;
		}

		// field is a keyword in an accessor
		return identifier.Text is "field" ? "@field" : null;
	}
}