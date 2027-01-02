using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

enum ViewSettingKind
{
	/// <summary><c>label.Text = "a";</c></summary>
	Sets,
	/// <summary><c>label.Bind(Label.TextProperty, "Name");</c></summary>
	Binds,
	/// <summary><c>entry.TextChanged += OnTextChanged;</c></summary>
	Handles
}

/// <summary>Something that the code which builds the UI does to a view</summary>
/// <param name="Property">The property that it sets or binds. Null when it can be any property</param>
/// <param name="Code">The code that decides the value</param>
sealed record ViewSetting(ViewSettingKind Kind, string? Property, ImmutableArray<SyntaxNode> Code);

/// <summary>Finds what the code that builds the UI does to each view, also through locals, fluent calls, <c>Invoke</c>, and the methods that create or get the view</summary>
/// <remarks>What it can't follow counts for every view. So an edit can count for too many views, but never for too few. The known exceptions are a view that an object of the app remembers (<c>tabs.Add(_label); tabs.GetSelected().Text = "a";</c>), a style in the <c>Resources</c> of a view other than the page, an argument of a lambda that a local holds, and <c>SetValue</c> in a method of the app.</remarks>
sealed class ViewSettings
{
	/// <summary>The name of the setting for a layout whose children the UI code adds</summary>
	public const string Children = nameof(Children);

	static readonly ViewSetting handler = new(ViewSettingKind.Handles, null, []);
	static readonly string?[] positionsInGrid = ["Row", "RowSpan", "Column", "ColumnSpan"];

	readonly CodeSymbols symbols;
	readonly ObjectReferenceFinder references;

	// The names and expressions of the same view point to each other: a member, a local, a parameter, a method that returns the view, and the code that creates it
	readonly Dictionary<object, object> sameViews = [];
	readonly List<(object View, ViewSetting Setting)> settings = [];
	readonly IEnumerable<string> viewsOfBaseClass;
	readonly Dictionary<ISymbol, ImmutableArray<ViewSetting>> settingsOfControls = new(SymbolEqualityComparer.Default);
	readonly Dictionary<SyntaxNode, ImmutableArray<object>> viewsInCode = [];

	HashSet<object> createdViews = [];
	HashSet<object> unknownViews = [];
	HashSet<object> viewsFromMethodsOfApp = [];
	bool didReadUiCode;

	public ViewSettings(IReadOnlyCollection<StatementFacts> statements, IEnumerable<string> viewsOfBaseClass, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		this.symbols = symbols;
		this.references = references;
		this.viewsOfBaseClass = viewsOfBaseClass;
		Ui = new(statements, symbols, references);
	}

	public UiCode Ui { get; }

	/// <summary>Everything that the UI code does to the view, in the order of the code. Null when the view comes from code that can't be read</summary>
	/// <param name="place">The member that holds the view</param>
	public IReadOnlyList<ViewSetting>? Find(string place)
	{
		// In most classes, no other code gives the views a value
		if (!didReadUiCode)
		{
			didReadUiCode = true;
			ReadUiCode();
		}

		var view = FindView(place);

		return IsKnown(view)
			? [.. settings.Where(setting => FindView(setting.View) is var other && (Equals(other, view) || CanBeAnyView(other))).Select(static setting => setting.Setting)]
			: null;
	}

	/// <summary>The properties that a call on a view sets or binds</summary>
	public IEnumerable<ViewSetting> ReadSettings(InvocationExpressionSyntax call)
	{
		var name = StatementReader.GetNameOfMethod(call);
		var isBinding = name.StartsWith("Bind", StringComparison.Ordinal) || name.Contains("Binding") || name.Contains("DynamicResource") || name.Contains("AppTheme");
		var properties = call.ArgumentList.Arguments.Select(argument => symbols.FindNameOfBindableProperty(argument.Expression)).OfType<string>().ToList();
		if (properties.Count > 0)
		{
			return properties.Select(property => isBinding ? new(ViewSettingKind.Binds, property, []) : Set(property, GetCode(call)));
		}

		if (symbols.GetSymbol(call) is not IMethodSymbol method || !CodeSymbols.IsMauiSymbol(method.ReducedFrom ?? method))
		{
			return [Set(null, GetCode(call))];
		}

		if (name.StartsWith("On", StringComparison.Ordinal) || name.EndsWith("Command", StringComparison.Ordinal))
		{
			return [handler];
		}

		return name is "Bind" or "BindTwoWay"
			? [new(ViewSettingKind.Binds, null, [])]
			: MarkupMethodPropertyNames.Get(name, MarkupMethodPropertyNames.GetValueCount(method)).Select(property => Set(property, GetCode(call)));
	}

