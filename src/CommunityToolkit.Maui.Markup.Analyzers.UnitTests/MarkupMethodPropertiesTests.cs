using System.Collections;
using System.Linq.Expressions;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class MarkupMethodPropertiesTests
{
	static readonly CSharpCompilation compilation = CSharpCompilation.Create(
		"App",
		references: ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(System.IO.Path.PathSeparator).Select(static path => MetadataReference.CreateFromFile(path)));

	delegate TBindable MethodWithItems<TBindable, TItem>(TBindable bindable, ReadOnlySpan<TItem> items);

	delegate TBindable MethodWithFlagAndItems<TBindable, TItem>(TBindable bindable, bool flag, ReadOnlySpan<TItem> items);

	// ListView and TabbedPage need a dispatcher
	[OneTimeSetUp]
	public void SetDispatcherProvider() => DispatcherProvider.SetCurrent(new MockDispatcherProvider());

	[OneTimeTearDown]
	public void ResetGlobalState()
	{
		DispatcherProvider.SetCurrent(null);
		// The test calls RegisterRoute too, with the string from CreateValue
		Routing.UnRegisterRoute("7");
	}

	// Runs each method, so that a new Markup method can't be missing from the names in MarkupMethodProperties, or wrong there
	[Test]
	public void FindSetProperties_EveryMarkupMethodOnEveryMauiType_FindsWhatTheMethodSets()
	{
		// Arrange
		Assert.That(MarkupSymbols.TryCreate(compilation, out var symbols), Is.True);
		var bindableTypes = typeof(BindableObject).Assembly.GetExportedTypes().Where(CanCreate).Select(static type => (Type: type, Symbol: GetSymbol(type), Properties: GetReadableProperties(type))).ToList();
		var differences = new SortedSet<string>(StringComparer.Ordinal);
		var methodsThatNeverRan = new SortedSet<string>(StringComparer.Ordinal);

		// Act
		foreach (var method in GetMarkupMethods())
		{
			var methodSymbol = GetSymbol(method.DeclaringType!).GetMembers(method.Name).OfType<IMethodSymbol>().Single(symbol => symbol.MetadataToken == method.MetadataToken);
			var ran = false;

			foreach (var (bindableType, typeSymbol, properties) in bindableTypes)
			{
				if (methodSymbol.ReduceExtensionMethod(typeSymbol) is not IMethodSymbol reducedMethod)
				{
					continue;
				}

				// A method for a property without a setter, such as Behaviors, adds to its collection
				string[] foundNames = [.. MarkupMethodProperties.FindSetProperties(reducedMethod, typeSymbol, symbols!).Where(static property => property.SetMethod is not null).Select(static property => property.Name)];

				if (TryRun(method, bindableType, properties, out var setNames))
				{
					ran = true;
					if (!setNames.ToHashSet().SetEquals(foundNames))
					{
						differences.Add($"{method} sets [{string.Join(", ", setNames)}] on {bindableType.Name}, and MarkupMethodProperties says [{string.Join(", ", foundNames)}]");
					}
				}
			}

			if (!ran)
			{
				methodsThatNeverRan.Add(method.ToString()!);
			}
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(differences, Is.Empty);
			Assert.That(methodsThatNeverRan, Is.Empty, "Add a value for the parameters to CreateValue");
		});
	}

	// The setters that the generator adds to Markup, and to an app for its own controls, can have the name of a method that sets other properties
	[TestCase("Microsoft.Maui.Controls.FontImageSource", "Size", "double", "")]
	[TestCase("Microsoft.Maui.Controls.Window", "Width", "double", "")]
	[TestCase("Microsoft.Maui.Controls.ColumnDefinition", "Width", "Microsoft.Maui.GridLength", "")]
	[TestCase("Badge", "Size", "int", "[System.CodeDom.Compiler.GeneratedCode(\"CommunityToolkit.Maui.Markup.SourceGenerators\", \"1.0.0.0\")]")]
	public void FindSetProperties_NameAlsoMeansOtherProperties_FindsThePropertyOfThatName(string typeName, string methodName, string valueType, string attribute)
	{
		// Arrange
		var source = CSharpSyntaxTree.ParseText(
			$$"""
			public class Badge : Microsoft.Maui.Controls.ContentView { public int Size { get; set; } }
			static class PlannedExtensions { {{attribute}} public static {{typeName}} {{methodName}}(this {{typeName}} element, {{valueType}} value) => element; }
			""");
		var compilationWithMethod = compilation.AddSyntaxTrees(source);
		Assert.That(MarkupSymbols.TryCreate(compilationWithMethod, out var symbols), Is.True);
		var type = compilationWithMethod.GetTypeByMetadataName(typeName)!;
		var method = compilationWithMethod.GetTypeByMetadataName("PlannedExtensions")!.GetMembers(methodName).OfType<IMethodSymbol>().Single();

		// Act
		var properties = MarkupMethodProperties.FindSetProperties(method, type, symbols!);

		// Assert
		Assert.That(properties, Is.EqualTo(type.GetMembers(methodName).OfType<IPropertySymbol>()).Using<ISymbol>(SymbolEqualityComparer.Default));
	}

	static INamedTypeSymbol GetSymbol(Type type) => compilation.GetTypeByMetadataName(type.FullName!)!;

	// Left out: Bind, which sets the type's default property that an app can change, the methods whose caller passes the BindableProperty, the two that set CarouselView.IndicatorView, which can't be read, and TryGetValue, which is for a ResourceDictionary
	static IEnumerable<MethodInfo> GetMarkupMethods() => typeof(ViewExtensions).Assembly.GetExportedTypes()
		.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
		.Where(static method => method.IsDefined(typeof(ExtensionAttribute))
			&& method.Name is not (nameof(AppBuilderExtensions.UseMauiCommunityToolkitMarkup) or nameof(ObjectExtensions.Assign) or nameof(ResourceDictionaryExtensions.TryGetValue) or nameof(IndicatorViewExtensions.LinkTo) or nameof(CarouselViewExtensions.IndicatorView))
			&& !method.Name.StartsWith("Bind", StringComparison.Ordinal)
			// ShellFlyoutBehavior and the others set an attached property, which can be the one that a property of a Shell or its items reads
			&& !(method.DeclaringType == typeof(ShellExtensions) && method.Name.StartsWith("Shell", StringComparison.Ordinal))
			&& !method.ToString()!.Contains(nameof(BindableProperty), StringComparison.Ordinal));

	// The old layouts in the Compatibility namespace throw unless the app turns them on
	static bool CanCreate(Type type) => type.IsSubclassOf(typeof(BindableObject))
		&& type.Namespace is not "Microsoft.Maui.Controls.Compatibility"
		&& type is { IsAbstract: false, ContainsGenericParameters: false }
		&& (type.GetConstructor(Type.EmptyTypes) is not null || type.IsSubclassOf(typeof(ItemsLayout)));

	// An ItemsLayout needs its orientation
	static BindableObject Create(Type type) => (BindableObject)(type.IsSubclassOf(typeof(ItemsLayout)) ? Activator.CreateInstance(type, ItemsLayoutOrientation.Vertical) : Activator.CreateInstance(type))!;

	static List<(string Name, Func<BindableObject, (object? Value, bool IsSet)> Read)> GetReadableProperties(Type type)
	{
		List<(string Name, BindableProperty Property)> bindableProperties =
		[
			.. type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
				.Where(static field => field.FieldType == typeof(BindableProperty))
				.Select(static field => (Name: field.Name[..^"Property".Length], Property: (BindableProperty)field.GetValue(null)!))
				.Where(field => type.GetMember(field.Name) is not [])
		];

		// ScrollView.Content has no BindableProperty
		var plainProperties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.Where(property => property is { CanRead: true, SetMethod.IsPublic: true } && property.GetIndexParameters() is [] && !bindableProperties.Exists(bindableProperty => bindableProperty.Name == property.Name));

		return
		[
			.. bindableProperties.Select(static field => (field.Name, (Func<BindableObject, (object?, bool)>)(bindable => (bindable.GetValue(field.Property), bindable.IsSet(field.Property))))),
			.. plainProperties.Select(static property => (property.Name, (Func<BindableObject, (object?, bool)>)(bindable => (GetValueOrNull(property, bindable), false))))
		];
	}

	// HybridWebView has a property that throws until it's set
	static object? GetValueOrNull(PropertyInfo property, BindableObject bindable)
	{
		try
		{
			return property.GetValue(bindable);
		}
		catch (TargetInvocationException)
		{
			return null;
		}
	}

	static bool TryRun(MethodInfo method, Type bindableType, List<(string Name, Func<BindableObject, (object? Value, bool IsSet)> Read)> properties, out IReadOnlyList<string> setNames)
	{
		var bindable = Create(bindableType);

		// Reading the value also creates the ones that MAUI creates on demand, such as Grid.RowDefinitions
		var statesBefore = properties.ConvertAll(property => property.Read(bindable));

		try
		{
			Call(method, bindable);
		}
		catch (Exception exception) when (exception is TargetInvocationException or NotSupportedException)
		{
			setNames = [];
			return false;
		}

		setNames =
		[
			.. properties
				.Where((property, index) => !property.Read(bindable).Equals(statesBefore[index]))
				.Select(static property => property.Name)
				.Distinct(StringComparer.Ordinal)
				// MAUI works out IsEnabled again whenever a command or its parameter changes
				.Where(name => name is not nameof(VisualElement.IsEnabled) || !method.Name.StartsWith("Command", StringComparison.Ordinal))
				// A Label clears its FormattedText when Text is set, and the other way round
				.Where(name => bindable is not Label || name is not ("Text" or "FormattedText") || method.Name == name || (method.Name, name) is (nameof(LabelExtensions.AddSpans), "FormattedText"))
				// A Slider and a Stepper move Value back into the range when a bound changes
				.Where(name => bindable is not (Slider or Stepper) || name is not nameof(Slider.Value) || method.Name is not (nameof(Slider.Minimum) or nameof(Slider.Maximum) or nameof(SliderExtensions.Range)))
				// An IndicatorView sets these itself when it gets its items or its template
				.Where(name => bindable is not IndicatorView || name is not (nameof(IndicatorView.Count) or nameof(IndicatorView.IndicatorLayout)) || method.Name == name)
				// A Transform calculates its Value from the other properties
				.Where(name => bindable is not Transform || name is not "Value")
				// A DatePicker moves Date back into the range when a bound changes
				.Where(name => bindable is not DatePicker || name is not nameof(DatePicker.Date) || method.Name is not (nameof(DatePicker.MinimumDate) or nameof(DatePicker.MaximumDate) or nameof(DatePickerExtensions.Range)))
				// A Picker writes its selection again when its items change
				.Where(name => bindable is not Picker || name is not (nameof(Picker.SelectedIndex) or nameof(Picker.SelectedItem)) || method.Name is not (nameof(Picker.Items) or nameof(Picker.ItemsSource)))
				// A SearchBar sets IsEnabled again when its command or parameter changes
				.Where(name => bindable is not SearchBar || name is not "IsEnabled" || method.Name == name)
				// A TabbedPage selects a page when its pages change
				.Where(name => bindable is not TabbedPage || name is not ("SelectedItem" or "CurrentPage") || method.Name == name)
				// These follow another property of the same object, and the first item becomes the current one
				.Where(name => method.Name == name || (bindable, name) is not ((BaseShellItem, "FlyoutIcon") or (BackButtonBehavior, "IsEnabled") or (SearchHandler, "IsSearchEnabled" or "ClearPlaceholderEnabled") or (ShellItem or ShellSection, "CurrentItem") or (Shell, "CurrentItem" or "CurrentState" or "Title")))
		];
		return true;
	}

	static void Call(MethodInfo method, BindableObject bindable)
	{
		if (method.IsGenericMethodDefinition)
		{
			var receiverType = method.GetParameters()[0].ParameterType;
			method = method.MakeGenericMethod([.. method.GetGenericArguments().Select(argument => argument == receiverType ? bindable.GetType()
				: argument.BaseType == typeof(Enum) ? typeof(DayOfWeek)
				: argument.BaseType == typeof(Page) ? typeof(ContentPage)
				: typeof(object))]);
		}

		Type[] valueTypes = [.. method.GetParameters().Skip(1).Select(static parameter => parameter.ParameterType)];
		if (valueTypes is [{ IsByRefLike: true, GenericTypeArguments: [Type itemType] }])
		{
			typeof(MarkupMethodPropertiesTests).GetMethod(nameof(CallWithItem), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(method.ReturnType, itemType).Invoke(null, [method, bindable, CreateValue(itemType)]);
			return;
		}

		// Behaviors(inheritBindingContext, behaviors)
		if (valueTypes is [Type flagType, { IsByRefLike: true, GenericTypeArguments: [Type flaggedItemType] }] && flagType == typeof(bool))
		{
			typeof(MarkupMethodPropertiesTests).GetMethod(nameof(CallWithFlagAndItem), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(method.ReturnType, flaggedItemType).Invoke(null, [method, bindable, CreateValue(flaggedItemType)]);
			return;
		}

		// A FlyoutPage is already closed, so false changes nothing
		object?[] values = method.Name is nameof(FlyoutPage.IsPresented)
			? [true]
			: method.DeclaringType == typeof(PathExtensions) && valueTypes is [Type textType] && textType == typeof(string) ? ["M0,0 L1,1"] : [.. valueTypes.Select(CreateValue)];
		method.Invoke(null, [bindable, .. values]);
	}

	// Reflection can't pass a span
	static void CallWithFlagAndItem<TBindable, TItem>(MethodInfo method, TBindable bindable, TItem item) => method.CreateDelegate<MethodWithFlagAndItems<TBindable, TItem>>()(bindable, false, [item]);

	static void CallWithItem<TBindable, TItem>(MethodInfo method, TBindable bindable, TItem item) => method.CreateDelegate<MethodWithItems<TBindable, TItem>>()(bindable, [item]);

	// A value type that is missing here gets its default value, which is enough unless MAUI creates the property's value on demand.
	// No control's own SafeAreaEdges is SoftInput.
	static object CreateValue(Type type) => (Nullable.GetUnderlyingType(type) ?? type) switch
	{
		// Also a number, so that Grid.RowDefinitions and Grid.ColumnDefinitions can read it
		var valueType when valueType == typeof(string) || valueType == typeof(object) => "7",
		var valueType when valueType == typeof(Thickness) => new Thickness(7),
		var valueType when valueType == typeof(double) => 0.5,
		var valueType when valueType == typeof(AppTheme) => AppTheme.Dark,
		var valueType when valueType == typeof(ToolbarItemOrder) => ToolbarItemOrder.Primary,
		var valueType when valueType == typeof(SafeAreaRegions) => SafeAreaRegions.SoftInput,
		var valueType when valueType == typeof(SafeAreaEdges) => new SafeAreaEdges(SafeAreaRegions.SoftInput),
		// Not 0, which GridItemsLayout.Span ignores
		var valueType when valueType == typeof(int) => 7,
		// Inside a DatePicker's default range, because .NET MAUI ignores a bound on the wrong side of the other one
		var valueType when valueType == typeof(DateTime) => new DateTime(2000, 1, 1),
		var valueType when valueType == typeof(DateOnly) => new DateOnly(2000, 1, 1),
		{ IsValueType: true } valueType => Activator.CreateInstance(valueType)!,
		var valueType when valueType == typeof(Color) => Colors.Teal,
		var valueType when valueType == typeof(Keyboard) => Keyboard.Email,
		var valueType when valueType == typeof(Uri) => new Uri("https://example.com/"),
		var valueType when valueType == typeof(RowDefinitionCollection) => new RowDefinitionCollection(),
		var valueType when valueType == typeof(ColumnDefinitionCollection) => new ColumnDefinitionCollection(),
		var valueType when valueType == typeof(Brush) => new SolidColorBrush(Colors.Teal),
		var valueType when valueType == typeof(Geometry) => new RectangleGeometry(),
		var valueType when valueType == typeof(IShape) => new RoundRectangle(),
		var valueType when valueType == typeof(IDrawable) => new EmptyDrawable(),
		var valueType when valueType == typeof(Transform) => new RotateTransform(7),
		var valueType when valueType == typeof(GradientStop) => new GradientStop(),
		var valueType when valueType == typeof(DoubleCollection) => new DoubleCollection([7]),
		var valueType when valueType == typeof(PointCollection) => new PointCollection([new Point(7, 7)]),
		var valueType when valueType == typeof(double[]) => new[] { 7.0 },
		var valueType when valueType == typeof(Point[]) => new[] { new Point(7, 7) },
		var valueType when valueType == typeof(ImageSource) => ImageSource.FromFile("a.png"),
		var valueType when valueType == typeof(Button.ButtonContentLayout) => new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Right, 7),
		var valueType when valueType == typeof(ICommand) => new Command(static () => { }),
		var valueType when valueType == typeof(IEnumerable) || valueType == typeof(IList) => new[] { "text" },
		var valueType when valueType == typeof(BindingBase) => Binding.Create(static (string item) => item.Length),
		var valueType when valueType == typeof(DataTemplate) => new DataTemplate(static () => new Label()),
		var valueType when valueType == typeof(ControlTemplate) => new ControlTemplate(static () => new Label()),
		var valueType when valueType == typeof(Func<object>) => (Func<object>)(static () => new Label()),
		var valueType when valueType == typeof(Func<object, DataTemplate>) => (Func<object, DataTemplate>)(static _ => new DataTemplate(static () => new Label())),
		var valueType when valueType == typeof(IItemsLayout) || valueType == typeof(LinearItemsLayout) => new LinearItemsLayout(ItemsLayoutOrientation.Horizontal),
		var valueType when valueType == typeof(IndicatorView) => new IndicatorView(),
		var valueType when valueType == typeof(IList<object>) => new List<object> { "text" },
		var valueType when valueType == typeof(Span) => new Span(),
		// A FlyoutPage's flyout needs a title
		var valueType when valueType == typeof(Page) => new ContentPage { Title = "7" },
		var valueType when valueType == typeof(View) || valueType == typeof(IView) => new Label(),
		var valueType when valueType == typeof(Page) => new ContentPage(),
		var valueType when valueType == typeof(Keyboard) => Keyboard.Email,
		// A Shell can't show a tab bar without a page
		var valueType when valueType == typeof(ShellItem) => (ShellItem)new ContentPage(),
		var valueType when valueType == typeof(ShellSection) => new Tab(),
		var valueType when valueType == typeof(ShellContent) => new ShellContent(),
		var valueType when valueType == typeof(ShellContentQueryParameter) => new ShellContentQueryParameter(),
		var valueType when valueType == typeof(MenuItem) => new MenuItem(),
		var valueType when valueType == typeof(SearchHandler) => new SearchHandler(),
		var valueType when valueType == typeof(BackButtonBehavior) => new BackButtonBehavior(),
		var valueType when valueType == typeof(ITitleBar) => new TitleBar(),
		var valueType when valueType == typeof(FlyoutBase) => new MenuFlyout(),
		var valueType when valueType == typeof(IMenuElement) => new MenuFlyoutItem(),
		var valueType when valueType == typeof(MenuBarItem) || valueType == typeof(ToolbarItem) || valueType == typeof(KeyboardAccelerator) => Activator.CreateInstance(valueType)!,
		var valueType when valueType == typeof(Style) => new Style(typeof(VisualElement)),
		var valueType when valueType == typeof(WebViewSource) => new UrlWebViewSource { Url = "https://example.com" },
		var valueType when valueType == typeof(CookieContainer) => new CookieContainer(),
		var valueType when valueType == typeof(DataTemplateSelector) => new LabelTemplateSelector(),
		var valueType when valueType == typeof(Behavior) => new EmptyBehavior(),
		var valueType when valueType == typeof(Shadow) => new Shadow(),
		var valueType when valueType == typeof(ResourceDictionary) => new ResourceDictionary(),
		var valueType when valueType == typeof(Effect) => Effect.Resolve("Tests.Unknown"),
		var valueType when valueType.IsSubclassOf(typeof(Delegate)) => CreateEmptyDelegate(valueType),
		{ IsGenericType: true } valueType when valueType.GetGenericTypeDefinition() == typeof(Style<>) => Activator.CreateInstance(valueType, new Style(valueType.GenericTypeArguments[0]))!,
		_ => throw new NotSupportedException(type.Name)
	};

	static Delegate CreateEmptyDelegate(Type type)
	{
		var method = type.GetMethod(nameof(Action.Invoke))!;
		return Expression.Lambda(type, Expression.Default(method.ReturnType), method.GetParameters().Select(static parameter => Expression.Parameter(parameter.ParameterType))).Compile();
	}

	sealed class EmptyBehavior : Behavior<BindableObject>;

	sealed class EmptyDrawable : IDrawable
	{
		public void Draw(ICanvas canvas, RectF dirtyRect) { }
	}

	sealed class LabelTemplateSelector : DataTemplateSelector
	{
		protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => new(static () => new Label());
	}
}