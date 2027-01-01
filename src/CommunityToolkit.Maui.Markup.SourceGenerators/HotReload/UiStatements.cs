using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds the statements that build the UI: those that set or change Content, and everything they need, until nothing is missing</summary>
/// <remarks>The question for every statement: would the page look and behave as if it had been opened again?</remarks>
sealed class UiStatements
{
	readonly IReadOnlyList<StatementFacts> statements;
	readonly CodeSymbols symbols;
	readonly ObjectReferenceFinder references;
	readonly KeptValues keptValues;
	readonly OwnCollections collections;
	readonly StatementFacts? onAppearing;

	readonly HashSet<StatementFacts> copied = [];
	readonly HashSet<ISymbol> usedValues = new(SymbolEqualityComparer.Default);
	readonly HashSet<string> readPlaces = [];
	readonly HashSet<string> placesReadLater = [];
	readonly Dictionary<string, bool> filledCollections = [];

	// Everything that the copy creates again, and the views among it
	readonly HashSet<string> copiedPlaces = [ObjectReference.Content];
	readonly HashSet<string> copiedViews = [ObjectReference.Content];

	/// <param name="statements">What runs when the page is created, in this order</param>
	/// <param name="placesOfBaseClass">The members that the rebuild of the base class creates again</param>
	/// <param name="methodsOfBaseClass">The overrides in this class that the rebuild of the base class calls</param>
	/// <param name="onAppearing">What OnAppearing does. It runs again after the copy</param>
	public UiStatements(IReadOnlyList<StatementFacts> statements, ImmutableArray<string> placesOfBaseClass, ImmutableArray<StatementFacts> methodsOfBaseClass, StatementFacts? onAppearing, CodeSymbols symbols, ObjectReferenceFinder references, KeptValues keptValues)
	{
		this.statements = statements;
		this.symbols = symbols;
		this.references = references;
		this.keptValues = keptValues;
		collections = new(symbols, references);
		PlacesOfBaseClass = placesOfBaseClass;
		this.onAppearing = onAppearing;
		copiedPlaces.UnionWith(placesOfBaseClass);
		copiedViews.UnionWith(copiedPlaces);
		readPlaces.UnionWith(methodsOfBaseClass.SelectMany(static method => method.ReadPlaces));
		placesReadLater.UnionWith(methodsOfBaseClass.SelectMany(static method => method.PlacesReadLater));

		FindStatements();
	}

	/// <summary>The members that the rebuild of the base class creates again</summary>
	public ImmutableArray<string> PlacesOfBaseClass { get; }

	public IEnumerable<StatementFacts> Copied => statements.Where(copied.Contains);

	public IEnumerable<StatementFacts> NotCopied => statements.Where(statement => !copied.Contains(statement));

	/// <summary>Also the statements with a lambda that uses a local view of the copy: <c>SizeChanged += (_, _) => label.Text = GetText();</c>, and the local functions and constants that these use</summary>
	public IEnumerable<StatementFacts> CopiedOrUsingCopiedView
	{
		get
		{
			var found = new HashSet<StatementFacts>(statements.Where(statement => copied.Contains(statement) || statement.LaterCode.Any(code => FindCopiedLocalView(code) is not null)));
			while (statements.FirstOrDefault(statement => !found.Contains(statement) && statement.DeclaredLocals.Any(local => local is IMethodSymbol or ILocalSymbol { IsConst: true } && found.Any(user => user.UsedValues.ContainsKey(local)))) is StatementFacts declaration)
			{
				found.Add(declaration);
			}

			return statements.Where(found.Contains);
		}
	}

	/// <summary>Content, and the fields and properties that hold another object after the copy ran. A number or text that it assigns again is still the same</summary>
	public IEnumerable<string> ReplacedMembers => Copied.SelectMany(static statement => statement.Assignments)
		.Where(HoldsNewObject)
		.Select(static assignment => assignment.Place)
		.Where(static place => place.StartsWith($"{ObjectReference.Page}.", StringComparison.Ordinal))
		.Concat(EmptiedCollections)
		.Concat(PlacesOfBaseClass)
		.Append(ObjectReference.Content);

	/// <summary>The page's own collections that the copy empties, because a method that sets Content fills them each time it runs</summary>
	public IEnumerable<string> EmptiedCollections => filledCollections.Where(static collection => collection.Value).Select(static collection => collection.Key);

