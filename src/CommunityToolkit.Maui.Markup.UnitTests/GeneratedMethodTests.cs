using System.CodeDom.Compiler;
using System.Net;
using System.Reflection;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Controls.StyleSheets;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The methods that Markup's build generates from MarkupSetters.cs, found in the DLL so that a new row or a new MAUI control is tested too
class GeneratedMethodTests : BaseMarkupTestFixture
{
	// The methods that don't have the name of the property they set. A Window has the same properties without "Request"
	static readonly Dictionary<string, string> renamedProperties = new(StringComparer.Ordinal)
	{
		["Height"] = nameof(VisualElement.HeightRequest),
		["Width"] = nameof(VisualElement.WidthRequest),
		["MinHeight"] = nameof(VisualElement.MinimumHeightRequest),
		["MinWidth"] = nameof(VisualElement.MinimumWidthRequest),
		["MaxHeight"] = nameof(VisualElement.MaximumHeightRequest),
		["MaxWidth"] = nameof(VisualElement.MaximumWidthRequest)
	};

	// The axis that a text-alignment method doesn't set is null
	static readonly Dictionary<string, (TextAlignment? Horizontal, TextAlignment? Vertical)> alignments = new(StringComparer.Ordinal)
	{
		["TextStart"] = (TextAlignment.Start, null),
		["TextCenterHorizontal"] = (TextAlignment.Center, null),
		["TextEnd"] = (TextAlignment.End, null),
		["TextJustify"] = (TextAlignment.Justify, null),
		["TextTop"] = (null, TextAlignment.Start),
		["TextCenterVertical"] = (null, TextAlignment.Center),
		["TextBottom"] = (null, TextAlignment.End),
		["TextCenter"] = (TextAlignment.Center, TextAlignment.Center),
		["LeftToRight.TextLeft"] = (TextAlignment.Start, null),
		["LeftToRight.TextRight"] = (TextAlignment.End, null),
		["RightToLeft.TextLeft"] = (TextAlignment.End, null),
		["RightToLeft.TextRight"] = (TextAlignment.Start, null)
	};

	// SelectedItem keeps only a value that is in the list
	static readonly object listedItem = new();

	static readonly string[] alignedControlNames = ["Editor", "Entry", "EntryCell", "Label", "Picker", "SearchBar", "SearchHandler"];

	// MCTM018 makes null an error for these. .NET MAUI's own annotations are sometimes wrong, and Markup's build copies them, so each needs a reason.
	static readonly Dictionary<string, string> settersThatDoNotAllowNull = new(StringComparer.Ordinal)
	{
		["MultiPageExtensions.CurrentPage"] = "CurrentPage is null then, but its tab stays on the screen",
		["ShapeExtensions.StrokeDashArray"] = ".NET MAUI reads the lengths of the dashes from it, and throws for null"
	};

	static IEnumerable<TestCaseData> GeneratedMethods => GetGeneratedMethods().Select(CreateTestCase);

	static IEnumerable<TestCaseData> GeneratedSetters => GetGeneratedSetters().Select(CreateTestCase);

	static IEnumerable<TestCaseData> NullableSetters => GetNullableSetters().Select(CreateTestCase);

	static IEnumerable<TestCaseData> CommandsWithParameter => GetGeneratedSetters().Where(static setter => setter.GetParameters().Length is 3).Select(CreateTestCase);

	static IEnumerable<TestCaseData> PropertySetters => GetGeneratedSetters().Where(static method => !IsAttachedSetter(method)).Select(CreateTestCase);

	static IEnumerable<TestCaseData> AttachedSetters => GetGeneratedSetters().Where(IsAttachedSetter).Select(CreateTestCase);

	static IEnumerable<TestCaseData> TextAlignmentMethods => GetTextAlignmentMethods().Select(CreateTestCase);