	static bool HasKey(SyntaxNode change) => change is AssignmentExpressionSyntax { Left: ElementAccessExpressionSyntax } or InvocationExpressionSyntax { ArgumentList.Arguments.Count: 2 };

	static IEnumerable<ExpressionSyntax> GetTargets(ExpressionSyntax target) => target is TupleExpressionSyntax tuple ? tuple.Arguments.SelectMany(static argument => GetTargets(argument.Expression)) : [target];

	// new Style(typeof(Label)) can hold any property
	static ViewSetting Set(string? property, params ImmutableArray<SyntaxNode> code) =>
		new(ViewSettingKind.Sets, property is "Style" or "StyleClass" or "Triggers" or "Behaviors" ? null : property, code);

	static ExpressionSyntax? GetReceiver(InvocationExpressionSyntax call) => ObjectReferenceFinder.GetObjectOfMember(call.Expression);

	static ParameterSyntax? GetFirstParameter(AnonymousFunctionExpressionSyntax lambda) => lambda switch
	{
		SimpleLambdaExpressionSyntax simple => simple.Parameter,
		ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [var parameter, ..] } => parameter,
		AnonymousMethodExpressionSyntax { ParameterList.Parameters: [var parameter, ..] } => parameter,
		_ => null
	};

	// Theme.GetTitle(this) and this.GetTitle() can return any view of the page
	static bool GetsPage(InvocationExpressionSyntax call) => GetReceiver(call) is ThisExpressionSyntax || call.ArgumentList.Arguments.Any(static argument => argument.Expression is ThisExpressionSyntax);

	static bool IsAddOfGrid(IMethodSymbol method) => method is { Name: "Add" or "AddWithSpan", ContainingType.Name: "GridExtensions" } && CodeSymbols.IsMauiSymbol(method);

	bool IsKnown(object view) => createdViews.Contains(view) && !unknownViews.Contains(view) && !viewsFromMethodsOfApp.Contains(view);

	bool CanBeAnyView(object view) => !IsKnown(view) && (unknownViews.Contains(view) || !viewsFromMethodsOfApp.Contains(view));

	object FindView(object name)
	{
		while (sameViews.TryGetValue(name, out var other))
		{
			name = other;
		}

		return name;
	}

	void Join(object first, object second)
	{
		if (FindView(first) is var view && FindView(second) is var other && !Equals(view, other))
		{
			sameViews[view] = other;
		}
	}

	void ReadUiCode()
	{
		var viewsGivenToOtherCode = new List<(ExpressionSyntax View, ViewSetting Setting)>();
		foreach (var node in Ui.Nodes)
		{
			Read(node);
			viewsGivenToOtherCode.AddRange(FindViewsGivenToOtherCode(node));
		}

		settings.AddRange(viewsGivenToOtherCode.SelectMany(given => FindViewsIn(given.View).Select(view => (view, given.Setting))));
		// var card = Theme.Style(_title); card.Text = "a"; can also change the title
		foreach (var call in viewsFromMethodsOfApp.OfType<ExpressionSyntax>().ToList())
		{
			var settingsOfCall = settings.Where(setting => Equals(FindView(setting.View), FindView(call))).Select(static setting => setting.Setting).ToList();
			if (settingsOfCall.Count > 0)
			{
				// Without Except, each of these calls could double the settings
				settings.AddRange([.. FindViewsIn(call).SelectMany(view => settingsOfCall.Select(setting => (FindView(view), setting))).Except(settings)]);
			}
		}

		createdViews = [.. createdViews.Concat(viewsOfBaseClass).Select(FindView)];
		unknownViews = [.. unknownViews.Select(FindView)];
		viewsFromMethodsOfApp = [.. viewsFromMethodsOfApp.Select(FindView)];
	}

	void Read(SyntaxNode node)
	{
		switch (node)
		{
			case VariableDeclaratorSyntax { Initializer.Value: ExpressionSyntax value }:
				ReadDeclaration(node, value);
				break;
			case PropertyDeclarationSyntax { Initializer.Value: ExpressionSyntax value }:
				ReadDeclaration(node, value);
				break;
			case AssignmentExpressionSyntax assignment:
				ReadAssignment(assignment);
				break;
			case InvocationExpressionSyntax call when references.IsContentCall(call):
				ReadContentCall(call);
				break;
			case InvocationExpressionSyntax call when !StatementReader.IsNameOf(call):
				ReadCall(call);
				break;
			case BaseObjectCreationExpressionSyntax creation when symbols.IsBindableObject(creation):
				createdViews.Add(creation);
				if (creation.Initializer?.IsKind(SyntaxKind.CollectionInitializerExpression) is true)
				{
					settings.Add((creation, Set(Children, creation)));
					AddSettingsOfViews(creation.Initializer.Expressions.OfType<InitializerExpressionSyntax>().SelectMany(ReadSettingsOfElement));
				}

				settings.AddRange(ReadSettingsOfControl(creation).Select(setting => ((object)creation, setting)));
				break;
			case CollectionExpressionSyntax layout when symbols.IsBindableObject(layout):
				createdViews.Add(layout);
				if (layout.Elements.Count > 0)
				{
					settings.Add((layout, Set(Children, layout)));
				}

				break;
		}
	}

	void ReadDeclaration(SyntaxNode declaration, ExpressionSyntax value)
	{
		if (symbols.GetDeclaredSymbol(declaration) is ISymbol variable && symbols.GetKind(variable) is ValueKind.View)
		{
			Join(GetName(variable), Resolve(value));
		}
	}

	void ReadAssignment(AssignmentExpressionSyntax assignment)
	{
		if (assignment is { Parent: InitializerExpressionSyntax { Parent: BaseObjectCreationExpressionSyntax creation }, Left: SimpleNameSyntax name })
		{
			settings.Add((creation, Set(name.Identifier.ValueText, assignment.Right)));
			ReadSetter(name, assignment);
			return;
		}

		foreach (var target in GetTargets(assignment.Left))
		{
			if (symbols.GetKind(target) is ValueKind.View && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
			{
				Join(Resolve(target), Resolve(assignment.Right));
			}

			if (symbols.GetSymbol(target) is IEventSymbol)
			{
				AddSettings(target, handler, code: []);
			}
			else
			{
				AddChange(target, assignment);
				AddSettings(target, null, [assignment.Right]);
				ReadSetter(target, assignment);
			}
		}
	}

	// this.Content(grid); is Content = grid;
	void ReadContentCall(InvocationExpressionSyntax call)
	{
		Join(ObjectReference.Content, Resolve(call.ArgumentList.Arguments[0].Expression));
		if (symbols.FindMauiProperty("Content") is IPropertySymbol content)
		{
			Ui.AddChange(content, call.ArgumentList);
		}
	}

	void ReadSetter(ExpressionSyntax target, AssignmentExpressionSyntax assignment)
	{
		if (symbols.GetSymbol(target) is IPropertySymbol { SetMethod.Parameters: [.., IParameterSymbol value] } property && symbols.IsInThisProject(property))
		{
			Ui.AddCall(property, assignment);
			Ui.AddChange(value, assignment.Right);
		}
	}

	void AddSettingsOfViews(IEnumerable<(ExpressionSyntax View, ViewSetting Setting)> settingsOfViews) =>
		settings.AddRange(settingsOfViews.Select(given => (Resolve(given.View), given.Setting)));

	/// <summary>What a call does to the views among its arguments: <c>Grid.SetRow(label, 1)</c> and <c>grid.Add(label, 0, 1)</c></summary>
	IEnumerable<(ExpressionSyntax View, ViewSetting Setting)> ReadSettingsOfArguments(InvocationExpressionSyntax call) =>
		symbols.FindAttachedSetter(call) is (ExpressionSyntax view, string property) ? [(view, Set(property, GetCode(call)))]
		: symbols.GetSymbol(call) is IMethodSymbol method && IsAddOfGrid(method) ? SetOnViews(call.ArgumentList.Arguments.Select(static argument => argument.Expression), positionsInGrid, GetCode(call))
		: [];

	// new Grid { { label, 0, 1 } } calls Add(label, 0, 1). An Add of the app can set any property
	IEnumerable<(ExpressionSyntax View, ViewSetting Setting)> ReadSettingsOfElement(InitializerExpressionSyntax element)
	{
		var add = symbols.FindAddMethod(element);

		return SetOnViews(
			element.Expressions,
			add is not null && IsAddOfGrid(add) ? positionsInGrid : [null],
			[.. element.Expressions.Where(expression => symbols.GetKind(expression) is not ValueKind.View), .. add is null ? [] : symbols.GetDeclarations<SyntaxNode>([add])]);
	}

	IEnumerable<(ExpressionSyntax View, ViewSetting Setting)> SetOnViews(IEnumerable<ExpressionSyntax> values, string?[] properties, ImmutableArray<SyntaxNode> code) =>
		from view in values
		where symbols.GetKind(view) is ValueKind.View
		from property in properties
		select (view, Set(property, code));

	// style.Setters.Add(...) and Resources["Title"] = ... change what a view gets from the style and from the resources
	void AddChange(ExpressionSyntax changed, SyntaxNode change)
	{
		if (FindStart(changed) is not ISymbol symbol)
		{
			return;
		}

		Ui.AddChange(symbol, change);
		if (symbol.Name is "Resources" && CodeSymbols.IsMauiSymbol(symbol) && !HasKey(change))
		{
			// Resources.Add(new Style<Label>(...)) changes every label
			settings.Add((AddUnknownView(change), Set(null, change)));
		}
	}

	ISymbol? FindStart(ExpressionSyntax expression) => ObjectReferenceFinder.GetInnerExpression(expression) switch
	{
		MemberAccessExpressionSyntax { Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) } access when !references.IsType(access.Expression) => FindStart(access.Expression),
		InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax } call => FindStart(call.Expression),
		ElementAccessExpressionSyntax access => FindStart(access.Expression),
		var name and (SimpleNameSyntax or MemberAccessExpressionSyntax) when symbols.GetSymbol(name) is ISymbol symbol and not IMethodSymbol => symbol,
		_ => null
	};

	// _card.Shadow.Radius = 5; changes the shadow, and with it the card
	void AddSettings(ExpressionSyntax changed, ViewSetting? setting, ImmutableArray<SyntaxNode> code)
	{
		for (var current = changed; current is not null; current = ObjectReferenceFinder.GetObjectOfMember(current) ?? (current as ElementAccessExpressionSyntax)?.Expression)
		{
			if (ObjectReferenceFinder.GetObjectOfMember(current) is ExpressionSyntax target and not (ThisExpressionSyntax or BaseExpressionSyntax) && !references.IsType(target) && symbols.IsBindableObject(target))
			{
				settings.Add((Resolve(target), setting ?? Set(ObjectReferenceFinder.GetNameOfMember(current)?.Identifier.ValueText, code)));
			}
		}
	}

	// new Heading("start"), where the constructor sets the text
	IEnumerable<ViewSetting> ReadSettingsOfControl(BaseObjectCreationExpressionSyntax creation) =>
		GetSettingsOfControl(symbols.GetSymbol(creation)?.ContainingType).Concat(creation.ArgumentList is ArgumentListSyntax arguments && GetCode(arguments) is { IsEmpty: false } code ? [Set(null, code)] : []);

	/// <summary>What the app's own control does to itself</summary>
	ImmutableArray<ViewSetting> GetSettingsOfControl(ITypeSymbol? type)
	{
		if (type is not INamedTypeSymbol control || !symbols.IsInThisProject(control))
		{
			return [];
		}

		if (!settingsOfControls.TryGetValue(control.OriginalDefinition, out var settingsOfControl))
		{
			settingsOfControls[control.OriginalDefinition] = settingsOfControl =
			[
				.. from declaration in symbols.GetDeclarationsWithBaseTypes(control)
				   from setting in declaration.DescendantNodes().SelectMany(node => ReadSettingOfThis(node).Concat(ReadSettingThroughOtherCode(node, control)))
				   select setting
			];
		}

		return settingsOfControl;
	}

	// Theme.Apply(this) in the constructor, and ((Tag)bindable).Text = "a" in a propertyChanged callback
	IEnumerable<ViewSetting> ReadSettingThroughOtherCode(SyntaxNode node, INamedTypeSymbol control) => node switch
	{
		// Grid.SetRow((Tag)bindable, 1) in a propertyChanged callback
		InvocationExpressionSyntax call when symbols.FindAttachedSetter(call) is (ExpressionSyntax view, string property) && IsOtherNameOfControl(view, control) => [Set(property, GetCode(call))],
		InvocationExpressionSyntax call when IsCodeOfApp(call) && call.ArgumentList.Arguments.Any(static argument => argument.Expression is ThisExpressionSyntax) => [Set(null, GetCode(call))],
		AssignmentExpressionSyntax assignment when IsOtherNameOfControl(ObjectReferenceFinder.GetObjectOfMember(assignment.Left), control) => [Set(ObjectReferenceFinder.GetNameOfMember(assignment.Left)?.Identifier.ValueText, assignment.Right)],
		InvocationExpressionSyntax call when IsOtherNameOfControl(GetReceiver(call), control) => ReadSettings(call),
		_ => []
	};

	bool IsOtherNameOfControl(ExpressionSyntax? expression, INamedTypeSymbol control) =>
		expression is not (null or ThisExpressionSyntax or BaseExpressionSyntax)
		&& symbols.GetTypeOf(expression) is INamedTypeSymbol type
		&& symbols.IsInThisProject(type)
		&& CodeSymbols.GetTypeAndBaseTypes(control).Any(current => SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, type.OriginalDefinition));

	IEnumerable<ViewSetting> ReadSettingOfThis(SyntaxNode node) => node switch
	{
		AssignmentExpressionSyntax { Parent: not InitializerExpressionSyntax, Left: SimpleNameSyntax name } assignment => [Set(name.Identifier.ValueText, assignment.Right)],
		AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax } access } assignment => [Set(access.Name.Identifier.ValueText, assignment.Right)],
		InvocationExpressionSyntax call when symbols.FindAttachedSetter(call) is (ThisExpressionSyntax, string property) => [Set(property, GetCode(call))],
		InvocationExpressionSyntax call when GetReceiver(call) is ThisExpressionSyntax || (GetReceiver(call) is null && symbols.GetSymbol(call) is IMethodSymbol method && CodeSymbols.IsMauiSymbol(method)) => ReadSettings(call),
		// public Heading() : this("start") and class Heading() : Title("start")
		ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax when node.ChildNodes().OfType<ArgumentListSyntax>().First() is var arguments && GetCode(arguments) is { IsEmpty: false } code => [Set(null, code)],
		_ => []
	};

	void ReadCall(InvocationExpressionSyntax call)
	{
		var receiver = FindBindableReceiver(call);
		foreach (var argument in call.ArgumentList.Arguments)
		{
			if (argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) && symbols.GetKind(argument.Expression) is ValueKind.View)
			{
				// new Label().Assign(out label)
				Join(Resolve(argument.Expression), receiver is null ? AddUnknownView(call) : Resolve(receiver));
			}
			else if (argument.Expression is AnonymousFunctionExpressionSyntax lambda && references.IsInvokedAtOnce(lambda, out var invokedObject) && invokedObject is not null
				&& GetFirstParameter(lambda) is ParameterSyntax parameter && symbols.GetDeclaredSymbol(parameter) is ISymbol view)
			{
				// new Label().Invoke(label => label.Text = "a")
				Join(GetName(view), Resolve(invokedObject));
				Ui.AddChange(view, invokedObject);
			}
			else if (symbols.GetKind(argument.Expression) is not ValueKind.View && (!argument.RefKindKeyword.IsKind(SyntaxKind.None) || IsCodeOfApp(call)))
			{
				// AddFruits(fruits) can change what the list contains
				AddChange(argument.Expression, call);
			}
		}

		AddSettingsOfViews(ReadSettingsOfArguments(call));

		if (!UiCode.IsHandlerMethod(StatementReader.GetNameOfMethod(call)))
		{
			AddChange(call, call);
		}

		if (Ui.FindMethod(call) is IMethodSymbol method)
		{
			ReadCallOfUiCode(call, method);
		}
		else if (symbols.FindLayoutOfNewChild(call) is ExpressionSyntax layout)
		{
			settings.Add((Resolve(layout), Set(Children, call)));
		}
		else if (receiver is not null)
		{
			settings.AddRange(ReadSettings(call).Select(setting => (Resolve(receiver), setting)));
		}
		else if (GetReceiver(call) is ExpressionSyntax changed && ObjectReferenceFinder.GetNameOfMember(changed)?.Identifier.ValueText is not (null or Children))
		{
			AddSettings(changed, null, [.. call.ArgumentList.Arguments.Select(static argument => argument.Expression)]);
		}
	}

	ExpressionSyntax? FindBindableReceiver(InvocationExpressionSyntax call) => GetReceiver(call) is ExpressionSyntax receiver && !references.IsType(receiver) && symbols.IsBindableObject(receiver) ? receiver : null;

	bool IsCodeOfApp(SyntaxNode use) => symbols.GetSymbol(use) is ISymbol symbol && symbols.IsInThisProject(symbol);

	void ReadCallOfUiCode(InvocationExpressionSyntax call, IMethodSymbol method)
	{
		Ui.AddCall(method, call);
		foreach (var (argument, index) in call.ArgumentList.Arguments.Select(static (argument, index) => (argument, index)))
		{
			var parameter = argument.NameColon is NameColonSyntax name
				? method.Parameters.FirstOrDefault(parameter => string.Equals(parameter.Name, name.Name.Identifier.ValueText, StringComparison.Ordinal))
				: method.Parameters.ElementAtOrDefault(Math.Min(index, method.Parameters.Length - 1));
			if (parameter is null || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword))
			{
				continue;
			}

			if (symbols.GetKind(parameter) is ValueKind.View)
			{
				Join(GetName(parameter), Resolve(argument.Expression));
			}

			Ui.AddChange(parameter, argument.Expression);
		}

		if (symbols.GetKind(call) is ValueKind.View)
		{
			foreach (var returned in symbols.GetDeclarations<SyntaxNode>([method]).SelectMany(CodeSymbols.GetReturnedExpressions))
			{
				Join(GetName(method), Resolve(returned));
			}
		}
	}

	/// <summary>The views that code of another class gets, which can set any of their properties</summary>
	IEnumerable<(ExpressionSyntax View, ViewSetting Setting)> FindViewsGivenToOtherCode(SyntaxNode node)
	{
		switch (node)
		{
			// Theme.Apply(label), label.Themed("dark") and new Label().Invoke(Theme.Apply)
			case InvocationExpressionSyntax call when !StatementReader.IsNameOf(call) && Ui.FindMethod(call) is null && (IsCodeOfApp(call) || RunsMethodOfApp(call)):
				var settingOfCall = Set(null, GetCode(call));
				return FindViews(call.ArgumentList).Concat(FindBindableReceiver(call) is ExpressionSyntax receiver ? [receiver] : []).Select(view => (view, settingOfCall));
			// new LabeledRow("Name", _name)
			case BaseObjectCreationExpressionSyntax { ArgumentList: ArgumentListSyntax arguments } creation when symbols.GetSymbol(creation) is ISymbol constructor && symbols.IsInThisProject(constructor):
				var settingOfConstructor = Set(null, [.. GetCode(arguments), .. symbols.GetDeclarations<SyntaxNode>([constructor.OriginalDefinition])]);
				return FindViews(arguments).Select(view => (view, settingOfConstructor));
			// new Card { Body = _name }
			case AssignmentExpressionSyntax assignment when symbols.GetKind(assignment.Right) is ValueKind.View && symbols.GetSymbol(assignment.Left) is IPropertySymbol property && symbols.IsInThisProject(property) && !symbols.IsOwnMember(property):
				return [(assignment.Right, Set(null, [.. symbols.GetDeclarations<SyntaxNode>([property.OriginalDefinition])]))];
			default:
				return [];
		}

		IEnumerable<ExpressionSyntax> FindViews(ArgumentListSyntax arguments) => arguments.Arguments
			.Select(static argument => argument.Expression)
			.Where(argument => symbols.GetKind(argument) is ValueKind.View);
	}

	bool RunsMethodOfApp(InvocationExpressionSyntax call) => !UiCode.IsHandlerMethod(StatementReader.GetNameOfMethod(call))
		&& call.ArgumentList.Arguments.Any(argument => argument.Expression is SimpleNameSyntax or MemberAccessExpressionSyntax && symbols.GetSymbol(argument.Expression) is IMethodSymbol method && symbols.IsInThisProject(method));

	// The layout that Theme.Apply(layout) gets can contain any of the views in its code
	IEnumerable<object> FindViewsIn(ExpressionSyntax given) =>
		given is ThisExpressionSyntax ? [AddUnknownView(given)] : Ui.Follow([given]).Where(static followed => !followed.IsCondition).SelectMany(followed => FindViewsInCode(followed.Node)).Distinct();

	ImmutableArray<object> FindViewsInCode(SyntaxNode code)
	{
		if (!viewsInCode.TryGetValue(code, out var views))
		{
			viewsInCode[code] = views =
			[
				.. code.DescendantNodesAndSelf().OfType<ExpressionSyntax>()
					.Where(expression => expression is BaseObjectCreationExpressionSyntax or CollectionExpressionSyntax or InvocationExpressionSyntax or ElementAccessExpressionSyntax or SimpleNameSyntax or MemberAccessExpressionSyntax
						&& (expression.Parent is not MemberAccessExpressionSyntax access || access.Name != expression)
						&& !references.IsType(expression) && symbols.IsBindableObject(expression) && !AddsNoView(expression))
					.Select(Resolve)
					.Distinct()
			];
		}

		return views;
	}

	// new Label().Framed().Text("a") contains new Label(). And static Border Framed(this View view) => new() { Content = view }; creates its own border around it
	bool AddsNoView(ExpressionSyntax expression) => expression switch
	{
		InvocationExpressionSyntax call when Ui.FindMethod(call) is null => (IsCodeOfApp(call) && !GetsPage(call)) || (GetReceiver(call) is ExpressionSyntax receiver && !references.IsType(receiver) && ReturnsReceiver(call, receiver)),
		ElementAccessExpressionSyntax or { Parent: ArgumentSyntax { RefKindKeyword.RawKind: not 0 } } => false,
		_ => Ui.IsCodeOfAnotherClass(expression) && IsOwnViewOfAnotherClass(expression)
	};

	bool IsOwnViewOfAnotherClass(ExpressionSyntax expression) => symbols.GetSymbol(expression) switch
	{
		_ when expression is BaseObjectCreationExpressionSyntax or CollectionExpressionSyntax => true,
		{ IsStatic: true } or IPropertySymbol { Name: "Parent" } => false,
		_ when expression.Parent is MemberBindingExpressionSyntax => false,
		ISymbol variable and (IParameterSymbol or ILocalSymbol) => symbols.GetDeclarations<SyntaxNode>([variable]).All(HasValueFromCodeAround),
		ISymbol member and (IFieldSymbol or IPropertySymbol) => expression is not MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax } access || (CodeSymbols.IsMauiSymbol(member) && IsOwnViewOfAnotherClass(access.Expression)),
		_ => false
	};

	// A variable with a view from the code around it adds no view: that code already counts. One from a dictionary or from view.Parent can hold any view
	bool HasValueFromCodeAround(SyntaxNode variable) => variable switch
	{
		VariableDeclaratorSyntax { Initializer.Value: ExpressionSyntax value } => IsView(value),
		SingleVariableDesignationSyntax { Parent: DeclarationPatternSyntax { Parent: IsPatternExpressionSyntax check } } => IsView(check.Expression),
		SingleVariableDesignationSyntax { Parent: DeclarationPatternSyntax { Parent: SwitchExpressionArmSyntax { Parent: SwitchExpressionSyntax choice } } } => IsView(choice.GoverningExpression),
		SingleVariableDesignationSyntax { Parent: DeclarationPatternSyntax { Parent: CasePatternSwitchLabelSyntax { Parent.Parent: SwitchStatementSyntax choice } } } => IsView(choice.Expression),
		ParameterSyntax => variable.Ancestors().OfType<AnonymousFunctionExpressionSyntax>().FirstOrDefault() is not AnonymousFunctionExpressionSyntax lambda || references.IsInvokedAtOnce(lambda, out _),
		_ => false
	};

	bool IsView(ExpressionSyntax value) => symbols.IsBindableObject(ObjectReferenceFinder.GetInnerExpression(value));

	ImmutableArray<SyntaxNode> GetCode(InvocationExpressionSyntax call) => [call.Expression is MemberAccessExpressionSyntax access ? access.Name : call.Expression, .. GetCode(call.ArgumentList)];

	// An edit of a child is no edit of its container. What a lambda does counts for the view that it changes, but it can also return the value
	ImmutableArray<SyntaxNode> GetCode(ArgumentListSyntax arguments) =>
		[
			.. arguments.Arguments
				.Where(argument => argument.Expression is AnonymousFunctionExpressionSyntax lambda ? ReturnsValue(lambda) : symbols.GetKind(argument.Expression) is not ValueKind.View)
				// Margins(left: 4) and Margins(top: 4)
				.SelectMany(static argument => argument.NameColon is NameColonSyntax name ? new SyntaxNode[] { name, argument.Expression } : [argument.Expression])
		];

	bool ReturnsValue(ExpressionSyntax lambda) => symbols.GetSymbol(lambda) is IMethodSymbol { ReturnsVoid: false, ReturnType.Name: not ("Task" or "ValueTask") };

	object GetName(ISymbol symbol) => symbol is ILocalSymbol or IParameterSymbol or IMethodSymbol ? references.GetPlace(symbol.OriginalDefinition) : ObjectReferenceFinder.GetPlaceOfMember(symbol);

	/// <summary>The name or the code that the expression gets its view from</summary>
	object Resolve(ExpressionSyntax expression)
	{
		switch (ObjectReferenceFinder.GetInnerExpression(expression))
		{
			case var creation and (BaseObjectCreationExpressionSyntax or CollectionExpressionSyntax):
				return creation;
			case ConditionalExpressionSyntax conditional:
				return JoinAll(conditional.WhenTrue, conditional.WhenFalse);
			case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression):
				return binary.Right is ThrowExpressionSyntax ? Resolve(binary.Left) : JoinAll(binary.Left, binary.Right);
			case DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax variable } when symbols.GetDeclaredSymbol(variable) is ISymbol declared:
				return GetName(declared);
			case SimpleNameSyntax name when symbols.GetSymbol(name) is ISymbol local and (ILocalSymbol or IParameterSymbol):
				return GetName(local);
			case var member and (SimpleNameSyntax or MemberAccessExpressionSyntax) when references.Find(member).Places is [string place, ..] && !place.Contains('#'):
				return place;
			case InvocationExpressionSyntax call when Ui.FindMethod(call) is IMethodSymbol method:
				return GetName(method);
			case InvocationExpressionSyntax call when GetReceiver(call) is ExpressionSyntax receiver && !references.IsType(receiver) && ReturnsReceiver(call, receiver):
				return Resolve(receiver);
			case InvocationExpressionSyntax call when IsCodeOfApp(call) && !GetsPage(call):
				viewsFromMethodsOfApp.Add(call);
				return call;
			case var other:
				return AddUnknownView(other);
		}
	}

	object JoinAll(ExpressionSyntax first, ExpressionSyntax second)
	{
		var view = Resolve(first);
		Join(view, Resolve(second));

		return view;
	}

	SyntaxNode AddUnknownView(SyntaxNode node)
	{
		unknownViews.Add(node);

		return node;
	}

	// T Row<T>(this T view, int row) returns the view, and grid.Children.First() doesn't
	bool ReturnsReceiver(InvocationExpressionSyntax call, ExpressionSyntax receiver) =>
		symbols.GetSymbol(call) is not IMethodSymbol method
		|| (method.ReducedFrom is IMethodSymbol extension && SymbolEqualityComparer.Default.Equals(extension.Parameters[0].Type, extension.ReturnType))
		|| SymbolEqualityComparer.Default.Equals(symbols.GetTypeOf(receiver), method.ReturnType);
}