	/// <summary>The other statements that read a member which the copied code assigns, and those that assign a member which copied code before them uses</summary>
	public IEnumerable<StatementFacts> SharingMembersWithCopied
	{
		get
		{
			var assignedPlaces = new HashSet<string>(Copied.SelectMany(static statement => statement.Assignments).Select(static assignment => assignment.Place));
			var placesUsedBefore = new HashSet<string>();
			foreach (var statement in statements)
			{
				if (copied.Contains(statement))
				{
					placesUsedBefore.UnionWith(statement.ReadPlaces);
					placesUsedBefore.UnionWith(statement.Assignments.Select(static assignment => assignment.Place));
				}
				else if (statement.ReadPlaces.Overlaps(assignedPlaces) || statement.Assignments.Any(assignment => placesUsedBefore.Contains(assignment.Place)))
				{
					yield return statement;
				}
			}
		}
	}

	/// <summary>The members that hold another view after the copy of this class ran: <c>this._label</c>, or <c>this._viewModel.Label</c> with the class of the view model as its owner</summary>
	public IEnumerable<(string Place, ITypeSymbol Type, INamedTypeSymbol DeclaringType, INamedTypeSymbol? Owner)> GetCreatedViews()
	{
		foreach (var assignment in Copied.SelectMany(static statement => statement.Assignments).Where(HoldsNewObject))
		{
			if (assignment is { Kind: ValueKind.View, Target: ISymbol member } && assignment.Place.StartsWith($"{ObjectReference.Page}.", StringComparison.Ordinal) && KeptValues.GetTypeOf(member) is ITypeSymbol type)
			{
				yield return (assignment.Place, type, member.ContainingType, symbols.IsOwnMember(member) ? null : member.ContainingType);
			}
		}
	}

	/// <summary>Whether the copy creates the object again, or an object that it is reached through</summary>
	public bool IsCopied(ObjectReference reference) => reference.Places.Any(copiedPlaces.Contains);

	public bool IsCopiedView(ObjectReference reference) => reference.Places.Any(copiedViews.Contains);

	/// <summary>The first local view of the copy that the lambda uses. After a rebuild it would still use the old view</summary>
	public (ISymbol Local, IdentifierNameSyntax Use)? FindCopiedLocalView(LaterCode code)
	{
		var uses = code.Locals.Where(local => local.Key is ILocalSymbol view && HoldsCopiedView(view)).OrderBy(static local => local.Value.SpanStart).ToList();

		return uses.Count is 0 ? null : (uses[0].Key, uses[0].Value);
	}

	/// <summary>Whether the old handler only changes old views, so that it does no harm next to the new one</summary>
	public bool OnlyChangesCopiedObjects(LaterCode code) => code.Changes.All(change => change.Target.IsNew || change.Kind is ChangeKind.CallsForResult || IsCopied(change.Target));

	/// <summary>Whether the copy can't declare the local again, because other code uses the same object</summary>
	public bool NeedsMember(ILocalSymbol local) => !IsDeclaredByCopy(local) || IsSharedState(local);

	// var list = _list; is another name for a view that the copy creates again
	bool HoldsCopiedView(ILocalSymbol local) => copiedViews.Contains(references.GetPlace(local)) || (symbols.GetKind(local) is ValueKind.View && IsCopiedView(references.Find(local)));

	void FindStatements()
	{
		bool hasNewStatement;
		do
		{
			hasNewStatement = false;
			foreach (var statement in statements)
			{
				if (!copied.Contains(statement) && MustRunAgain(statement))
				{
					copied.Add(statement);
					hasNewStatement = true;
				}

				if (copied.Contains(statement))
				{
					// A later statement can turn a view that this one uses into a copied view
					hasNewStatement |= AddWhatItCreates(statement);
				}
			}
		}
		while (hasNewStatement || ReadViewsThatOnAppearingAdds() || CopyStateThatOnlyTheUiUses());
	}

	// OnAppearing() { if (!grid.Contains(_footer)) { grid.Add(_footer); } } would add the old footer to the new grid
	bool ReadViewsThatOnAppearingAdds()
	{
		if (onAppearing is null || copied.Count is 0)
		{
			return false;
		}

		var count = readPlaces.Count;
		readPlaces.UnionWith(onAppearing.Changes
			.Where(change => IsCopiedView(change.Target) || (change.AssignedPlace is string place && copiedViews.Contains(place)))
			.SelectMany(static change => change.Given)
			.SelectMany(static given => given.Places)
			.Where(static place => place.StartsWith($"{ObjectReference.Page}.", StringComparison.Ordinal)));

		return readPlaces.Count != count;
	}

