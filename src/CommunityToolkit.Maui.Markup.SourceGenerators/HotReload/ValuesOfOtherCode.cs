using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Something that a new view takes over from the old one</summary>
/// <param name="Call">The call that gets the old view, and later the new one: <c>KeepValue(this._label, global::Microsoft.Maui.Controls.Label.TextProperty, "_label.Text=5b1c3f07")</c></param>
/// <param name="StartValue">The names of the view and the property, with a hash of the UI code that sets the property. An edit of that code changes it, and then the new view keeps its own value</param>
sealed record KeptValue(string Call, string StartValue);

/// <summary>Finds what the code that the copy doesn't run gave the views, such as a text from <c>ApplyQueryAttributes</c> or a panel that a click showed</summary>
/// <remarks>Only the generator needs it. A value is left out when it could hide an edit, or when it belongs to something that starts over</remarks>
/// <param name="ui">What the copy runs</param>
/// <param name="onHandlerChanging">What runs instead of the copy, when OnHandlerChanging builds the UI</param>
/// <param name="runsOnAppearing">Whether OnAppearing runs again after the copy</param>
sealed class ValuesOfOtherCode(UiStatements ui, StatementFacts? onHandlerChanging, bool runsOnAppearing, CodeSymbols symbols, ObjectReferenceFinder references)
{
	static readonly string[] eventsOfEveryNewView = ["Loaded", "SizeChanged"];

	// The other events of a view report something that starts over with the view, such as the position of a slider
	static readonly string[] eventsWithoutInput = ["Clicked", "Pressed", "Released", "Tapped", "Swiped", "Completed", "Refreshing", .. eventsOfEveryNewView];

	static readonly string[] definitionsOfGrids = ["RowDefinitions", "ColumnDefinitions"];

	static readonly string[] inputProperties = ["Value", "IsToggled", "IsChecked", "SelectedItem", "SelectedItems", "SelectedIndex", "Date", "Time", "Position", "CurrentItem"];

	readonly ViewSettings settings = new(GetUiCode(ui, onHandlerChanging), ui.PlacesOfBaseClass, symbols, references);

	readonly Dictionary<string, ITypeSymbol> views = ui.GetCreatedViews().GroupBy(static view => view.Place).ToDictionary(static group => group.Key, static group => group.First().Type);

	// The page, and each view model that the page gives views to
	readonly List<(string Place, INamedTypeSymbol Type)> owners =
	[
		(ObjectReference.Page, symbols.Type),
		.. ui.GetCreatedViews().Where(static view => view.Owner is not null).Select(static view => (view.Place.Substring(0, view.Place.LastIndexOf('.')), view.Owner!)).Distinct()
	];

	readonly HashSet<string> placesWithNewValues =
		[.. GetUiCode(ui, onHandlerChanging).SelectMany(static statement => statement.Assignments).Where(static assignment => assignment.Kind is ValueKind.Value or ValueKind.State).Select(static assignment => assignment.Place)];

	readonly HashSet<string> placesWithNewViews =
	[
		.. GetUiCode(ui, onHandlerChanging).SelectMany(static statement => statement.Assignments).Select(static assignment => assignment.Place),
		.. GetUiCode(ui, onHandlerChanging).SelectMany(static statement => statement.Changes).SelectMany(static change => change.Target.Places)
	];

	ILookup<ISymbol, SimpleNameSyntax>? usesOfMembers;

