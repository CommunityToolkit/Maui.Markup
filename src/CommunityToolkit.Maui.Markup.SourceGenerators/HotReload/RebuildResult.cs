using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

enum RebuildFailureReason
{
	NotPartial,
	FileLocalClass,
	/// <summary>The UI uses a constructor parameter or a local that the copy can't reach</summary>
	KeepInField,
	/// <summary>.NET MAUI replaces these calls when it builds the app, but not in generated code, where they throw</summary>
	SetBindingWithLambda,
	/// <summary>The copy is in another file, where it can't use a <c>file</c> type</summary>
	FileLocalTypeUsed,
	/// <summary>This class only changes the Content that its base class sets</summary>
	BaseClassWithoutAttribute,
	/// <summary>A lambda that isn't copied uses a local view, so it would keep the old view</summary>
	ViewInHandler,
	/// <summary>The code that builds the UI also does something that must not happen again</summary>
	OtherWork,
	/// <summary>A method that sets Content awaits. A rebuild logs an exception of that method, and protects the view model, only until the first await</summary>
	AsyncMethod,
	/// <summary>Constructors that don't call each other build different UI</summary>
	DifferentContent,
	NoContent
}

/// <summary>Why a class with the attribute gets no rebuild</summary>
/// <param name="Reason">What stops the rebuild</param>
/// <param name="Location">Where to report it, always inside a declaration of the class</param>
/// <param name="MessageArguments">The class name, then the name or the code that the reason is about, when there is one</param>
sealed record RebuildFailure(RebuildFailureReason Reason, Location Location, ImmutableArray<string> MessageArguments)
{
	/// <summary>The constructor that builds the UI</summary>
	public ConstructorDeclarationSyntax? Constructor { get; init; }

	/// <summary>
	/// The code that the copy needs, in the order in which it runs: top-level statements of the constructor, or the expression of an expression-bodied one, the arguments of one call
	/// of <c>this.BindingContext(vm).Content(grid)</c>, declarations of fields and properties that create views, and the method that builds the UI when no constructor does
	/// </summary>
	public ImmutableArray<SyntaxNode> CopiedNodes { get; init; } = [];

	/// <summary>
	/// The other statements that must run before or after some of the copied code: <c>Title = titleLabel.Text;</c> reads a member which the copied code assigns,
	/// and <c>Title = "News";</c> after <c>label.Text = Title;</c> assigns one which the copied code has read
	/// </summary>
	public ImmutableArray<SyntaxNode> StatementsSharingMembers { get; init; } = [];

	/// <summary>The parameters and locals that need a field for <see cref="RebuildFailureReason.KeepInField"/> and <see cref="RebuildFailureReason.SetBindingWithLambda"/>, the local view of <see cref="RebuildFailureReason.ViewInHandler"/>, or the type of <see cref="RebuildFailureReason.FileLocalTypeUsed"/></summary>
	public ImmutableArray<ISymbol> Symbols { get; init; } = [];

	/// <summary>The member access that the copy uses for each parameter and local that a member keeps already</summary>
	public ImmutableDictionary<ISymbol, string> KeptValues { get; init; } = ImmutableDictionary<ISymbol, string>.Empty;

	/// <summary>The class that needs the attribute, for <see cref="RebuildFailureReason.BaseClassWithoutAttribute"/></summary>
	public INamedTypeSymbol? BaseClass { get; init; }
}

/// <summary>Code of one file of the class, ready for an init accessor</summary>
/// <param name="Context">A node in that file, whose usings, namespaces and containing types the code needs</param>
/// <param name="RunsBeforeBaseClass">Whether it comes from the initializers of fields and properties, which C# runs before the constructor of the base class</param>
/// <param name="HasLambdas">Whether it contains a lambda, a local function or a query</param>
sealed record RebuildCode(SyntaxNode Context, ImmutableArray<string> Statements, bool RunsBeforeBaseClass = false, bool HasLambdas = false);

/// <param name="Parts">The code of each constructor and file, in the order in which it runs. Each part gets a member of its own, because two constructors can have locals with the same name</param>
/// <param name="BaseClass">The class whose rebuild runs first, when this class only changes or uses the Content that the base class sets</param>
/// <param name="NeedsOnAppearing">Whether the new views stay empty until OnAppearing runs, because it uses them</param>
/// <param name="RunsOnSizeAllocated">Whether the new views stay empty until OnSizeAllocated runs, because it uses them</param>
sealed record RebuildCopy(ImmutableArray<RebuildCode> Parts, INamedTypeSymbol? BaseClass, bool NeedsOnAppearing, bool RunsOnSizeAllocated)
{
	/// <summary>OnHandlerChanging builds the UI and cleans up what it did before, so it runs instead of the copy</summary>
	public bool RunsOnHandlerChanging { get; init; }

	/// <summary>The calls of <c>__PreviousUI</c> that remember what the copy replaces</summary>
	public ImmutableArray<string> PreviousUI { get; init; } = [];

	/// <summary>Whether the copy removes resources of the page before the code that adds them</summary>
	public bool RemovesResources { get; init; }

	/// <summary>Finds what the new views take over from the old ones. Only the generator needs that, so only the generator pays for it</summary>
	public Func<ImmutableArray<KeptValue>> FindValuesOfOtherCode { get; init; } = static () => [];
}

/// <summary>Copy and Failure are both null when the class inherits the rebuild, and when its base class has the problem and reports it</summary>
/// <param name="InheritsRebuild">There is nothing to generate, because the class uses the rebuild of its base class</param>
sealed record RebuildResult(RebuildCopy? Copy, RebuildFailure? Failure, bool InheritsRebuild = false)
{
	/// <summary>The code of a class that has a problem. The class contains it without running it: the views on screen use its lambdas, and .NET Hot Reload deletes a lambda that is no longer in the code</summary>
	public ImmutableArray<RebuildCode> UnusedCode { get; init; } = ImmutableArray<RebuildCode>.Empty;
}