	bool MustRunAgain(StatementFacts statement) =>
		statement.SetsContent
		|| DeclaresUsedLocal(statement)
		|| ChangesCopiedObject(statement)
		|| CreatesMemberThatUiReads(statement)
		|| GivesCopiedViewAway(statement)
		|| UpdatesCopiedViewLater(statement)
		|| CanEndConstructorBeforeUi(statement);

	bool AddWhatItCreates(StatementFacts statement)
	{
		var count = CountWhatIsKnown();
		usedValues.UnionWith(statement.UsedValues.Keys);
		readPlaces.UnionWith(statement.ReadPlaces);
		placesReadLater.UnionWith(statement.PlacesReadLater);

		// var binding = new Binding(nameof(Slider.Value), source: slider); belongs to the slider
		var holdsCopiedView = GivesCopiedViewAway(statement);
		foreach (var local in statement.DeclaredLocals.OfType<ILocalSymbol>())
		{
			AddPlace(references.GetPlace(local), symbols.GetKind(local), holdsCopiedView);
		}

		foreach (var collection in statement.Changes.Where(static change => change.IsInContentMethod).Select(static change => change.FilledCollection).OfType<string>().Where(CanBeEmptied))
		{
			// Statements of the constructor that add to it have to run again too
			copiedPlaces.Add(collection);
		}

		foreach (var assignment in statement.Assignments.Where(assignment => IsCreatedByCopy(assignment, statement)))
		{
			AddPlace(assignment.Place, assignment.Kind, holdsCopiedView: false);
		}

		return CountWhatIsKnown() != count;
	}

	bool CanBeEmptied(string collection)
	{
		if (!filledCollections.TryGetValue(collection, out var canBeEmptied))
		{
			var calls = statements.SelectMany(static statement => statement.Changes).Where(static change => change.FilledCollection is not null).Select(static change => change.Site).ToList();
			filledCollections[collection] = canBeEmptied = !PlacesOfBaseClass.Contains(collection) && collections.IsOnlyFilledBy(collection, calls);
		}

		return canBeEmptied;
	}

	int CountWhatIsKnown() => copiedPlaces.Count + copiedViews.Count + usedValues.Count + readPlaces.Count + placesReadLater.Count;

	void AddPlace(string place, ValueKind kind, bool holdsCopiedView)
	{
		copiedPlaces.Add(place);
		if (kind is ValueKind.View || (holdsCopiedView && kind is not ValueKind.Value))
		{
			copiedViews.Add(place);
		}
	}

	bool DeclaresUsedLocal(StatementFacts statement) => statement.DeclaredLocals.Any(local => usedValues.Contains(local) && CanBeDeclaredAgain(local));

	bool CanBeDeclaredAgain(ISymbol local) => local is not ILocalSymbol state || !IsState(state);

	// A view model, or a number that a handler counts up
	bool IsState(ILocalSymbol local) => symbols.GetKind(local) switch
	{
		ValueKind.State => !references.IsOtherName(local),
		ValueKind.Value => keptValues.IsChangedLater(local),
		_ => false
	};

	bool ChangesCopiedObject(StatementFacts statement) =>
		statement.Changes.Any(change => IsCopied(change.Target))
		|| statement.Assignments.Any(assignment => assignment.Target is ILocalSymbol && copiedPlaces.Contains(assignment.Place));

	bool CreatesMemberThatUiReads(StatementFacts statement) => statement.Assignments.Any(assignment => IsReadByUi(assignment) && IsCreatedByCopy(assignment, statement));

	// A handler finds a new view through its member. But new DataTemplate(() => new Label { Style = titleStyle }) shows an edit of the style only when the copy creates it again. An array that only handlers use can be a buffer that they fill
	bool IsReadByUi(Assignment assignment) =>
		readPlaces.Contains(assignment.Place)
		|| (assignment is { Kind: ValueKind.Value or ValueKind.Template, Target: IFieldSymbol { IsReadOnly: true, Type: not IArrayTypeSymbol } } && placesReadLater.Contains(assignment.Place));

	bool HoldsNewObject(Assignment assignment) => assignment.Kind switch
	{
		ValueKind.View or ValueKind.Template => assignment.Value is null || !IsNullOrGivenToPage(assignment.Value),
		// A method that builds the UI can also create the collection that OnAppearing fills
		ValueKind.State => assignment.Value is ExpressionSyntax value && StatementReader.CreatesObject(value),
		_ => false
	};