	public ImmutableArray<KeptValue> Find()
	{
		var startValues = new StartValues(settings.Ui, symbols);
		var writesOfOtherCode = GetClassDeclarations()
			.SelectMany(static declaration => declaration.DescendantNodes())
			.SelectMany(ReadWrites)
			// What a method of the copy sets is up to date after the rebuild
			.Where(write => !settings.Ui.IsCopied(write.Site))
			.ToLookup(static write => (write.View, write.Property));

		var values = new List<KeptValue>();
		// While a button is off, its visual state hides the color that other code gave it. And a Picker needs its list before its selected item
		foreach (var writes in writesOfOtherCode.OrderBy(static writes => writes.Key.Property is not "IsEnabled").ThenBy(writes => IsInput(writes.Key.Property, writes.Key.View)))
		{
			if (settings.Find(writes.Key.View) is IReadOnlyList<ViewSetting> settingsOfView
				&& CanKeep([.. writes], settingsOfView)
				&& FindStartValue(writes.Key.Property) is string startValue
				&& CreateKeptValue(writes.First(), startValue) is KeptValue value
				&& symbols.CanCompile($"new global::CommunityToolkit.Maui.Markup.__ValuesOfOtherCode(null).{value.Call}"))
			{
				values.Add(value);
			}

			string? FindStartValue(string property) => property is ViewSettings.Children
				? FindStartValueOfChildren()
				: startValues.Find(settingsOfView, property) is string startValue ? AddCodeThatRunsAgain(startValue, writes) : null;

			// The new layout has its own children. Without the rows and columns that other code added for them, the children would lie on top of each other
			string? FindStartValueOfChildren() => startValues.Find(settingsOfView, ViewSettings.Children) is StartValues.NotSet
				? string.Concat([StartValues.NotSet, .. definitionsOfGrids.Where(definitions => writesOfOtherCode.Contains((writes.Key.View, definitions))).Select(definitions => startValues.Find(settingsOfView, definitions))])
				: null;
		}

		return [.. values];
	}

	static IReadOnlyCollection<StatementFacts> GetUiCode(UiStatements ui, StatementFacts? onHandlerChanging) => onHandlerChanging is null ? [.. ui.Copied] : [.. ui.Copied, onHandlerChanging];

	static KeptValue CreateKeptValue(Write write, string hash)
	{
		var names = write.View.Split('.');
		// The page can have no view model any more
		var view = $"{ObjectReference.Page}.{string.Join("?.", names.Skip(1).Select(CopyWriter.Escape))}";
		var startValue = $"{string.Join(".", names.Skip(1))}.{write.Property}={hash}";

		return new(write.BindableProperty is ISymbol property
			? $"KeepValue({view}, {property.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{property.Name}, \"{startValue}\")"
			: $"KeepChildren({view}, \"{startValue}\")", startValue);
	}

	// A binding without a named property can be for any of them. The value of the view model wins, and setting a bound property could write to the view model
	static bool IsBinding(ViewSetting setting, string property) =>
		setting.Kind is ViewSettingKind.Binds && (setting.Property is null || string.Equals(setting.Property, property, StringComparison.Ordinal));

	static bool IsHandler(ViewSetting setting) => setting.Kind is ViewSettingKind.Handles || setting.Property?.EndsWith("Command", StringComparison.Ordinal) is true;

	static ImmutableArray<ExpressionSyntax> GetArguments(InvocationExpressionSyntax call) => [.. call.ArgumentList.Arguments.Select(static argument => argument.Expression)];

	// rows.Children([_title, .. others])
	static IEnumerable<ExpressionSyntax> GetItems(ExpressionSyntax argument) => argument switch
	{
		CollectionExpressionSyntax collection => collection.Elements.SelectMany(static element => element.ChildNodes().OfType<ExpressionSyntax>()),
		ArrayCreationExpressionSyntax { Initializer: InitializerExpressionSyntax initializer } => initializer.Expressions,
		ImplicitArrayCreationExpressionSyntax array => array.Initializer.Expressions,
		_ => [argument]
	};

	static ImmutableArray<string> GetAnimatedProperties(string method) => (method.EndsWith("Async", StringComparison.Ordinal) ? method.Substring(0, method.Length - "Async".Length) : method) switch
	{
		"FadeTo" => ["Opacity"],
		"ScaleTo" => ["Scale"],
		"RotateTo" => ["Rotation"],
		"TranslateTo" => ["TranslationX", "TranslationY"],
		_ => []
	};

	// label.Row(1).Margin(4)
	static ExpressionSyntax FindStartOfChain(ExpressionSyntax expression) => expression is InvocationExpressionSyntax call && ObjectReferenceFinder.GetObjectOfMember(call.Expression) is ExpressionSyntax target ? FindStartOfChain(target) : expression;

