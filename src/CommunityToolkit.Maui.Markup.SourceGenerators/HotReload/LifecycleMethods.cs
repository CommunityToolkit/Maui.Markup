using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds what the methods that .NET MAUI calls more than once do to the new views, and whether they can run once more</summary>
sealed class LifecycleMethods(CodeSymbols symbols, ObjectReferenceFinder references)
{
	public bool HasOnDisappearing => FindOverride("OnDisappearing") is not null;

	/// <summary>Whether OnAppearing uses a view that the copy creates again. Until it runs, the new view stays empty</summary>
	/// <param name="isNeededByBaseClass">Whether the base class needs it. The OnAppearing of this class runs then, and may do more</param>
	public bool NeedsOnAppearing(IReadOnlyCollection<string> replacedMembers, IEnumerable<IMethodSymbol> methodsOfCopy, bool isNeededByBaseClass = false) =>
		ReadOnAppearing(GetMethodsToSkip(methodsOfCopy)) is StatementFacts onAppearing
		&& (isNeededByBaseClass || UsesNewView(onAppearing, replacedMembers))
		&& CanRunAgain(onAppearing, replacedMembers);

	/// <summary>Whether OnSizeAllocated uses a view that the copy creates again. .NET MAUI only calls it when the size changes</summary>
	public bool NeedsOnSizeAllocated(IReadOnlyCollection<string> replacedMembers, IEnumerable<IMethodSymbol> methodsOfCopy) =>
		ReadOverride("OnSizeAllocated", GetMethodsToSkip(methodsOfCopy)) is StatementFacts onSizeAllocated && UsesNewView(onSizeAllocated, replacedMembers);

	/// <summary>Reads OnHandlerChanging when it calls the method for a new handler, and cleans up when there was an old one</summary>
	public StatementFacts? ReadOnHandlerChangingThatRuns(ISymbol? methodThatBuildsContent)
	{
		if (methodThatBuildsContent is null || FindOverride("OnHandlerChanging") is not IMethodSymbol onHandlerChanging || symbols.FindDeclaration(onHandlerChanging) is not MethodDeclarationSyntax declaration)
		{
			return null;
		}

		var checks = declaration.DescendantNodes().OfType<IfStatementSyntax>().ToList();
		var arguments = onHandlerChanging.Parameters[0].Name;

		return checks.Any(check => IsCheckForNull(check.Condition, $"{arguments}.OldHandler", isNull: false))
			&& checks.Any(check => IsCheckForNull(check.Condition, $"{arguments}.NewHandler", isNull: false) && Calls(check.Statement, methodThatBuildsContent))
				? StatementReader.ReadMethod(declaration, onHandlerChanging, symbols, references)
				: null;
	}

	public StatementFacts? ReadOnAppearing(IEnumerable<IMethodSymbol> methodsToSkip) => ReadOverride("OnAppearing", methodsToSkip);

	// OnAppearing() { Build(); } does nothing that the copy didn't do already
	static IEnumerable<IMethodSymbol> GetMethodsToSkip(IEnumerable<IMethodSymbol> methodsOfCopy) => methodsOfCopy.Where(static method => method is { Parameters.IsEmpty: true, ReturnsVoid: true });

	static bool UsesNewView(StatementFacts method, IReadOnlyCollection<string> replacedMembers) => method.SetsContent || method.ReadPlaces.Overlaps(replacedMembers);

	static bool RunsOnlyWhenNull(AssignmentExpressionSyntax assignment) =>
		assignment.FirstAncestorOrSelf<IfStatementSyntax>()?.Condition is ExpressionSyntax condition && IsCheckForNull(condition, assignment.Left.ToString(), isNull: true);

	static bool IsCheckForNull(ExpressionSyntax condition, string value, bool isNull)
	{
		string[] checks = isNull ? [$"{value} is null", $"{value} == null"] : [$"{value} is not null", $"{value} != null"];

		return checks.Contains(condition.ToString());
	}

	bool Calls(StatementSyntax code, ISymbol calledMethod) => code.DescendantNodes()
		.OfType<InvocationExpressionSyntax>()
		.Any(call => symbols.GetSymbol(call) is IMethodSymbol method && SymbolEqualityComparer.Default.Equals(symbols.GetImplementation(method), calledMethod));