	bool IsCreatedByCopy(Assignment assignment, StatementFacts statement) => assignment.Kind switch
	{
		ValueKind.View => HoldsNewObject(assignment),
		ValueKind.Template => HoldsNewObject(assignment) || CanHaveNewValue(assignment, statement),
		ValueKind.Value => CanHaveNewValue(assignment, statement),
		_ => false
	};

	// An edit can change readonly double spacing = 10; and readonly Color accent = Colors.Red;
	bool CanHaveNewValue(Assignment assignment, StatementFacts statement) =>
		statement.Constructor is null && assignment is { Target: IFieldSymbol field, Value: ExpressionSyntax value } && IsSameEachTime(value) && keptValues.IsOnlyInitialized(field);

	// A view that the page gets from other code stays the same view
	bool IsNullOrGivenToPage(ExpressionSyntax value) => ObjectReferenceFinder.GetInnerExpression(value) switch
	{
		BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression) && binary.Right is ThrowExpressionSyntax => IsNullOrGivenToPage(binary.Left),
		SimpleNameSyntax or MemberAccessExpressionSyntax => symbols.GetSymbol(ObjectReferenceFinder.GetInnerExpression(value)) is { IsStatic: true } or IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } },
		var inner => inner.IsKind(SyntaxKind.NullLiteralExpression)
	};

	bool IsSameEachTime(ExpressionSyntax value) => value.DescendantNodesAndSelf(static node => node is not AnonymousFunctionExpressionSyntax)
		.All(node => node is not InvocationExpressionSyntax && (node is not IdentifierNameSyntax || symbols.GetSymbol(node) is not (IParameterSymbol or ILocalSymbol)));

	bool GivesCopiedViewAway(StatementFacts statement) => statement.GivenValues.Any(value =>
		(value.Kind is ValueKind.View && IsCopied(value.Reference))
		|| (value.Reference.Places is [var place, ..] && copiedViews.Contains(place)));

	// SizeChanged += (_, _) => grid.IsVisible = Width > 300;  vm.ShowStatus = text => label.Text = text;
	// Not timer.Tick += (_, _) => label.Text = GetTime(); because the copy would start one more timer after each edit
	bool UpdatesCopiedViewLater(StatementFacts statement) => statement.Changes.Any(change =>
		change is { Handler: LaterCode handler, Kind: ChangeKind.Subscribes or ChangeKind.SetsValue }
		&& !IsStateThatUiDoesNotUse(change.Target, statement)
		&& FindCopiedLocalView(handler) is not null
		&& (change.Kind is ChangeKind.SetsValue || OnlyChangesCopiedObjects(handler)));

	bool IsStateThatUiDoesNotUse(ObjectReference reference, StatementFacts statement) =>
		statement.UsedValues.Keys.OfType<ILocalSymbol>().Any(local => !usedValues.Contains(local) && IsState(local) && reference.Places.Contains(references.GetPlace(local)));

	bool CanEndConstructorBeforeUi(StatementFacts statement) =>
		statement.HasReturn && statements.SkipWhile(other => other != statement).Any(later => later.Constructor == statement.Constructor && copied.Contains(later));

	bool CopyStateThatOnlyTheUiUses()
	{
		var declaration = NotCopied.FirstOrDefault(statement => statement.DeclaredLocals.OfType<ILocalSymbol>()
			.Any(local => usedValues.Contains(local) && keptValues.FindMember(local) is null && !IsSharedState(local) && !symbols.CreatesObjectOfApp(local)));

		return declaration is not null && copied.Add(declaration);
	}

	bool IsDeclaredByCopy(ILocalSymbol local) => symbols.GetDeclarations<SyntaxNode>([local])
		.Any(declaration => copied.Any(statement => statement.Node.SyntaxTree == declaration.SyntaxTree && statement.Node.Span.Contains(declaration.Span)));

	bool IsSharedState(ILocalSymbol local) => IsState(local) && NotCopied.Any(statement => UsesOutsideUi(statement, local));

	// items.Add("a"); belongs to items, wherever items goes
	bool UsesOutsideUi(StatementFacts statement, ILocalSymbol state)
	{
		var place = references.GetPlace(state);

		return statement.UsedValues.ContainsKey(state)
			&& !statement.DeclaredLocals.Contains(state)
			&& (statement.Changes.Count is 0
				|| !statement.Changes.All(change => change.Target.IsNew || change.Target.Places.Contains(place))
				|| statement.GivenValues.Any(value => value.Reference.Places.Contains(place))
				|| statement.LaterCode.Any(code => code.Locals.ContainsKey(state)));
	}
}