	static IEnumerable<ExpressionSyntax> GetValuesOfLocal(SyntaxNode declaration) => declaration switch
	{
		VariableDeclaratorSyntax { Initializer.Value: ExpressionSyntax value } => [value],
		// foreach (var button in new[] { _dayButton, _weekButton })
		ForEachStatementSyntax { Expression: ImplicitArrayCreationExpressionSyntax array } => array.Initializer.Expressions,
		ForEachStatementSyntax { Expression: ArrayCreationExpressionSyntax { Initializer: InitializerExpressionSyntax initializer } } => initializer.Expressions,
		// if (_label is Label label)
		SingleVariableDesignationSyntax { Parent: DeclarationPatternSyntax { Parent: IsPatternExpressionSyntax check } } => [check.Expression],
		_ => []
	};

	static bool IsOrDerivesFrom(ITypeSymbol? type, INamedTypeSymbol baseType) =>
		CodeSymbols.GetTypeAndBaseTypes(type).Any(current => SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType.OriginalDefinition));

	static bool HasAwait(SyntaxNode code) =>
		code.Ancestors().FirstOrDefault(static ancestor => ancestor is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or MemberDeclarationSyntax)?.DescendantNodes().OfType<AwaitExpressionSyntax>().Any() is true;

	static bool IsOverride(SyntaxNode function, string name) => function is MethodDeclarationSyntax method && string.Equals(method.Identifier.ValueText, name, StringComparison.Ordinal);

	static bool IsNamed(ExpressionSyntax member, string[] names) => ObjectReferenceFinder.GetNameOfMember(member) is SimpleNameSyntax nameOfMember && names.Any(name => nameOfMember.Identifier.ValueText.EndsWith(name, StringComparison.Ordinal));

	static SyntaxNode FindWholeCall(SyntaxNode part) => part.Parent is ArgumentListSyntax or ArgumentSyntax or MemberAccessExpressionSyntax or InvocationExpressionSyntax ? FindWholeCall(part.Parent) : part;

	// An edit of if (Width > 600) in OnSizeAllocated can mean that the page has another value now
	string AddCodeThatRunsAgain(string startValue, IEnumerable<Write> writes)
	{
		var code = new HashSet<SyntaxNode>();
		foreach (var write in writes)
		{
			var readCode = new HashSet<SyntaxNode>();
			if (RunsFrom(write.Site, function => RunsForNewView(function) || IsOverride(function, "OnSizeAllocated"), readCode))
			{
				code.UnionWith(readCode);
			}
		}

		return code.Count is 0 ? startValue : RebuildAnalysis.GetHash(string.Join(" ", [startValue, .. code.SelectMany(static function => function.DescendantTokens()).Select(static token => token.Text)]));
	}

	bool CanKeep(ImmutableArray<Write> writes, IReadOnlyList<ViewSetting> settingsOfView)
	{
		var (view, property) = (writes[0].View, writes[0].Property);

		// Setting IsRefreshing loads the data again
		return property is not "IsRefreshing"
			&& !settingsOfView.Any(setting => IsBinding(setting, property))
			&& !(IsInput(property, view) && settingsOfView.Any(IsHandler))
			// An opening animation starts from the first value again
			&& !(writes.Any(static write => write.IsAnimation) && writes.All(write => RunsFrom(write.Site, RunsForNewView, [])))
			&& !writes.Any(write => write.Kind is ViewSettingKind.Binds
				|| RunsFrom(write.Site, HandlesInput, [])
				|| write.Values.Any(value => Uses(value, ReadsInput, []) || Uses(value, expression => IsNewAfterTheCopy(expression, value), []))
				|| (property is ViewSettings.Children && RunsFrom(write.Site, RunsForNewView, [])));
	}

	// The Text of a Button is no input
	bool IsInput(string property, string view) => inputProperties.Contains(property) || (property is "Text" && CodeSymbols.IsOrDerivesFrom(views[view], "InputView"));

	bool ReadsInput(ExpressionSyntax expression) =>
		ObjectReferenceFinder.GetObjectOfMember(expression) is ExpressionSyntax target && ObjectReferenceFinder.GetNameOfMember(expression) is SimpleNameSyntax name
		&& FindViews(target).Any(view => IsInput(name.Identifier.ValueText, view));

	/// <summary>Whether the copy changes what the expression reads: a counter that starts over, or a view when the whole value is a view</summary>
	bool IsNewAfterTheCopy(ExpressionSyntax expression, ExpressionSyntax value) => expression is SimpleNameSyntax or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax
		&& (IsLocalThatStartsOver(expression)
			|| (CodeSymbols.IsOrDerivesFrom(symbols.GetTypeOf(value), "VisualElement")
				? FindPlaces(expression).Any(placesWithNewViews.Contains) && !IsPartOfNumber(expression)
				: FindPlaces(expression).Any(placesWithNewValues.Contains)));

	// new Label().Row(_table.RowDefinitions.Count) isn't the table
	bool IsPartOfNumber(ExpressionSyntax expression) =>
		expression.Ancestors().TakeWhile(static ancestor => ancestor is MemberAccessExpressionSyntax).OfType<ExpressionSyntax>().Any(access => symbols.GetTypeOf(access)?.IsValueType is true);

	// var count = 0; button.Clicked += (_, _) => label.Text = $"{++count}";
	bool IsLocalThatStartsOver(ExpressionSyntax expression) =>
		symbols.GetSymbol(expression) is ILocalSymbol local
		&& symbols.GetDeclarations<SyntaxNode>([local]).FirstOrDefault(settings.Ui.IsCopied)?.FirstAncestorOrSelf<MemberDeclarationSyntax>() is MemberDeclarationSyntax member
		&& member.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => KeptValues.IsWritten(name) && !settings.Ui.IsCopied(name) && SymbolEqualityComparer.Default.Equals(symbols.GetSymbol(name), local));

	/// <summary>Whether the value uses such an expression, also through locals</summary>
	bool Uses(ExpressionSyntax value, Func<ExpressionSyntax, bool> isSearched, HashSet<ISymbol> readLocals) => value.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Any(expression =>
		isSearched(expression)
		|| (expression is IdentifierNameSyntax name && symbols.GetSymbol(name) is ILocalSymbol local && readLocals.Add(local)
			&& symbols.GetDeclarations<VariableDeclaratorSyntax>([local]).Any(declaration => declaration.Initializer?.Value is ExpressionSyntax source && Uses(source, isSearched, readLocals))));

	IEnumerable<ClassDeclarationSyntax> GetClassDeclarations() => symbols.GetDeclarations<ClassDeclarationSyntax>(owners.Select(static owner => owner.Type));

	IEnumerable<Write> ReadWrites(SyntaxNode node)
	{
		switch (node)
		{
			case AssignmentExpressionSyntax assignment when ObjectReferenceFinder.GetObjectOfMember(assignment.Left) is ExpressionSyntax target && ObjectReferenceFinder.GetNameOfMember(assignment.Left) is SimpleNameSyntax name:
				return FindViews(target).SelectMany(view => CreateWrites(view, [name.Identifier.ValueText], ViewSettingKind.Sets, node, [assignment.Right]));
			case InvocationExpressionSyntax call when symbols.FindLayoutOfNewChild(call) is ExpressionSyntax layout:
				return FindViews(layout).Select(view => new Write(view, ViewSettings.Children, null, ViewSettingKind.Sets, node, [.. GetArguments(call).SelectMany(GetItems)]));
			case InvocationExpressionSyntax call when symbols.FindAttachedSetter(call) is (ExpressionSyntax view, string property):
				return FindViews(view).SelectMany(found => CreateWrites(found, [property], ViewSettingKind.Sets, node, [.. GetArguments(call).Where(argument => argument != view)]));
			// grid.RowDefinitions.Add(new RowDefinition());
			case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Add", Expression: ExpressionSyntax definitions } } call
				when ObjectReferenceFinder.GetNameOfMember(definitions)?.Identifier.ValueText is string property && definitionsOfGrids.Contains(property) && ObjectReferenceFinder.GetObjectOfMember(definitions) is ExpressionSyntax grid:
				return FindViews(grid).SelectMany(view => CreateWrites(view, [property], ViewSettingKind.Sets, node, GetArguments(call)));
			case InvocationExpressionSyntax call when ObjectReferenceFinder.GetObjectOfMember(call.Expression) is ExpressionSyntax target:
				return FindViews(FindStartOfChain(target)).SelectMany(view => settings.ReadSettings(call)
					.SelectMany(setting => CreateWrites(view, setting.Property is string property ? [property] : [], setting.Kind, node, GetArguments(call)))
					.Concat(CreateWrites(view, GetAnimatedProperties(StatementReader.GetNameOfMethod(call)), ViewSettingKind.Sets, node, GetArguments(call)).Select(static write => write with { IsAnimation = true })));
			default:
				return [];
		}
	}

	IEnumerable<Write> CreateWrites(string view, ImmutableArray<string> properties, ViewSettingKind kind, SyntaxNode site, ImmutableArray<ExpressionSyntax> values) =>
		from property in properties
		let bindableProperty = symbols.FindBindableProperty(views[view], property) ?? symbols.FindAttachedProperty(property)
		where bindableProperty is not null
		select new Write(view, property, bindableProperty, kind, site, values);

	/// <summary>The members that can hold the view, without those that the copy doesn't give a new view</summary>
	IEnumerable<string> FindViews(ExpressionSyntax expression) => FindPlaces(expression).Where(views.ContainsKey).Distinct();

	IEnumerable<string> FindPlaces(ExpressionSyntax expression)
	{
		switch (ObjectReferenceFinder.GetInnerExpression(expression))
		{
			case BinaryExpressionSyntax check when check.IsKind(SyntaxKind.CoalesceExpression):
				return FindPlaces(check.Left);
			// var selected = isWeekly ? _weekButton : _dayButton;
			case ConditionalExpressionSyntax conditional:
				return FindPlaces(conditional.WhenTrue).Concat(FindPlaces(conditional.WhenFalse));
			case SimpleNameSyntax name when symbols.GetSymbol(name) is ILocalSymbol local:
				// After an await, the local still holds the old view. A button that is off while the app saves would stay off
				return symbols.GetDeclarations<SyntaxNode>([local]).FirstOrDefault() is SyntaxNode declaration && !HasAwait(declaration) ? GetValuesOfLocal(declaration).SelectMany(FindPlaces) : [];
			case SimpleNameSyntax name when symbols.GetSymbol(name) is ISymbol { IsStatic: false } member and (IFieldSymbol or IPropertySymbol):
				return owners.Where(owner => IsOrDerivesFrom(owner.Type, member.ContainingType)).Take(1).Select(owner => $"{owner.Place}.{member.Name}");
			case var access and (MemberAccessExpressionSyntax or MemberBindingExpressionSyntax)
				when symbols.GetSymbol(access) is ISymbol { IsStatic: false } member and (IFieldSymbol or IPropertySymbol) && ObjectReferenceFinder.GetObjectOfMember(access) is ExpressionSyntax target:
				// ((Card)bindable)._label
				var owner = owners.FirstOrDefault(owner => IsOrDerivesFrom(symbols.GetTypeOf(target), owner.Type)).Place;
				return (owner is null ? FindPlaces(target) : [owner]).Select(place => $"{place}.{member.Name}");
			default:
				return [];
		}
	}

	/// <summary>Whether such a method, event handler or lambda runs the code, also through other methods and properties</summary>
	/// <param name="readCode">Gets the functions on the way</param>
	bool RunsFrom(SyntaxNode code, Func<SyntaxNode, bool> isSearched, HashSet<SyntaxNode> readCode)
	{
		if (code.Ancestors().OfType<AnonymousFunctionExpressionSyntax>().FirstOrDefault(isSearched) is AnonymousFunctionExpressionSyntax lambda)
		{
			readCode.Add(lambda);
			return true;
		}

		var declaration = code.FirstAncestorOrSelf<MemberDeclarationSyntax>();
		if (declaration is not (MethodDeclarationSyntax or PropertyDeclarationSyntax) || symbols.GetDeclaredSymbol(declaration) is not ISymbol member || !readCode.Add(declaration))
		{
			return false;
		}

		usesOfMembers ??= FindUsesOfMembers();

		return isSearched(declaration) || usesOfMembers[member].Any(use => isSearched(use.Parent is MemberAccessExpressionSyntax access && access.Name == use ? access : use) || RunsFrom(use, isSearched, readCode));
	}

	/// <summary>Where the class calls or subscribes its methods, and sets its properties</summary>
	ILookup<ISymbol, SimpleNameSyntax> FindUsesOfMembers()
	{
		var names = new HashSet<string>(GetClassDeclarations().SelectMany(static declaration => declaration.Members).Select(static member => member switch
		{
			MethodDeclarationSyntax method => method.Identifier.ValueText,
			PropertyDeclarationSyntax property => property.Identifier.ValueText,
			_ => ""
		}));

		return GetClassDeclarations().SelectMany(static declaration => declaration.DescendantNodes().OfType<IdentifierNameSyntax>())
			.Where(name => names.Contains(name.Identifier.ValueText))
			.SelectMany(name => symbols.GetSymbol(name) is ISymbol member and (IMethodSymbol or IPropertySymbol) && (member is IMethodSymbol || KeptValues.IsWritten(name)) ? [(Name: name, Member: member.OriginalDefinition)] : ImmutableArray<(SimpleNameSyntax Name, ISymbol Member)>.Empty)
			.ToLookup<(SimpleNameSyntax Name, ISymbol Member), ISymbol, SimpleNameSyntax>(static use => use.Member, static use => use.Name, SymbolEqualityComparer.Default);
	}

	/// <summary>Whether the lambda or method runs when the user enters or selects something</summary>
	bool HandlesInput(SyntaxNode handler) => handler.Parent switch
	{
		// slider.ValueChanged += OnValueChanged;
		AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.AddAssignmentExpression) => IsEventOfView(assignment.Left) && !IsNamed(assignment.Left, eventsWithoutInput),
		// entry.OnTextChanged(Search);
		ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } when StatementReader.GetNameOfMethod(call).StartsWith("On", StringComparison.Ordinal) => IsEventOfView(call.Expression) && !IsNamed(call.Expression, eventsWithoutInput),
		// slider.Events().ValueChanged.Subscribe(ShowValue);
		ArgumentSyntax argument => FindWholeCall(argument).DescendantNodesAndSelf(node => node != argument).OfType<MemberAccessExpressionSyntax>()
			.Any(access => ReadsInput(access) || (access.Expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Events" } } && !IsNamed(access, eventsWithoutInput))),
		_ => false
	};

	/// <summary>Whether the lambda or method runs again when the page has its new views</summary>
	bool RunsForNewView(SyntaxNode function) => function switch
	{
		MethodDeclarationSyntax => runsOnAppearing && IsOverride(function, "OnAppearing"),
		{ Parent: AssignmentExpressionSyntax { Left: ExpressionSyntax subscribed } } => IsEventOfView(subscribed) && IsNamed(subscribed, eventsOfEveryNewView),
		{ Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: ExpressionSyntax called } } } => IsEventOfView(called) && IsNamed(called, eventsOfEveryNewView),
		_ => false
	};

	bool IsEventOfView(ExpressionSyntax member) => ObjectReferenceFinder.GetObjectOfMember(member) is ExpressionSyntax target && symbols.IsBindableObject(target) && !symbols.IsOfThisClass(target);

	/// <summary>A property that other code sets, or the children that it adds</summary>
	/// <param name="BindableProperty">Null for children</param>
	/// <param name="Values">The assigned value, or the arguments of the call</param>
	sealed record Write(string View, string Property, ISymbol? BindableProperty, ViewSettingKind Kind, SyntaxNode Site, ImmutableArray<ExpressionSyntax> Values, bool IsAnimation = false);
}