	StatementFacts? ReadOverride(string name, IEnumerable<IMethodSymbol> methodsToSkip) =>
		FindOverride(name) is IMethodSymbol method && symbols.FindDeclaration(method) is MethodDeclarationSyntax declaration
			? StatementReader.ReadMethodWithLambdas(declaration, method, methodsToSkip, symbols, references)
			: null;

	IMethodSymbol? FindOverride(string name) => symbols.GetTypeAndBaseTypes()
		.SelectMany(current => current.GetMembers(name))
		.OfType<IMethodSymbol>()
		.FirstOrDefault(static method => CodeSymbols.GetOverriddenMethods(method).Any(CodeSymbols.IsMauiSymbol));

	/// <summary>Whether running OnDisappearing and OnAppearing once more leaves the app as it was</summary>
	bool CanRunAgain(StatementFacts onAppearing, IReadOnlyCollection<string> replacedMembers)
	{
		var onDisappearing = ReadOverride("OnDisappearing", methodsToSkip: []);

		return !onAppearing.Changes.Any(change => AddsHandlerForever(change, onAppearing, onDisappearing, replacedMembers))
			&& (onDisappearing is null || !onDisappearing.Changes.Any(change => CancelsForever(change, onAppearing, onDisappearing)));
	}

	// The splash screen of GitTrends would open the next page once for each edit
	bool AddsHandlerForever(Change change, StatementFacts onAppearing, StatementFacts? onDisappearing, IReadOnlyCollection<string> replacedMembers) =>
		change is { Kind: ChangeKind.Subscribes, ReplacesHandler: false, Target.IsNew: false, Site: AssignmentExpressionSyntax subscription }
		&& onDisappearing?.RemovedHandlers.Contains(StatementReader.GetTextOfSubscription(subscription)) is not true
		&& !change.Target.Places.Any(replacedMembers.Contains)
		&& !IsCreatedBy(onAppearing, change.Target);

	bool IsCreatedBy(StatementFacts method, ObjectReference reference) => method.DeclaredLocals.OfType<ILocalSymbol>()
		.Where(local => reference.Places.Contains(references.GetPlace(local)))
		.SelectMany(local => symbols.GetDeclarations<VariableDeclaratorSyntax>([local]))
		.Select(static declaration => declaration.Initializer?.Value)
		.Concat(method.Assignments.Where(assignment => reference.Places.Contains(assignment.Place)).Select(static assignment => assignment.Value))
		.Any(value => value is ExpressionSyntax expression && StatementReader.CreatesObject(expression) && references.Find(expression).IsNew);

	// After one edit, a pull-to-refresh or a scrolling text would stay cancelled
	bool CancelsForever(Change change, StatementFacts onAppearing, StatementFacts onDisappearing) =>
		change is { Target.Places: [string source, ..] }
		&& symbols.GetSymbol(change.Site) is IMethodSymbol { Name: "Cancel" or "CancelAsync", ContainingType.Name: nameof(CancellationTokenSource) }
		// A Retry() that replaces the source runs too late for an OnAppearing that uses it
		&& !(onAppearing.ReadPlaces.Contains(source) ? onDisappearing.Changes.Concat(onAppearing.Changes).Select(static other => other.Site) : GetCodeOfClass())
			.OfType<AssignmentExpressionSyntax>()
			.Any(assignment => ReplacesCancelledSource(assignment, source));

	IEnumerable<SyntaxNode> GetCodeOfClass() => symbols.GetDeclarations<ClassDeclarationSyntax>(symbols.GetTypeAndBaseTypes().Select(static current => current.OriginalDefinition))
		.SelectMany(static declaration => declaration.DescendantNodes());

	bool ReplacesCancelledSource(AssignmentExpressionSyntax assignment, string source) =>
		assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
		&& references.Find(assignment.Left).Places is [string place, ..] && string.Equals(place, source, StringComparison.Ordinal)
		&& assignment.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is null
		&& !RunsOnlyWhenNull(assignment);
}