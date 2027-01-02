using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

enum ChangeKind
{
	/// <summary><c>label.Text = "a";</c></summary>
	SetsValue,
	/// <summary><c>BindingContext = new ViewModel();</c></summary>
	CreatesState,
	/// <summary><c>count++;</c></summary>
	Counts,
	/// <summary><c>ToolbarItems.Add(item);</c></summary>
	Adds,
	/// <summary><c>button.Clicked += OnClicked;</c></summary>
	Subscribes,
	/// <summary><c>vm.Load();</c></summary>
	Calls,
	/// <summary>A call on a view whose result is used: <c>_first = label.Row(1);</c>, or a loop over a collection: <c>names.ForEach(AddRow);</c></summary>
	CallsForResult
}

/// <summary>Something that code does to an object as soon as it runs</summary>
/// <param name="Kind">What it does</param>
/// <param name="Target">The object that it changes</param>
/// <param name="Site">The code that does it, which can be in a method that the statement calls</param>
/// <param name="Call">The part of the statement that does it: <paramref name="Site"/>, or the call of the method</param>
sealed record Change(ChangeKind Kind, ObjectReference Target, SyntaxNode Site, SyntaxNode Call)
{
	/// <summary>What the change passes to the object: arguments, or the assigned value</summary>
	public ImmutableArray<ObjectReference> Given { get; init; } = [];

	/// <summary>The local, field or property that an assignment sets</summary>
	public string? AssignedPlace { get; init; }

	/// <summary>The lambda or local function that an event or a property gets</summary>
	public LaterCode? Handler { get; init; }

	/// <summary>The collection of the page itself that a call adds to: <c>ToolbarItems.Add(item);</c></summary>
	public string? FilledCollection { get; init; }

	/// <summary>The same handler was removed first: <c>app.Resumed -= OnResumed; app.Resumed += OnResumed;</c></summary>
	public bool ReplacesHandler { get; init; }

	/// <summary>Doing it again changes nothing, for example <c>Shell.SetNavBarIsVisible(this, false);</c></summary>
	public bool IsPageSetting { get; init; }

	/// <summary>It is inside a method that sets Content. Such a method runs again as a whole, whatever it does</summary>
	public bool IsInContentMethod { get; init; }
}

/// <summary>Code that can't run again, not even in a method that sets Content</summary>
/// <param name="Site">The code itself</param>
/// <param name="Call">The part of the statement that runs it: <paramref name="Site"/>, or the call of the method</param>
/// <param name="Reason">The reason that MCTM024 names</param>
sealed record UnrepeatableCode(SyntaxNode Site, SyntaxNode Call, RebuildFailureReason Reason);

/// <summary>An assignment to a local, a field or a property</summary>
/// <param name="Place">What is assigned</param>
/// <param name="Kind">What kind of object it holds from then on</param>
/// <param name="Value">The assigned value. Null for an out argument and for a tuple</param>
/// <param name="Target">The local, field or property. Null when only generated code declares it</param>
sealed record Assignment(string Place, ValueKind Kind, ExpressionSyntax? Value, ISymbol? Target);

/// <summary>A value that code hands to something else: an argument, or the value of an assignment</summary>
sealed record GivenValue(ObjectReference Reference, ValueKind Kind);

/// <summary>A lambda or local function that runs after the constructor</summary>
/// <param name="Locals">The constructor's locals that it uses, also through local functions, with one of their uses</param>
/// <param name="Changes">What it does when it runs</param>
sealed record LaterCode(ImmutableDictionary<ISymbol, IdentifierNameSyntax> Locals, ImmutableArray<Change> Changes);

/// <summary>What one top-level statement of a constructor does, including the methods of the class that it calls</summary>
/// <remarks>The declaration of a field or property with an initializer counts as a statement too: it runs before the constructor</remarks>
sealed class StatementFacts(SyntaxNode node)
{
	public SyntaxNode Node { get; } = node;

	/// <summary>Null for the initializer of a field or property</summary>
	public ConstructorDeclarationSyntax? Constructor { get; } = node.FirstAncestorOrSelf<ConstructorDeclarationSyntax>();

	/// <summary>The constructor's locals, local functions and parameters that the statement uses, also in lambdas, with their first use</summary>
	public Dictionary<ISymbol, SimpleNameSyntax> UsedValues { get; } = new(SymbolEqualityComparer.Default);

	public HashSet<ISymbol> DeclaredLocals { get; } = new(SymbolEqualityComparer.Default);

	/// <summary>The members that the statement reads as soon as it runs</summary>
	public HashSet<string> ReadPlaces { get; } = [];

	/// <summary>The members that its lambdas, and the methods that it hands over, read when they run later</summary>
	public HashSet<string> PlacesReadLater { get; } = [];

	public List<Assignment> Assignments { get; } = [];

	public List<Change> Changes { get; } = [];

	/// <summary>An <c>await</c> in a method that sets Content, and <c>Resources.Add(key, style);</c> with a key that only the running app knows</summary>
	public List<UnrepeatableCode> UnrepeatableCode { get; } = [];

	public List<GivenValue> GivenValues { get; } = [];

	/// <summary>The lambdas of the statement that run later</summary>
	public List<LaterCode> LaterCode { get; } = [];

	/// <summary>The methods of the class that the statement runs, with those that they call</summary>
	public HashSet<IMethodSymbol> CalledMethods { get; } = new(SymbolEqualityComparer.Default);

	/// <summary>What <c>-=</c> removes, as <see cref="StatementReader.GetTextOfSubscription"/> writes it</summary>
	public HashSet<string> RemovedHandlers { get; } = [];

	/// <summary>The keys that the statement adds to the Resources of the page, as C# expressions. Adding a key again throws</summary>
	public List<string> AddedResourceKeys { get; } = [];

	public bool SetsContent { get; set; }

	/// <summary>The constructor can end here</summary>
	public bool HasReturn { get; set; }
}