using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds the code that adds to the collections which .NET MAUI gives every page or view, such as <c>ToolbarItems</c>, <c>GestureRecognizers</c> and <c>Triggers</c></summary>
sealed class OwnCollections(CodeSymbols symbols, ObjectReferenceFinder references)
{
	const string gestureRecognizers = "GestureRecognizers";

	/// <summary>The collection of the page itself that the call adds to: <c>ToolbarItems.Add(item);</c> or <c>this.TapGesture(Save);</c></summary>
	public string? FindFilledBy(InvocationExpressionSyntax call)
	{
		var receiver = references.FindReceiver(call).Places;
		var place = receiver is [ObjectReference.Page] ? $"{ObjectReference.Page}.{GetCollectionOfMarkupMethod(call)}"
			// After var items = ToolbarItems; the first place is the one of the local
			: StatementReader.IsAddingMethod(call) ? receiver.SkipWhile(static place => place.Contains('#') && !place.Contains('.')).FirstOrDefault()
			: null;

		return place is not null && IsOwnCollection(place) ? place : null;
	}

	/// <summary>Whether no other code adds to the collection. Otherwise the page would lose what that code added</summary>
	public bool IsOnlyFilledBy(string place, IReadOnlyCollection<SyntaxNode> calls) =>
		!symbols.GetTypeAndBaseTypes()
			.SelectMany(current => symbols.GetDeclarations<ClassDeclarationSyntax>([current.OriginalDefinition]))
			.SelectMany(static declaration => declaration.DescendantNodes().OfType<InvocationExpressionSyntax>())
			.Any(call => !calls.Contains(call) && string.Equals(FindFilledBy(call), place, StringComparison.Ordinal))
		&& !IsFilledByUserOfClass(GetName(place))
		&& !IsFilledByDerivedClass(GetName(place));

	static string GetName(string place) => place.Substring(ObjectReference.Page.Length + 1);

	static string GetCollectionOfMarkupMethod(InvocationExpressionSyntax call)
	{
		var name = StatementReader.GetNameOfMethod(call);

		return name.Contains("Gesture") ? gestureRecognizers : name;
	}

	static bool RunsWithConstructor(SyntaxNode code) => code.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is not null && code.FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>() is null;

	static string GetTextOfFillingCode(string collection) => collection is gestureRecognizers ? "Gesture" : collection;

	static bool IsFillingOwn(InvocationExpressionSyntax call, string collection) => call.Expression is MemberAccessExpressionSyntax access && ObjectReferenceFinder.FindStartOfChain(access.Expression) switch
	{
		ThisExpressionSyntax or BaseExpressionSyntax => IsSame(GetCollectionOfMarkupMethod(call), collection),
		IdentifierNameSyntax name => StatementReader.IsAddingMethod(call) && IsSame(name.Identifier.ValueText, collection),
		MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax } filled => StatementReader.IsAddingMethod(call) && IsSame(filled.Name.Identifier.ValueText, collection),
		_ => false
	};

	static ExpressionSyntax? FindFilledObject(SyntaxNode node, string collection)
	{
		var filledObject = node switch
		{
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: MemberAccessExpressionSyntax filled } } call when StatementReader.IsAddingMethod(call) && IsSame(filled.Name.Identifier.ValueText, collection) => filled.Expression,
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call when IsSame(GetCollectionOfMarkupMethod(call), collection) => access.Expression,
			AssignmentExpressionSyntax { Left: IdentifierNameSyntax name, Right: InitializerExpressionSyntax, Parent.Parent: BaseObjectCreationExpressionSyntax creation } when IsSame(name.Identifier.ValueText, collection) => creation,
			_ => null
		};

		// this.Padding(5).TapGesture(Save); fills the page's own collection too
		return filledObject is null || ObjectReferenceFinder.FindStartOfChain(filledObject) is ThisExpressionSyntax or BaseExpressionSyntax ? null : filledObject;
	}

	static bool IsSame(string name, string collection) => string.Equals(name, collection, StringComparison.Ordinal);

	bool IsOwnCollection(string place) =>
		place.StartsWith($"{ObjectReference.Page}.", StringComparison.Ordinal)
		&& symbols.GetTypeAndBaseTypes().SelectMany(current => current.GetMembers(GetName(place))).FirstOrDefault()
			is IPropertySymbol { IsStatic: false, SetMethod: null or { DeclaredAccessibility: not Accessibility.Public }, Type.OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IList_T } property
		&& CodeSymbols.IsMauiSymbol(property);

	// new Card().TapGesture(Save);  card.GestureRecognizers.Add(gesture);  new Card { Triggers = { trigger } }
	bool IsFilledByUserOfClass(string collection) => symbols.GetFilesWith(GetTextOfFillingCode(collection), symbols.Type.Name)
		.SelectMany(file => file.DescendantNodes().Select(node => FindFilledObject(node, collection)).OfType<ExpressionSyntax>())
		.Any(symbols.IsOfThisClass);

	// What the constructor of a derived page adds is added again after the copy of this class
	bool IsFilledByDerivedClass(string collection) => symbols.GetFilesWith(GetTextOfFillingCode(collection))
		.SelectMany(static file => file.DescendantNodes().OfType<InvocationExpressionSyntax>())
		.Any(call => IsFillingOwn(call, collection) && !RunsWithConstructor(call) && symbols.IsInDerivedClass(call));
}