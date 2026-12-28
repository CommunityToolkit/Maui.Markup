using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.StaticResourceTypeSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class StaticResourceTypeAnalyzerTests
{
	const string brush = """<SolidColorBrush x:Key="Primary" Color="Red" />""";
	const string brushApp = """class App : Application { public App() => Resources.Add("Primary", new SolidColorBrush(Colors.Red)); }""";

	const string textColor = """label.StaticResource(Label.TextColorProperty, {|#0:"Primary"|});""";

	static DiagnosticResult BrushAsTextColor { get; } = CreateExpectedIgnoredDiagnostic(0, "Primary", "SolidColorBrush", "Color", "TextColor");

	[TestCase("""label.StaticResource(Label.TextColorProperty, {|#0:"Primary"|});""")]
	[TestCase("""label?.StaticResource(Label.TextColorProperty, {|#0:"Primary"|});""")]
	[TestCase("""CommunityToolkit.Maui.Markup.BindableObjectExtensions.StaticResource(label, Label.TextColorProperty, {|#0:"Primary"|});""")]
	[TestCase("""label.StaticResource(key: {|#0:"Primary"|}, property: Label.TextColorProperty);""")]
	[TestCase("""new Style<Label>(Label.TextProperty, "a").StaticResource(Label.TextColorProperty, {|#0:"Primary"|});""")]
	public async Task StaticResource_PropertyCannotTakeTheResource_ReportsItInCSharpAndXaml(string call)
	{
		// Act & Assert
		await VerifyAsync(CreateSource(call, brushApp), [], BrushAsTextColor);
		await VerifyAsync(CreateSource(call), [CreateDictionary(brush)], BrushAsTextColor);
	}

	[TestCase("""label.TextColor(StaticResource<Color>({|#0:"Primary"|}));""")]
	[TestCase("""label.TextColor(MarkupValues.StaticResource<Color>({|#0:"Primary"|}));""")]
	[TestCase("""var color = CommunityToolkit.Maui.Markup.MarkupValues.StaticResource<Color>(key: {|#0:"Primary"|});""")]
	public async Task StaticResourceOfT_ResourceIsAnotherType_ReportsItInCSharpAndXaml(string call)
	{
		// Act & Assert
		await VerifyAsync(CreateSource(call, brushApp), [], CreateExpectedThrowsDiagnostic(0, "Primary", "SolidColorBrush", "Color"));
		await VerifyAsync(CreateSource(call), [CreateDictionary(brush)], CreateExpectedThrowsDiagnostic(0, "Primary", "SolidColorBrush", "Color"));
	}

	[TestCase("""class App : Application { public App() => Resources.Add("Primary", new SolidColorBrush(Colors.Red)); }""")]
	[TestCase("""class App : Application { public App() => Resources?.Add("Primary", new SolidColorBrush(Colors.Red)); }""")]
	[TestCase("""class App : Application { public App() => Resources.Add(value: new SolidColorBrush(Colors.Red), key: "Primary"); }""")]
	[TestCase("""class App : Application { public App() => Resources["Primary"] = new SolidColorBrush(Colors.Red); }""")]
	[TestCase("""class App : Application { public App() => Resources = new ResourceDictionary { ["Primary"] = new SolidColorBrush(Colors.Red) }; }""")]
	[TestCase("""class App : Application { public App() => Resources = new ResourceDictionary { { "Primary", new SolidColorBrush(Colors.Red) } }; }""")]
	[TestCase("""class App : Application { public App() { var colors = new ResourceDictionary(); colors.Add("Primary", new SolidColorBrush(Colors.Red)); Resources.MergedDictionaries.Add(colors); } }""")]
	[TestCase("""class App : Application { } class Colours : ResourceDictionary { public Colours() => Add("Primary", new SolidColorBrush(Colors.Red)); }""")]
	[TestCase("""class App : Application { } class Colours : ResourceDictionary { public Colours() => this.Add("Primary", new SolidColorBrush(Colors.Red)); }""")]
	[TestCase("""class App : Application { } class Colours : ResourceDictionary { public Colours() => this["Primary"] = new SolidColorBrush(Colors.Red); }""")]
	public async Task StaticResource_EachFormOfDefinitionInCSharp_ReportsIt(string members)
	{
		// Act & Assert
		await VerifyAsync(CreateSource(textColor, members), [], BrushAsTextColor);
	}

	[TestCase("\"Primary\"", "\"Primary\"", "Primary")]
	[TestCase("Keys.Primary", "Keys.Primary", "Primary")]
	[TestCase("nameof(Keys.Primary)", "\"Primary\"", "Primary")]
	[TestCase("\"Primary\"", "nameof(Keys.Primary)", "Primary")]
	[TestCase("$\"{Keys.Primary}Brush\"", "\"PrimaryBrush\"", "PrimaryBrush")]
	[TestCase("\"PrimaryBrush\"", "Keys.Primary + \"Brush\"", "PrimaryBrush")]
	[TestCase("(Keys.Primary)", "\"Primary\"", "Primary")]
	[TestCase("(string)\"Primary\"", "\"Primary\"", "Primary")]
	[TestCase("true ? Keys.Primary : \"Other\"", "\"Primary\"", "Primary")]
	[TestCase("Keys.Primary!", "\"Primary\"", "Primary")]
	public async Task StaticResource_ConstantKey_ReportsIt(string definedKey, string usedKey, string key)
	{
		// Arrange
		var members = $$"""
			static class Keys { public const string Primary = "Primary"; }
			class App : Application { public App() => Resources.Add({{definedKey}}, new SolidColorBrush(Colors.Red)); }
			""";

		// Act & Assert
		await VerifyAsync(CreateSource($$"""label.StaticResource(Label.TextColorProperty, {|#0:{{usedKey}}|});""", members), [], CreateExpectedIgnoredDiagnostic(0, key, "SolidColorBrush", "Color", "TextColor"));
	}

	[TestCase("Application")]
	public async Task StaticResource_ResourceInTheResourcesOfAXamlRoot_ReportsIt(string root)
	{
		// Act & Assert
		await VerifyAsync(CreateSource(textColor), [CreateRoot(root, brush)], BrushAsTextColor);
	}

	[TestCase("""<SolidColorBrush x:Key="Primary" Color="Red" />""")]
	[TestCase("""<x:String x:Key="Primary">1</x:String>""", "string", "double", "FontSize")]
	[TestCase("""<x:Double x:Key="Primary">1</x:Double>""", "double", "Color", "TextColor")]
	[TestCase("""<x:Int32 x:Key="Primary">1</x:Int32>""", "int", "Color", "TextColor")]
	[TestCase("""<x:Boolean x:Key="Primary">true</x:Boolean>""", "bool", "Color", "TextColor")]
	[TestCase("""<Color x:Key="Primary">Red</Color>""", "Color", "double", "FontSize")]
	[TestCase("""<Thickness x:Key="Primary">1</Thickness>""", "Thickness", "Color", "TextColor")]
	[TestCase("""<Style x:Key="Primary" TargetType="Label" />""", "Style", "Color", "TextColor")]
	[TestCase("""<DataTemplate x:Key="Primary"><Label /></DataTemplate>""", "DataTemplate", "Color", "TextColor")]
	[TestCase("""<LinearGradientBrush x:Key="Primary" />""", "LinearGradientBrush", "Color", "TextColor")]
	[TestCase("""<RoundRectangle x:Key="Primary" />""", "RoundRectangle", "Color", "TextColor")]
	[TestCase("""<OnPlatform x:Key="Primary" x:TypeArguments="x:Double" />""", "OnPlatform<double>", "Color", "TextColor")]
	[TestCase("""<OnIdiom x:Key="Primary" x:TypeArguments="Thickness" />""", "OnIdiom<Thickness>", "Color", "TextColor")]
	[TestCase("""<x:Double x:Key="{}Primary">1</x:Double>""", "double", "Color", "TextColor")]
	public async Task StaticResource_TypeOfAXamlElement_ReportsIt(string resource, string resourceType = "SolidColorBrush", string propertyType = "Color", string property = "TextColor")
	{
		// Arrange
		var call = $$"""label.StaticResource(Label.{{property}}Property, {|#0:"Primary"|});""";

		// Act & Assert
		await VerifyAsync(CreateSource(call), [CreateDictionary(resource)], CreateExpectedIgnoredDiagnostic(0, "Primary", resourceType, propertyType, property));
	}

	[Test]
	public async Task StaticResource_XamlFileWithoutXmlnsDeclarations_ReportsIt()
	{
		// Arrange
		const string xaml = """
			<ResourceDictionary>
				<SolidColorBrush x:Key="Primary" Color="Red" />
			</ResourceDictionary>
			""";
		var source = CreateSource(textColor).Replace("class Views", GlobalXmlnsAttributes + "\nclass Views", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAsync(source, [xaml], BrushAsTextColor);
	}

	[TestCase("""xmlns:local="clr-namespace:App1" """, "local:Accent")]
	[TestCase("""xmlns:local="clr-namespace:App1;assembly=TestProject" """, "local:Accent")]
	[TestCase("""xmlns:local="using:App1" """, "local:Accent")]
	[TestCase("""xmlns:local="http://app1/controls" """, "local:Accent")]
	[TestCase("", "app:Accent")]
	public async Task StaticResource_XamlElementOfAnAppType_ReportsIt(string xmlns, string element)
	{
		// Arrange
		var source = CreateSource(textColor, "class App : Application { } namespace App1 { public class Accent { } }")
			.Replace("class Views", """
				[assembly: Microsoft.Maui.Controls.XmlnsDefinition("http://app1/controls", "App1")]
				[assembly: Microsoft.Maui.Controls.XmlnsPrefix("http://app1/controls", "app")]
				class Views
				""", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAsync(source, [CreateDictionary($"""<{element} x:Key="Primary" />""", xmlns)], CreateExpectedIgnoredDiagnostic(0, "Primary", "Accent", "Color", "TextColor"));
	}

	[Test]
	public async Task StaticResource_XamlElementOfAMarkupType_ReportsIt()
	{
		// Arrange
		const string xmlns = """xmlns:markup="clr-namespace:CommunityToolkit.Maui.Markup;assembly=CommunityToolkit.Maui.Markup" """;

		// Act & Assert
		await VerifyAsync(CreateSource(textColor), [CreateDictionary("""<markup:GridRowsColumns x:Key="Primary" />""", xmlns)], CreateExpectedIgnoredDiagnostic(0, "Primary", "GridRowsColumns", "Color", "TextColor"));
	}

	[TestCase("""Resources.Add("Primary", new OnPlatform<double>())""", "OnPlatform<double>")]
	[TestCase("""Resources.Add("Primary", new OnIdiom<Thickness>())""", "OnIdiom<Thickness>")]
	[TestCase("""Resources.Add("Primary", new Style<Label>())""", "Style<Label>")]
	[TestCase("""Resources.Add("Primary", (double?)1)""", "double")]
	public async Task StaticResource_GenericValueInCSharp_ReportsIt(string definition, string resourceType)
	{
		// Arrange
		var members = $$"""class App : Application { public App() => {{definition}}; }""";

		// Act & Assert
		await VerifyAsync(CreateSource(textColor, members), [], CreateExpectedIgnoredDiagnostic(0, "Primary", resourceType, "Color", "TextColor"));
	}

	[TestCase("label", "Grid.RowProperty", "int", "Row")]
	[TestCase("label", "Card.AccentProperty", "Color", "Accent")]
	[TestCase("new Card()", "Card.ElevationProperty", "double", "Elevation")]
	[TestCase("new Card()", "Card.ShadeProperty", "Color", "Shade")]
	public async Task StaticResource_AttachedOrAppProperty_ReportsIt(string receiver, string property, string propertyType, string name)
	{
		// Arrange
		const string members = """
			class App : Application { public App() => Resources.Add("Primary", new SolidColorBrush(Colors.Red)); }

			class Card : ContentView
			{
				public static readonly BindableProperty ElevationProperty = BindableProperty.Create(nameof(Elevation), typeof(double), typeof(Card));
				public static readonly BindableProperty ShadeProperty = BindableProperty.Create(nameof(Shade), typeof(Color), typeof(Card));
				public static readonly BindableProperty AccentProperty = BindableProperty.CreateAttached("Accent", typeof(Color), typeof(Card), null);

				public double Elevation { get => (double)GetValue(ElevationProperty); set => SetValue(ElevationProperty, value); }
				public Color Shade { get => (Color)GetValue(ShadeProperty); set => SetValue(ShadeProperty, value); }

				public static Color GetAccent(BindableObject view) => (Color)view.GetValue(AccentProperty);
			}
			""";
		var call = $$"""{{receiver}}.StaticResource({{property}}, {|#0:"Primary"|});""";

		// Act & Assert
		await VerifyAsync(CreateSource(call, members), [], CreateExpectedIgnoredDiagnostic(0, "Primary", "SolidColorBrush", propertyType, name));
	}

	// An element's resources are read only through that element, so the call can get another resource
	[TestCase("""class App : Application { } class Page1 : ContentPage { public Page1() => Resources = new() { { "Primary", new SolidColorBrush(Colors.Red) } }; }""")]
	[TestCase("""class App : Application { } class Page1 : ContentPage { void Add() { var page = new ContentPage { Resources = { ["Primary"] = new SolidColorBrush(Colors.Red) } }; } }""")]
	[TestCase("""class App : Application { } class Card : ContentView { public Card() => Resources["Primary"] = new SolidColorBrush(Colors.Red); }""")]
	public async Task StaticResource_OnlyElementsDefineTheKeyInCSharp_ReportsNothing(string members)
	{
		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary"); label.TextColor(StaticResource<Color>("Primary"));""", members), []);
	}

	[TestCase("""Resources.Add("Primary", brush)""")]
	[TestCase("""this.Resources["Primary"] = brush""")]
	[TestCase("""page.Resources.Add("Primary", brush)""")]
	[TestCase("""page.Resources["Primary"] = brush""")]
	[TestCase("""page?.Resources.Add("Primary", brush)""")]
	[TestCase("""page.Resources?.Add("Primary", brush)""")]
	[TestCase("""page?.Resources?.Add("Primary", brush)""")]
	[TestCase("""(page.Resources!).Add("Primary", brush)""")]
	[TestCase("""Resources?.Add("Primary", brush)""")]
	[TestCase("""page.Resources = new ResourceDictionary { { "Primary", brush } }""")]
	[TestCase("""page.Resources = new() { ["Primary"] = brush }""")]
	[TestCase("""_ = new Grid { Resources = new ResourceDictionary { { "Primary", brush } } }""")]
	[TestCase("""_ = new Grid { Resources = { { "Primary", brush } } }""")]
	[TestCase("""_ = new Grid { Resources = { ["Primary"] = brush } }""")]
	[TestCase("""page.Resources(new ResourceDictionary { { "Primary", brush } })""")]
	[TestCase("""page.Resources(new() { ["Primary"] = brush })""")]
	[TestCase("""VisualElementExtensions.Resources(page, new ResourceDictionary { { "Primary", brush } })""")]
	public async Task StaticResource_WrittenToAnElementsResources_ReportsNothing(string write)
	{
		// Arrange
		// Writes through `page` are in a class that isn't an element, to show that only the target of the write counts
		var isInAPage = !write.Contains("page", StringComparison.Ordinal);
		var members = $$"""
			class App : Application { }
			{{(isInAPage ? "class Page1 : ContentPage" : "static class Theme")}}
			{
				{{(isInAPage ? "void" : "static void")}} Apply(ContentPage page, SolidColorBrush brush) => {{write}};
			}
			""";

		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");""", members), []);
	}

	[TestCase("var resourceDictionary = __root.Resources;")]
	[TestCase("var resourceDictionary = new ResourceDictionary(); __root.Resources = resourceDictionary;")]
	public async Task StaticResource_CodeThatMauiGeneratesForAPagesXaml_ReportsNothing(string dictionary)
	{
		// Arrange
		var test = new CSharpCodeFixVerifier<StaticResourceTypeAnalyzer, StaticResourceTypeCodeFixProvider>.Test
		{
			TestCode = CreateSource("""_ = StaticResource<double>("Body");""")
		};

		test.TestState.Sources.Add(("Page1.xaml.xsg.cs", $$"""
			using Microsoft.Maui.Controls;

			partial class Page1 : ContentPage
			{
				void InitializeComponent()
				{
					var __root = this;
					{{dictionary}}
					var int0 = 16;
					resourceDictionary["Body"] = int0;
				}
			}
			"""));
		AddXamlFiles(test.TestState, [CreateRoot("ContentPage", """<x:Int32 x:Key="Body">16</x:Int32>""")]);

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("""Application.Current!.Resources.Add("Primary", brush)""")]
	[TestCase("""Application.Current!.Resources["Primary"] = brush""")]
	[TestCase("""Application.Current?.Resources.Add("Primary", brush)""")]
	[TestCase("""Application.Current!.Resources = new ResourceDictionary { { "Primary", brush } }""")]
	[TestCase("""Application.Current!.Resources = new() { ["Primary"] = brush }""")]
	[TestCase("""_ = new Application { Resources = { { "Primary", brush } } }""")]
	[TestCase("""field.Add("Primary", brush)""")]
	[TestCase("""field["Primary"] = brush""")]
	[TestCase("""{ var theme = new ResourceDictionary { { "Primary", brush } }; Application.Current!.Resources.MergedDictionaries.Add(theme); }""")]
	[TestCase("""{ ResourceDictionary theme = new() { ["Primary"] = brush }; Application.Current!.Resources.MergedDictionaries.Add(theme); }""")]
	[TestCase("""Create().Add("Primary", brush)""")]
	[TestCase("""Application.Current!.Resources.MergedDictionaries.Add(new ResourceDictionary { { "Primary", brush } })""")]
	public async Task StaticResource_WrittenFromAPageToAnotherDictionary_ReportsIt(string write)
	{
		// Arrange
		var body = write.StartsWith("{", StringComparison.Ordinal) ? write : $"{{ {write}; }}";
		var members = $$"""
			class App : Application { }
			class Page1 : ContentPage
			{
				readonly ResourceDictionary field = new();
				static ResourceDictionary Create() => new();
				void Apply(SolidColorBrush brush) {{body}}
			}
			""";

		// Act & Assert
		await VerifyAsync(CreateSource(textColor, members), [], BrushAsTextColor);
	}

	[TestCase("ContentPage")]
	[TestCase("ContentView")]
	[TestCase("NoSuchPage")]
	public async Task StaticResource_OnlyAXamlElementOrUnknownRootDefinesTheKey_ReportsNothing(string root)
	{
		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary"); label.TextColor(StaticResource<Color>("Primary"));"""), [CreateRoot(root, brush)]);
	}

	[Test]
	public async Task StaticResource_ElementAndAppWideDefinitionsCannotBeUsed_ReportsIt()
	{
		// Act & Assert
		await VerifyAsync(CreateSource(textColor, brushApp), [CreateRoot("ContentPage", brush)], BrushAsTextColor);
	}

	[TestCase("""new Grid().Resources(new ResourceDictionary { { "Primary", new SolidColorBrush(Colors.Red) } })""", false)]
	[TestCase("""new Grid().Resources(new ResourceDictionary { { "Primary", Colors.Red } })""", true)]
	public async Task StaticResource_AppWideAndResourcesMethodDefinitions_ReportsItWhenNeitherCanBeUsed(string write, bool isElementDefinitionUsable)
	{
		// Arrange
		var members = $$"""
			{{brushApp}}
			static class Theme
			{
				static void Apply() => {{write}};
			}
			""";

		// Act & Assert
		await VerifyAsync(CreateSource(textColor, members), [], isElementDefinitionUsable ? [] : [BrushAsTextColor]);
	}

	[TestCase("""label.Style(StaticResource<Style>("Headline"));""")]
	[TestCase("""label.StaticResource(VisualElement.StyleProperty, "Headline");""")]
	[TestCase("""label.FontSize(StaticResource<double>("Gap")).StaticResource(Label.FontSizeProperty, "Gap");""")]
	[TestCase("""label.FontSize(StaticResource<double>("Idiom")).StaticResource(Label.FontSizeProperty, "Idiom");""")]
	public async Task StaticResource_ClassDerivedFromAWrappingType_ReportsNothing(string call)
	{
		// Arrange
		const string members = """
			class App : Application { public App() { Resources.Add("Headline", new HeadlineStyle()); Resources.Add("Gap", new Gap()); Resources.Add("Idiom", new IdiomGap()); } }
			class HeadlineStyle : LabelStyle;
			class LabelStyle : Style<Label>;
			class Gap : OnPlatform<double>;
			class IdiomGap : OnIdiom<double>;
			""";

		// Act & Assert
		await VerifyAsync(CreateSource(call, members), []);
	}

	[TestCase("""var color = StaticResource<Color>("Primary");""")]
	[TestCase("""label.FontSize(StaticResource<double>("Gap"));""")]
	[TestCase("""var color = StaticResource<Color>("Edge");""")]
	public async Task StaticResource_DictionaryWithItsOwnAddOrIndexer_ReportsNothing(string call)
	{
		// Arrange
		const string members = """
			class App : Application
			{
				public App()
				{
					var theme = new Theme { { "Primary", "#512BD4" }, { "Gap", 8 } };
					theme["Edge"] = "#000000";
					Resources = theme;
				}
			}
			class Theme : ResourceDictionary
			{
				public new string this[string key] { set => base[key] = Color.FromArgb(value); }
				public void Add(string key, string hex) => base.Add(key, Color.FromArgb(hex));
				public void Add(string key, int size) => base.Add(key, (double)size);
			}
			""";

		// Act & Assert
		await VerifyAsync(CreateSource(call, members), []);
	}

	[TestCase("""new DatePicker().StaticResource(DatePicker.DateProperty, "FirstDay");""")]
	[TestCase("""new DatePicker().StaticResource(DatePicker.MinimumDateProperty, "FirstDay");""")]
	[TestCase("""new TimePicker().StaticResource(TimePicker.TimeProperty, "Opens");""")]
	public async Task StaticResource_DateOnlyOrTimeOnlyForADateOrTimeProperty_ReportsNothing(string call)
	{
		// Arrange
		const string members = """class App : Application { public App() { Resources.Add("FirstDay", new DateOnly(2026, 1, 1)); Resources.Add("Opens", new TimeOnly(9, 0)); } }""";

		// Act & Assert
		await VerifyAsync(CreateSource(call, members), []);
	}

	[Test]
	public async Task StaticResource_TextForATimeProperty_ReportsIt()
	{
		// Arrange
		const string members = """class App : Application { public App() => Resources.Add("Opens", "09:00"); }""";

		// Act & Assert
		await VerifyAsync(CreateSource("""new TimePicker().StaticResource(TimePicker.TimeProperty, {|#0:"Opens"|});""", members), [], CreateExpectedIgnoredDiagnostic(0, "Opens", "string", "TimeSpan?", "Time"));
	}

	[Test]
	public async Task StaticResource_AttachedPropertyNamedLikeAnInheritedOne_ReadsTheAttachedType()
	{
		// Arrange
		const string members = """
			class App : Application { public App() => Resources.Add("Depth", 0.5); }
			class Card : ContentView
			{
				public static readonly BindableProperty ShadowProperty = BindableProperty.CreateAttached("Shadow", typeof(double), typeof(Card), 0d);
				public static double GetShadow(BindableObject view) => (double)view.GetValue(ShadowProperty);
			}
			""";

		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Card.ShadowProperty, "Depth");""", members), []);
	}

	[Test]
	public async Task StaticResource_SeveralDefinitionsThatCannotBeUsed_NamesTheTypeInCSharp()
	{
		// Arrange
		const string members = """class App : Application { public App() => Resources.Add("Primary", 1); }""";

		// Act & Assert
		await VerifyAsync(CreateSource(textColor, members), [CreateDictionary(brush)], CreateExpectedIgnoredDiagnostic(0, "Primary", "int", "Color", "TextColor"));
	}

	[TestCase("""Resources.Add("Primary", Colors.Red)""")]
	[TestCase("""Resources.Add("Primary", new OnPlatform<Color>())""")]
	[TestCase("""Resources.Add("Primary", (object)1)""")]
	[TestCase("""Resources.Add("Primary", null!)""")]
	[TestCase("""Resources.Add("Primary", default!)""")]
	[TestCase("""Resources.Add("Primary", Create<Color>())""")]
	[TestCase("""Resources.Add("Primary", new Binding("Color"))""")]
	[TestCase("""Resources.Add("Primary", "Red")""")]
	[TestCase("""Resources.Add("Primary", new Unknown())""")]
	[TestCase("""Resources.Add("Other", 1)""")]
	[TestCase("""Resources.Add(GetKey(), 1)""")]
	[TestCase("""new Dictionary<string, object>().Add("Primary", 1)""")]
	[TestCase("""new Dictionary<string, object> { { "Primary", 1 } }.ToString()""")]
	[TestCase("""new Dictionary<string, object>()["Primary"] = 1""")]
	public async Task StaticResource_DefinitionThatCanBeUsedOrIsNotKnown_ReportsNothing(string definition)
	{
		// Arrange
		var members = $$"""
			class App : Application
			{
				public App() => {{definition}};
				static string GetKey() => "Primary";
				static object Create<T>() where T : new() => new T();
			}
			class Unknown { public static implicit operator Color(Unknown value) => Colors.Red; }
			""";

		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");""", members), []);
	}

	[TestCase("""label.StaticResource(Label.FontSizeProperty, "Int");""")]
	[TestCase("""label.StaticResource(Label.TextProperty, "Int");""")]
	[TestCase("""label.StaticResource(Label.MarginProperty, "Int");""")]
	[TestCase("""label.StaticResource(Label.BindingContextProperty, "Int");""")]
	[TestCase("""box.StaticResource(BoxView.BackgroundProperty, "Color");""")]
	[TestCase("""label.StaticResource(Label.TextColorProperty, "Text");""")]
	[TestCase("""label.FontSize(StaticResource<double>("Double"));""")]
	[TestCase("""var value = StaticResource<object>("Int");""")]
	[TestCase("""var value = StaticResource<double?>("Double");""")]
	[TestCase("""var value = StaticResource<View>("Label");""")]
	[TestCase("""var value = StaticResource<Label>("Base");""")]
	[TestCase("""var value = StaticResource<SolidColorBrush>("Brush");""")]
	[TestCase("""var value = StaticResource<Thickness>("Platform");""")]
	[TestCase("""var value = StaticResource<Style>("Style");""")]
	[TestCase("""label.DynamicResource(Label.TextColorProperty, "Int");""")]
	[TestCase("""var property = Label.TextColorProperty; label.StaticResource(property, "Int");""")]
	[TestCase("""var key = "Int"; label.StaticResource(Label.TextColorProperty, key);""")]
	public async Task StaticResource_UsableResourceOrCallThatIsNotChecked_ReportsNothing(string call)
	{
		// Arrange
		const string members = """
			class App : Application
			{
				public App()
				{
					Resources.Add("Int", 1);
					Resources.Add("Double", 1d);
					Resources.Add("Color", Colors.Red);
					Resources.Add("Text", "1");
					Resources.Add("Label", new Label());
					Resources.Add("Base", GetView());
					Resources.Add("Brush", GetBrush());
					Resources.Add("Platform", new OnPlatform<Thickness>());
					Resources.Add("Style", new Style<Label>());
				}

				static View GetView() => new Label();
				static Brush GetBrush() => new SolidColorBrush();
			}
			""";

		// Act & Assert
		await VerifyAsync(CreateSource(call, members), []);
	}

	[Test]
	public async Task StaticResource_OneDefinitionCanBeUsed_ReportsNothing()
	{
		// Arrange
		const string members = """class App : Application { public App() => Resources.Add("Primary", Colors.Red); }""";

		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");""", members), [CreateDictionary(brush)]);
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");"""), [CreateDictionary(brush), CreateDictionary("""<Color x:Key="Primary">Red</Color>""")]);
	}

	[TestCase("""<x:Double x:Key="Primary" x:FactoryMethod="Parse"><x:Arguments><x:String>1</x:String></x:Arguments></x:Double>""")]
	[TestCase("""<StaticResource x:Key="Primary" ResourceKey="Other" />""")]
	[TestCase("""<x:Static x:Key="Primary" Member="Colors.Red" />""")]
	[TestCase("""<NoSuchType x:Key="Primary" />""")]
	[TestCase("""<local:Accent x:Key="Primary" xmlns:local="clr-namespace:NoSuchNamespace" />""")]
	[TestCase("""<OnPlatform x:Key="Primary" x:TypeArguments="local:Accent" />""")]
	[TestCase("""<OnPlatform x:Key="Primary" x:TypeArguments="x:Double," />""")]
	public async Task StaticResource_XamlElementWhoseTypeIsNotKnown_ReportsNothing(string resource)
	{
		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");"""), [CreateDictionary(resource)]);
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");"""), [CreateDictionary(brush), CreateDictionary(resource)]);
	}

	[TestCase("""<ResourceDictionary><SolidColorBrush x:Key="Primary" />""")]
	[TestCase("""<!DOCTYPE ResourceDictionary [<!ENTITY a "b">]><ResourceDictionary />""")]
	[TestCase("""
		<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
			<SolidColorBrush x:Key="Primary" Color="Red" />
		</ResourceDictionary>
		""")]
	public async Task StaticResource_XamlThatDoesNotDefineAMauiResource_ReportsNothing(string xaml)
	{
		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");"""), [xaml]);
	}

	[Test]
	public async Task StaticResource_BrokenXamlFileBesideAGoodOne_ReportsFromTheGoodOne()
	{
		// Act & Assert
		await VerifyAsync(CreateSource(textColor), [CreateDictionary(brush), "<ResourceDictionary>"], BrushAsTextColor);
	}

	[TestCase("")]
	[TestCase("class App { }")]
	public async Task StaticResource_ProjectWithoutAnApplication_ReportsNothing(string members)
	{
		// Act & Assert
		await VerifyAsync(CreateSource("""label.StaticResource(Label.TextColorProperty, "Primary");""", members), [CreateDictionary(brush)]);
	}

	[Test]
	public async Task StaticResource_ApplicationNestedInANamespaceAndDerivedFromABaseApp_ReportsIt()
	{
		// Arrange
		const string members = "namespace App1 { class BaseApp : Application { } class Shell1 { class App : BaseApp { } } }";

		// Act & Assert
		await VerifyAsync(CreateSource(textColor, members), [CreateDictionary(brush)], BrushAsTextColor);
	}

	[TestCase("TITLE", "Title", "tr-TR")]
	[TestCase("title", "TITLE", "tr-TR")]
	[TestCase("TITLE", "Title", "az-Latn-AZ")]
	[TestCase("title", "TITLE", "az-Latn-AZ")]
	public async Task StaticResource_TurkishCultureAndKeysThatDifferInCase_KeepsThemApart(string usedKey, string otherKey, string culture)
	{
		// Arrange
		using var _ = new TypedBindingContextTypeCultureTests.CultureScope(culture);
		var members = $$"""class App : Application { public App() { Resources.Add("{{usedKey}}", 1); Resources.Add("{{otherKey}}", Colors.Red); } }""";
		var call = $$"""label.StaticResource(Label.TextColorProperty, {|#0:"{{usedKey}}"|});""";

		// Act & Assert
		await VerifyAsync(CreateSource(call, members), [], CreateExpectedIgnoredDiagnostic(0, usedKey, "int", "Color", "TextColor"));
	}

	[TestCase("mscorlib")]
	[TestCase("netstandard")]
	public async Task StaticResource_XamlValueFromTheSystemNamespace_ReportsIt(string assembly)
	{
		// Arrange
		var dictionary = CreateDictionary("""<sys:Int32 x:Key="Columns">2</sys:Int32>""", $"""xmlns:sys="clr-namespace:System;assembly={assembly}" """);

		// Act & Assert
		await VerifyAsync(CreateSource("""_ = StaticResource<double>({|#0:"Columns"|});"""), [dictionary], CreateExpectedThrowsDiagnostic(0, "Columns", "int", "double"));
	}

	[Test]
	public async Task StaticResource_PropertyTypeWithItsOwnTypeConverter_ReportsNothing()
	{
		// Arrange
		const string members = """
			class App : Application { public App() => Resources.Add("Stars", 5); }

			[System.ComponentModel.TypeConverter(typeof(RatingConverter))]
			class Rating { }

			class RatingConverter : System.ComponentModel.TypeConverter { }

			class Card : ContentView
			{
				public static readonly BindableProperty RatingProperty = BindableProperty.Create(nameof(Rating), typeof(Rating), typeof(Card));

				public Rating? Rating => (Rating?)GetValue(RatingProperty);
			}
			""";

		// Act & Assert
		await VerifyAsync(CreateSource("""new Card().StaticResource(Card.RatingProperty, "Stars");""", members), []);
	}

	// The benchmarks run this one
	[Test]
	public async Task StaticResource_FiveHundredCallsAmongManyResources_ReportsNothing()
	{
		// Arrange
		var keys = Enumerable.Range(0, 500).Select(static number => FormattableString.Invariant($"Color{number}")).ToList();
		var calls = string.Join(Environment.NewLine, keys.Select(static key => $"""label.StaticResource(Label.TextColorProperty, "{key}");"""));
		var additions = string.Join(Environment.NewLine, keys.Take(100).Select(static key => $"""Resources.Add("{key}", Colors.Red);"""));
		var dictionaries = keys.Skip(100).Chunk(50).Select(static chunk => CreateDictionary(string.Join(Environment.NewLine, chunk.Select(static key => $"""<Color x:Key="{key}">Red</Color>""")))).ToList();
		var appMembers = $$"""class App : Application { public App() { {{additions}} } }""";

		// Act & Assert
		await VerifyAsync(CreateSource(calls, appMembers), dictionaries);
	}
}