	// A test case source that finds nothing passes without running a test. CallShapes_CoverEveryPublicMethod names a method that is new.
	[Test]
	public void GeneratedMethods_AreFound()
	{
		// Act
		var setters = GetGeneratedSetters();
		var textAlignmentMethods = GetTextAlignmentMethods();
		var attachedSetters = setters.Where(IsAttachedSetter);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(setters, Is.Not.Empty);
			Assert.That(textAlignmentMethods, Is.Not.Empty);
			Assert.That(attachedSetters, Is.Not.Empty);
			Assert.That(GetNullableSetters(), Is.Not.Empty);
		}
	}

	[Test]
	public void GeneratedSetters_ThatDoNotAllowNull_HaveAReason()
	{
		// Arrange
		var nullability = new NullabilityInfoContext();

		// Act
		var setters = GetGeneratedSetters()
			.Where(setter => setter.GetParameters().Skip(1).Any(parameter => !parameter.ParameterType.IsValueType && nullability.Create(parameter).WriteState is NullabilityState.NotNull))
			.Select(static setter => $"{setter.DeclaringType?.Name}.{setter.Name}");

		// Assert
		Assert.That(setters, Is.EquivalentTo(settersThatDoNotAllowNull.Keys));
	}

	// A `?` that a .NET MAUI upgrade brings in can be wrong
	[TestCaseSource(nameof(NullableSetters))]
	public void EveryNullableSetter_NullAfterAValue_DoesNotThrow(MethodInfo setter)
	{
		// Arrange
		var element = CreateElement(setter);
		var method = MakeCallableFor(setter, element);
		var values = setter.GetParameters().Skip(1).Select(static parameter => CreateNewValue(parameter.ParameterType, null)).ToArray();
		method.Invoke(null, [element, .. values]);

		// Act & Assert
		Assert.That(() => method.Invoke(null, [element, .. new object?[values.Length]]), Throws.Nothing);
	}

	[Test]
	public void Rows_AreNotInTheAssembly()
	{
		// Act
		var attributes = typeof(VisualElementExtensions).Assembly.GetCustomAttributesData();

		// Assert
		Assert.That(attributes.Where(static attribute => attribute.AttributeType.Name.StartsWith("Markup", StringComparison.Ordinal)), Is.Empty);
	}

	[TestCaseSource(nameof(PropertySetters))]
	public void EveryGeneratedSetter_SetsItsProperty(MethodInfo setter)
	{
		// Arrange
		var element = CreateElement(setter);
		var properties = setter.GetParameters()
			.Skip(1)
			.Select(parameter => element.GetType().GetProperty(GetPropertyName(setter, parameter))!)
			.ToList();
		var values = properties.Select(property => CreateNewValue(property.PropertyType, property.GetValue(element))).ToArray();

		// Act
		MakeCallableFor(setter, element).Invoke(null, [element, .. values]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			for (var i = 0; i < properties.Count; i++)
			{
				Assert.That(properties[i].GetValue(element), Is.EqualTo(values[i]), properties[i].Name);
			}
		}
	}

	// An attached property isn't a property of the element, so its owner's Get method reads it
	[TestCaseSource(nameof(AttachedSetters))]
	public void EveryAttachedSetter_SetsItsAttachedProperty(MethodInfo setter)
	{
		// Arrange
		var element = CreateElement(setter);
		// Not the platform-specific class of the same name
		var owner = typeof(BindableObject).Assembly.GetExportedTypes().Single(type => type.Namespace == typeof(BindableObject).Namespace && $"{type.Name}Extensions" == setter.DeclaringType!.Name);
		var propertyName = setter.Name[owner.Name.Replace("Properties", string.Empty, StringComparison.Ordinal).Length..];
		var getValue = owner.GetMethod($"Get{propertyName}", BindingFlags.Public | BindingFlags.Static);
		Assert.That(getValue, Is.Not.Null, $"{owner.Name} has no Get{propertyName}, so add a test for {setter.Name}");
		var value = CreateNewValue(setter.GetParameters()[1].ParameterType, getValue!.Invoke(null, [element]));

		// Act
		var result = MakeCallableFor(setter, element).Invoke(null, [element, value]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(element));
			Assert.That(getValue.Invoke(null, [element]), Is.EqualTo(value));
		}
	}

	// MarkupSetters.cs skips these
	[TestCase("Parent")]
	[TestCase("Handler")]
	[TestCase("Frame")]
	[TestCase("Visual")]
	[TestCase("IsBusy")]
	[TestCase("ContainerArea")]
	public void SkippedProperty_HasNoMethod(string methodName)
	{
		// Act
		var methods = GetGeneratedMethods().Where(method => method.Name == methodName);

		// Assert
		Assert.That(methods, Is.Empty);
	}

	[Test]
	public void StyleId_IsMatchedByACssIdSelector()
	{
		// Arrange
		var label = new Label().StyleId("title");
		var page = new ContentPage { Content = label };

		// Act
		page.Resources.Add(StyleSheet.FromString("#title { color: red; }"));

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Red));
	}

	[Test]
	public void ResourcesNull_RemovesTheDictionary()
	{
		// Arrange
		var label = new Label().Resources(new ResourceDictionary { { "Key", 1 } });

		// Act
		label.Resources(null);

		// Assert
		Assert.That(label.Resources, Is.Empty);
	}

	[Test]
	public void BindingContextNull_DoesNotInheritFromTheParent()
	{
		// Arrange
		var label = new Label().BindingContext(null);
		var layout = new VerticalStackLayout { label };

		// Act
		layout.BindingContext = new object();

		// Assert
		Assert.That(label.BindingContext, Is.Null);
	}

	[TestCaseSource(nameof(GeneratedMethods))]
	public void EveryGeneratedMethod_ReturnsTheDerivedType(MethodInfo generatedMethod)
	{
		// Arrange
		var element = CreateElement(generatedMethod);
		var method = MakeCallableFor(generatedMethod, element);
		var arguments = generatedMethod.GetParameters().Skip(1).Select(parameter => CreateNewValue(parameter.ParameterType, null));

		// Act
		var result = method.Invoke(null, [element, .. arguments]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(method.ReturnType, Is.EqualTo(element.GetType()));
			Assert.That(result, Is.SameAs(element));
		}
	}

	[TestCaseSource(nameof(TextAlignmentMethods))]
	public void EveryTextAlignmentMethod_SetsItsAlignment(MethodInfo alignmentMethod)
	{
		// Arrange
		var element = CreateElement(alignmentMethod);
		var (horizontal, vertical) = GetAlignment(alignmentMethod);

		// Otherwise the test passes even when the method sets nothing
		var horizontalBefore = horizontal is TextAlignment.Start ? TextAlignment.End : TextAlignment.Start;
		var verticalBefore = vertical is TextAlignment.Start ? TextAlignment.End : TextAlignment.Start;
		SetProperty(element, nameof(ITextAlignment.HorizontalTextAlignment), horizontalBefore);
		SetProperty(element, nameof(ITextAlignment.VerticalTextAlignment), verticalBefore);

		// Act
		alignmentMethod.MakeGenericMethod(element.GetType()).Invoke(null, [element]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((ITextAlignmentElement)element).HorizontalTextAlignment, Is.EqualTo(horizontal ?? horizontalBefore));
			Assert.That(((ITextAlignmentElement)element).VerticalTextAlignment, Is.EqualTo(vertical ?? verticalBefore));
		}
	}

	[TestCaseSource(nameof(TextAlignmentMethods))]
	public void TextAlignment_OnNull_ThrowsArgumentNullException(MethodInfo alignmentMethod)
	{
		// Arrange
		var method = alignmentMethod.MakeGenericMethod(CreateElement(alignmentMethod).GetType());

		// Act & Assert
		Assert.That(() => method.Invoke(null, [null]), Throws.InnerException.TypeOf<ArgumentNullException>());
	}

	[TestCaseSource(nameof(alignedControlNames))]
	public void LeftToRightAndRightToLeft_MapToOppositeEnds(string controlName)
	{
		// Arrange
		var methods = GetTextAlignmentMethods()
			.Where(method => method.DeclaringType!.Name == $"{controlName}TextAlignmentExtensions")
			.ToDictionary(static method => GetAlignmentName(method), StringComparer.Ordinal);

		// Act
		var alignmentsSet = methods.ToDictionary(static pair => pair.Key, static pair =>
		{
			var element = CreateElement(pair.Value);
			pair.Value.MakeGenericMethod(element.GetType()).Invoke(null, [element]);
			return ((ITextAlignmentElement)element).HorizontalTextAlignment;
		}, StringComparer.Ordinal);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(alignmentsSet["LeftToRight.TextLeft"], Is.EqualTo(TextAlignment.Start));
			Assert.That(alignmentsSet["LeftToRight.TextRight"], Is.EqualTo(TextAlignment.End));
			Assert.That(alignmentsSet["RightToLeft.TextLeft"], Is.EqualTo(TextAlignment.End));
			Assert.That(alignmentsSet["RightToLeft.TextRight"], Is.EqualTo(TextAlignment.Start));
		}
	}

	[Test]
	public void EntryCell_TextCenter_StillWorks()
	{
		// Arrange
		// Through reflection, because naming the method warns with an id that only MarkupDiagnosticIds may spell
		var textCenter = GetTextAlignmentMethods().Single(static method => method.DeclaringType!.Name is "EntryCellExtensions" && method.Name is "TextCenter");
		var entryCell = CreateElement(textCenter);

		// Act
		textCenter.MakeGenericMethod(entryCell.GetType()).Invoke(null, [entryCell]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((ITextAlignment)entryCell).HorizontalTextAlignment, Is.EqualTo(TextAlignment.Center));
			Assert.That(((ITextAlignment)entryCell).VerticalTextAlignment, Is.EqualTo(TextAlignment.Center));
		}
	}

	[TestCaseSource(nameof(CommandsWithParameter))]
	public void EveryCommandWithItsParameter_SetsTheParameterFirst(MethodInfo setter)
	{
		// Arrange
		var element = CreateElement(setter);
		var commandName = setter.Name;
		var parameterName = $"{commandName}Parameter";
		var changedProperties = new List<string?>();
		element.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

		// Act
		setter.MakeGenericMethod(element.GetType()).Invoke(null, [element, new Command(() => { }), "parameter"]);

		// Assert
		Assert.That(changedProperties.Where(name => name == commandName || name == parameterName), Is.EqualTo(new[] { parameterName, commandName }));
	}

	static TestCaseData CreateTestCase(MethodInfo method) => new TestCaseData(method).SetArgDisplayNames(
		$"{method.DeclaringType!.Namespace!.Split('.').Last()}.{method.DeclaringType.Name}", method.Name, $"{method.GetParameters().Length - 1}");

	static List<MethodInfo> GetGeneratedSetters() => [.. GetGeneratedMethods().Where(static method => method.GetParameters().Length > 1)];

	static List<MethodInfo> GetNullableSetters()
	{
		var nullability = new NullabilityInfoContext();

		return [.. GetGeneratedSetters().Where(setter => setter.GetParameters().Skip(1).All(parameter => nullability.Create(parameter).WriteState is NullabilityState.Nullable))];
	}

	// Without creating an element: a test case source runs before the dispatcher is set
	static bool IsAttachedSetter(MethodInfo setter)
		=> setter.GetParameters().Length is 2
			&& GetReceiverType(setter).GetProperty(GetPropertyName(setter, setter.GetParameters()[1])) is null;

	// A text-alignment method takes only the control
	static List<MethodInfo> GetTextAlignmentMethods() => [.. GetGeneratedMethods().Where(static method => method.GetParameters().Length is 1)];

	static string GetAlignmentName(MethodInfo method) => method.DeclaringType!.Namespace!.Split('.').Last() is "Markup"
		? method.Name
		: $"{method.DeclaringType.Namespace.Split('.').Last()}.{method.Name}";

	static (TextAlignment? Horizontal, TextAlignment? Vertical) GetAlignment(MethodInfo method) => alignments[GetAlignmentName(method)];

	static void SetProperty(BindableObject element, string propertyName, object value) => element.GetType().GetProperty(propertyName)!.SetValue(element, value);

	static List<MethodInfo> GetGeneratedMethods() =>
	[
		.. typeof(VisualElementExtensions).Assembly.GetExportedTypes()
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static method => method.GetCustomAttribute<GeneratedCodeAttribute>()?.Tool is "CommunityToolkit.Maui.Markup.SourceGenerators"
				&& !method.GetParameters().Any(static parameter => parameter.ParameterType.IsSubclassOf(typeof(Delegate))) // EventMethodTests and TemplateMethodTests cover these
				&& method.GetParameters() is not [_, { Name: "light" }, { Name: "dark" }]) // LightDarkMethodTests covers these
	];

	// The setters of a sealed type aren't generic
	static MethodInfo MakeCallableFor(MethodInfo method, BindableObject element) => method.IsGenericMethodDefinition ? method.MakeGenericMethod(element.GetType()) : method;

	static Type GetReceiverType(MethodInfo method) => method.IsGenericMethodDefinition
		? method.GetGenericArguments().Single().GetGenericParameterConstraints().Single()
		: method.GetParameters()[0].ParameterType;

	// A subclass of the constraint, to show that each method keeps the caller's type
	static BindableObject CreateElement(MethodInfo method)
	{
		var constraint = GetReceiverType(method);

		return constraint.Name switch
		{
			nameof(ItemsView) or nameof(StructuredItemsView) or nameof(SelectableItemsView) or nameof(GroupableItemsView) or nameof(ReorderableItemsView) => new DerivedCollectionView(),
			nameof(CarouselView) => new DerivedCarouselView(),
			nameof(IndicatorView) => new DerivedIndicatorView(),
			nameof(ItemsLayout) or nameof(LinearItemsLayout) => new DerivedLinearItemsLayout(),
			nameof(GridItemsLayout) => new DerivedGridItemsLayout(),
			nameof(Page) => new DerivedPage(),
			nameof(NavigationPage) => new DerivedNavigationPage(),
			"MultiPage`1" or nameof(TabbedPage) => new DerivedTabbedPage(),
			nameof(FlyoutPage) => new DerivedFlyoutPage(),
			nameof(Shell) => new DerivedShell(),
			nameof(BaseShellItem) or nameof(ShellContent) => new DerivedShellContent(),
			nameof(ShellItem) => new DerivedShellItem(),
			nameof(ShellSection) => new DerivedShellSection(),
			nameof(ShellGroupItem) => new DerivedShellGroupItem(),
			nameof(BackButtonBehavior) => new DerivedBackButtonBehavior(),
			nameof(Editor) => new DerivedEditor(),
			nameof(Entry) or nameof(InputView) => new DerivedEntry(),
			"EntryCell" => new DerivedEntryCell(),
			nameof(Picker) => new DerivedPicker(),
			nameof(SearchBar) => new DerivedSearchBar(),
			nameof(DatePicker) => new DerivedDatePicker(),
			nameof(TimePicker) => new DerivedTimePicker(),
			nameof(SearchHandler) => new DerivedSearchHandler(),
			nameof(Layout) or nameof(StackBase) => new DerivedVerticalStackLayout(),
			nameof(StackLayout) => new DerivedStackLayout(),
			nameof(FlexLayout) => new DerivedFlexLayout(),
			nameof(Grid) => new DerivedGrid(),
			nameof(ScrollView) => new DerivedScrollView(),
			nameof(ContentView) or nameof(TemplatedView) => new DerivedContentView(),
			nameof(ContentPage) or nameof(TemplatedPage) => new DerivedContentPage(),
			nameof(Border) => new DerivedBorder(),
			nameof(ContentPresenter) => new DerivedContentPresenter(),
			nameof(WebView) => new DerivedWebView(),
			nameof(UrlWebViewSource) => new DerivedUrlWebViewSource(),
			nameof(HtmlWebViewSource) => new DerivedHtmlWebViewSource(),
			nameof(HybridWebView) => new DerivedHybridWebView(),
			nameof(Application) => new DerivedApplication(),
			nameof(Window) => new DerivedWindow(),
			nameof(TitleBar) => new DerivedTitleBar(),
			nameof(MenuItem) => new DerivedMenuItem(),
			nameof(ToolbarItem) => new DerivedToolbarItem(),
			nameof(MenuBarItem) => new DerivedMenuBarItem(),
			nameof(KeyboardAccelerator) => new DerivedKeyboardAccelerator(),
			nameof(Button) => new DerivedButton(),
			nameof(ImageButton) => new DerivedImageButton(),
			nameof(Span) => new DerivedSpan(),
			nameof(Label) or nameof(BindableObject) or nameof(Element) or nameof(VisualElement) or nameof(View) => new DerivedLabel(),
			nameof(Image) => new DerivedImage(),
			nameof(FontImageSource) => new DerivedFontImageSource(),
			nameof(Switch) => new DerivedSwitch(),
			nameof(CheckBox) => new DerivedCheckBox(),
			nameof(RadioButton) => new DerivedRadioButton(),
			nameof(Slider) => new DerivedSlider(),
			nameof(Stepper) => new DerivedStepper(),
			nameof(ProgressBar) => new DerivedProgressBar(),
			nameof(ActivityIndicator) => new DerivedActivityIndicator(),
			nameof(BoxView) => new DerivedBoxView(),
			nameof(GraphicsView) => new DerivedGraphicsView(),
			nameof(Shape) => new DerivedShape(),
			nameof(Shadow) => new DerivedShadow(),
			nameof(LinearGradientBrush) => new DerivedLinearGradientBrush(),
			nameof(RadialGradientBrush) => new DerivedRadialGradientBrush(),
			nameof(GradientStop) => new DerivedGradientStop(),
			_ when constraint.IsSealed => (BindableObject)Activator.CreateInstance(constraint)!,
			_ => throw new NotSupportedException($"Add a derived {constraint.Name} to CreateElement")
		};
	}

	static string GetPropertyName(MethodInfo setter, ParameterInfo parameter)
	{
		if (setter.GetParameters().Length > 2)
		{
			return parameter.Position is 1 ? setter.Name : $"{setter.Name}Parameter";
		}

		var propertyName = renamedProperties.GetValueOrDefault(setter.Name, setter.Name);

		return setter.DeclaringType == typeof(WindowExtensions) ? propertyName.Replace("Request", "", StringComparison.Ordinal) : propertyName;
	}

	static object CreateNewValue(Type type, object? currentValue) => type switch
	{
		_ when type == typeof(bool) => currentValue is not true,
		_ when type == typeof(double) => 0.25,
		_ when type == typeof(float) => 0.25f,
		_ when type == typeof(int) => 7,
		_ when type == typeof(string) => "text",
		_ when type == typeof(LayoutOptions) => LayoutOptions.Center,
		_ when type == typeof(ResourceDictionary) => new ResourceDictionary(),
		_ when type == typeof(HandlerDisconnectPolicy) => HandlerDisconnectPolicy.Manual,
		_ when type == typeof(DateTime?) => new DateTime(2050, 6, 7),
		_ when type == typeof(TimeSpan?) => new TimeSpan(7, 30, 0),
		_ when type == typeof(System.Collections.IList) => new[] { "text" },
		_ when type == typeof(BindingBase) => Binding.Create(static (string item) => item.Length),
		_ when type.IsEnum => Enum.GetValues(type).Cast<object>().First(value => !value.Equals(currentValue)),
		_ when type == typeof(Thickness) => new Thickness(1, 2, 3, 4),
		_ when type == typeof(Color) => Colors.Red,
		_ when type == typeof(Brush) => new SolidColorBrush(Colors.Red),
		_ when type == typeof(Geometry) => new RectangleGeometry(),
		_ when type == typeof(CornerRadius) => new CornerRadius(1, 2, 3, 4),
		_ when type == typeof(Point) => new Point(0.25, 0.75),
		_ when type == typeof(IShape) => new RoundRectangle(),
		_ when type == typeof(IDrawable) => new EmptyDrawable(),
		_ when type == typeof(Transform) => new RotateTransform(45),
		_ when type == typeof(DoubleCollection) => new DoubleCollection([4, 2]),
		_ when type == typeof(PointCollection) => new PointCollection([new Point(1, 2)]),
		_ when type == typeof(DataTemplate) => new DataTemplate(),
		_ when type == typeof(ControlTemplate) => new ControlTemplate(static () => new Label()),
		_ when type == typeof(IList<object>) => new List<object> { 1 },
		_ when type == typeof(View) || type == typeof(IView) => new Label(),
		_ when type == typeof(Page) => new ContentPage(),
		_ when type == typeof(ITitleBar) => new TitleBar(),
		_ when type == typeof(ImageSource) => ImageSource.FromFile("icon.png"),
		_ when type == typeof(SearchHandler) => new SearchHandler(),
		_ when type == typeof(BackButtonBehavior) => new BackButtonBehavior(),
		// A Shell can't show a tab bar without a page
		_ when type == typeof(ShellItem) => (ShellItem)new ContentPage(),
		_ when type == typeof(ShellSection) => new Tab(),
		_ when type == typeof(ShellContent) => new ShellContent(),
		_ when type == typeof(System.Collections.IEnumerable) => new[] { 1 },
		_ when type == typeof(ICommand) => new Command(() => { }),
		_ when type == typeof(WebViewSource) => new UrlWebViewSource { Url = "https://example.com" },
		_ when type == typeof(CookieContainer) => new CookieContainer(),
		_ when type == typeof(Style) => new Style(typeof(Span)),
		_ when type == typeof(Uri) => new Uri("https://example.com/image.png"),
		_ when type == typeof(TimeSpan) => TimeSpan.FromMinutes(5),
		_ when type == typeof(object) => listedItem,
		_ when type == typeof(Keyboard) => Keyboard.Email,
		_ => throw new NotSupportedException($"No value for {type}")
	};

	sealed class EmptyDrawable : IDrawable
	{
		public void Draw(ICanvas canvas, RectF dirtyRect) { }
	}

	sealed class DerivedBoxView : BoxView;

	sealed class DerivedGraphicsView : GraphicsView;

	sealed class DerivedShape : Shape
	{
		public override PathF GetPath() => new();
	}

	sealed class DerivedShadow : Shadow;

	sealed class DerivedLinearGradientBrush : LinearGradientBrush;

	sealed class DerivedRadialGradientBrush : RadialGradientBrush;

	sealed class DerivedGradientStop : GradientStop;

	sealed class DerivedLabel : Label;

	sealed class DerivedWebView : WebView;

	sealed class DerivedUrlWebViewSource : UrlWebViewSource;

	sealed class DerivedHtmlWebViewSource : HtmlWebViewSource;

	sealed class DerivedHybridWebView : HybridWebView;

	sealed class DerivedSpan : Span;

	sealed class DerivedButton : Button;

	sealed class DerivedImageButton : ImageButton;
	sealed class DerivedPage : Page;

	sealed class DerivedShell : Shell;

	sealed class DerivedShellContent : ShellContent;

	sealed class DerivedShellItem : ShellItem;

	sealed class DerivedShellSection : ShellSection;

	sealed class DerivedShellGroupItem : ShellGroupItem;

	sealed class DerivedBackButtonBehavior : BackButtonBehavior;

	sealed class DerivedNavigationPage : NavigationPage;

	sealed class DerivedTabbedPage : TabbedPage;

	sealed class DerivedFlyoutPage : FlyoutPage;

	sealed class DerivedCollectionView : CollectionView;

	sealed class DerivedCarouselView : CarouselView;

	sealed class DerivedIndicatorView : IndicatorView;

	sealed class DerivedLinearItemsLayout() : LinearItemsLayout(ItemsLayoutOrientation.Vertical);

	sealed class DerivedGridItemsLayout() : GridItemsLayout(ItemsLayoutOrientation.Vertical);

	sealed class DerivedEditor : Editor;

	sealed class DerivedEntry : Entry;

	// Enough items for SelectedIndex to be 7
	sealed class DerivedPicker : Picker
	{
		public DerivedPicker() => ItemsSource = Enumerable.Range(0, 8).Select(static index => index is 7 ? listedItem : new object()).ToList();
	}

	sealed class DerivedDatePicker : DatePicker;

	sealed class DerivedTimePicker : TimePicker;

	sealed class DerivedSearchBar : SearchBar;

	sealed class DerivedSearchHandler : SearchHandler;

	sealed class DerivedVerticalStackLayout : VerticalStackLayout;

	sealed class DerivedStackLayout : StackLayout;

	sealed class DerivedFlexLayout : FlexLayout;

	sealed class DerivedGrid : Grid;

	sealed class DerivedImage : Image;

	sealed class DerivedFontImageSource : FontImageSource;

	sealed class DerivedScrollView : ScrollView;

	sealed class DerivedApplication : Application;

	sealed class DerivedWindow : Window;

	sealed class DerivedTitleBar : TitleBar;

	sealed class DerivedMenuItem : MenuItem;

	sealed class DerivedToolbarItem : ToolbarItem;

	sealed class DerivedMenuBarItem : MenuBarItem;

	sealed class DerivedKeyboardAccelerator : KeyboardAccelerator;

	sealed class DerivedSwitch : Switch;

	sealed class DerivedCheckBox : CheckBox;

	sealed class DerivedRadioButton : RadioButton;

	sealed class DerivedSlider : Slider;

	sealed class DerivedStepper : Stepper;

	sealed class DerivedProgressBar : ProgressBar;

	sealed class DerivedActivityIndicator : ActivityIndicator;

#pragma warning disable CS0618
	sealed class DerivedEntryCell : EntryCell;
#pragma warning restore CS0618
}