using System.Reflection;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.Maui.Controls;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.HiddenPropertyAnalyzer, Microsoft.CodeAnalysis.Testing.EmptyCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class HiddenPropertyAnalyzerTests
{
	const string usings =
		"""
		#nullable enable
		using System;
		using System.CodeDom.Compiler;
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		""";

	// Look-alikes of CommunityToolkit.Maui's Expander and Popup and of Syncfusion's SfAvatarView
	const string controls =
		"""

		public class Expander : ContentView
		{
			public static new readonly BindableProperty ContentProperty = BindableProperty.Create(nameof(Content), typeof(IView), typeof(Expander));
			public new IView? Content { get => (IView?)GetValue(ContentProperty); set => SetValue(ContentProperty, value); }
		}

		public class SettingsExpander : Expander;

		public class Popup : ContentView
		{
			public static new readonly BindableProperty MarginProperty = BindableProperty.Create(nameof(Margin), typeof(Thickness), typeof(Popup), default(Thickness));
			public static new readonly BindableProperty HorizontalOptionsProperty = BindableProperty.Create(nameof(HorizontalOptions), typeof(LayoutOptions), typeof(Popup), default(LayoutOptions));
			public static new readonly BindableProperty VerticalOptionsProperty = BindableProperty.Create(nameof(VerticalOptions), typeof(LayoutOptions), typeof(Popup), default(LayoutOptions));
			public new Thickness Margin { get => (Thickness)GetValue(MarginProperty); set => SetValue(MarginProperty, value); }
			public new LayoutOptions HorizontalOptions { get => (LayoutOptions)GetValue(HorizontalOptionsProperty); set => SetValue(HorizontalOptionsProperty, value); }
			public new LayoutOptions VerticalOptions { get => (LayoutOptions)GetValue(VerticalOptionsProperty); set => SetValue(VerticalOptionsProperty, value); }
			public new Thickness Padding { get => base.Padding; set => base.Padding = value; }
		}

		public class Avatar : ContentView
		{
			public static new readonly BindableProperty WidthRequestProperty = BindableProperty.Create(nameof(WidthRequest), typeof(double), typeof(Avatar), 0.0);
			public static new readonly BindableProperty HeightRequestProperty = BindableProperty.Create(nameof(HeightRequest), typeof(double), typeof(Avatar), 0.0);
			public new double WidthRequest { get => (double)GetValue(WidthRequestProperty); set => SetValue(WidthRequestProperty, value); }
			public new double HeightRequest { get => (double)GetValue(HeightRequestProperty); set => SetValue(HeightRequestProperty, value); }
		}

		public class Heading : Label
		{
			public static new readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(Heading));
			public new Color? TextColor { get => (Color?)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }
		}

		public class ReportPage : ContentPage
		{
			public static new readonly BindableProperty PaddingProperty = BindableProperty.Create(nameof(Padding), typeof(Thickness), typeof(ReportPage), default(Thickness));
			public new Thickness Padding { get => (Thickness)GetValue(PaddingProperty); set => SetValue(PaddingProperty, value); }
		}
		""";

	// Methods that the control-family Proposals add to Markup. Replace each one with Markup's own once it ships.
	// CascadeInputTransparent takes a bool?, so that a ScrollView calls Markup's own.
	const string plannedMethods =
		"""

		namespace CommunityToolkit.Maui.Markup
		{
			static class PlannedExtensions
			{
				[GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
				public static TLayout CascadeInputTransparent<TLayout>(this TLayout layout, bool? value) where TLayout : Microsoft.Maui.Controls.Compatibility.Layout { layout.CascadeInputTransparent = value is true; return layout; }

				[GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
				public static TLayout IsClippedToBounds<TLayout>(this TLayout layout, bool value) where TLayout : Microsoft.Maui.Controls.Compatibility.Layout { layout.IsClippedToBounds = value; return layout; }

				[GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
				public static TLayout Padding<TLayout>(this TLayout layout, int value) where TLayout : Microsoft.Maui.Controls.Compatibility.Layout { layout.Padding = value; return layout; }

				[GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
				public static TElement Handler<TElement>(this TElement element, IElementHandler? handler) where TElement : Element { element.Handler = handler; return element; }

				[GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
				public static TStateTriggerBase IsActive<TStateTriggerBase>(this TStateTriggerBase trigger, bool value) where TStateTriggerBase : StateTriggerBase => trigger;
			}
		}
		""";

	// Look-alikes of labels that declare their own font properties, such as HorusStudio's MaterialLabel
	const string fontLabels =
		"""
		class IconLabel : Label { public static new readonly BindableProperty FontFamilyProperty = BindableProperty.Create(nameof(FontFamily), typeof(string), typeof(IconLabel)); public new string? FontFamily { get => (string?)GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); } }
		class BoldLabel : Label { public static new readonly BindableProperty FontAttributesProperty = BindableProperty.Create(nameof(FontAttributes), typeof(FontAttributes), typeof(BoldLabel), FontAttributes.None); public new FontAttributes FontAttributes { get => (FontAttributes)GetValue(FontAttributesProperty); set => SetValue(FontAttributesProperty, value); } }
		class ScaledLabel : Label { public static new readonly BindableProperty FontSizeProperty = BindableProperty.Create(nameof(FontSize), typeof(double), typeof(ScaledLabel), 0.0); public new double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); } }
		""";

	// Look-alikes of Syncfusion's ButtonBase, SfChip, SfButton and ToggleButton
	const string buttons =
		"""

		public class ButtonBase : ContentView, ITextStyle
		{
			public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(ButtonBase), 0.0);
			public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(ButtonBase));
			public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
			public Color TextColor { get => (Color)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }
			public string Title { get; set; } = "";
			public Microsoft.Maui.Font Font => default;
			public double CharacterSpacing => 0;
		}

		public class SfChip : ButtonBase;

		public class SfButton : ButtonBase
		{
			public static new readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(SfButton), 0.0);
			public static new readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(SfButton));
			public new double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
			public new Color TextColor { get => (Color)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }
			public new string Title { get; set; } = "";
		}

		public class ToggleButton : ButtonBase
		{
			public static new readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(ToggleButton), 0.0);
			public new double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
		}
		""";

	[TestCase("object Create() => new Expander().{|#0:Content|}(new Label());", "Markup's Content() sets 'ContentView.Content', not 'Expander.Content'. Use .Set(Expander.ContentProperty, value).")]
	[TestCase("object Create() => new SettingsExpander().{|#0:Content|}(new Label());", "Markup's Content() sets 'ContentView.Content', not 'Expander.Content'. Use .Set(Expander.ContentProperty, value).")]
	[TestCase("object Create() => new Popup().{|#0:Margin|}(5);", "Markup's Margin() sets 'View.Margin', not 'Popup.Margin'. Use .Set(Popup.MarginProperty, value).")]
	[TestCase("object Create() => new Popup().{|#0:HorizontalOptions|}(LayoutOptions.Center);", "Markup's HorizontalOptions() sets 'View.HorizontalOptions', not 'Popup.HorizontalOptions'. Use .Set(Popup.HorizontalOptionsProperty, value).")]
	[TestCase("object Create() => new Popup().{|#0:Bottom|}();", "Markup's Bottom() sets 'View.VerticalOptions', not 'Popup.VerticalOptions'. Use .Set(Popup.VerticalOptionsProperty, value).")]
	[TestCase("object Create() => new Avatar().{|#0:Height|}(40);", "Markup's Height() sets 'VisualElement.HeightRequest', not 'Avatar.HeightRequest'. Use .Set(Avatar.HeightRequestProperty, value).")]
	[TestCase("object Create() => new Heading().{|#0:TextColor|}(Colors.Red);", "Markup's TextColor() sets 'Label.TextColor', not 'Heading.TextColor'. Use .Set(Heading.TextColorProperty, value).")]
	[TestCase("object Create() => new Heading().{|#0:TextColor|}(light: Colors.Black, dark: Colors.White);", "Markup's TextColor() sets 'Label.TextColor', not 'Heading.TextColor'. Use .AppThemeBinding(Heading.TextColorProperty, light, dark).")]
	[TestCase("object Create() => new Heading().{|#0:TextColor|}(Colors.Black, null);", "Markup's TextColor() sets 'Label.TextColor', not 'Heading.TextColor'. Use .AppThemeBinding(Heading.TextColorProperty, light, dark).")]
	[TestCase("object Create() => new Heading().{|#0:Text|}(\"Hi\", Colors.Red);", "Markup's Text() sets 'Label.TextColor', not 'Heading.TextColor'. Use .Set(Heading.TextColorProperty, value).")]
	[TestCase("object Create() => new ReportPage().{|#0:Padding|}(5);", "Markup's Padding() sets 'Page.Padding', not 'ReportPage.Padding'. Use .Set(ReportPage.PaddingProperty, value).")]
	[TestCase("object Create() => CommunityToolkit.Maui.Markup.ViewExtensions.{|#0:Margin|}(new Popup(), 5);", "Markup's Margin() sets 'View.Margin', not 'Popup.Margin'. Use .Set(Popup.MarginProperty, value).")]
	[TestCase("object? Create(Popup? popup) => popup?.{|#0:Margin|}(5);", "Markup's Margin() sets 'View.Margin', not 'Popup.Margin'. Use .Set(Popup.MarginProperty, value).")]
	[TestCase("T Create<T>(T popup) where T : Popup => popup.{|#0:Margin|}(5);", "Markup's Margin() sets 'View.Margin', not 'Popup.Margin'. Use .Set(Popup.MarginProperty, value).")]
	[TestCase("T Create<T, TPopup>(T popup) where T : TPopup where TPopup : Popup => popup.{|#0:Margin|}(5);", "Markup's Margin() sets 'View.Margin', not 'Popup.Margin'. Use .Set(Popup.MarginProperty, value).")]
	[TestCase("class Pager : ScrollView { public new View? Content { get; set; } } object Create() => new Pager().{|#0:Content|}(new Label());", "Markup's Content() sets 'ScrollView.Content', not 'Pager.Content'. Set the property directly.")]
	[TestCase("class Sheet : Popup { static new readonly BindableProperty MarginProperty = null!; new Thickness Margin { get; set; } } object Create() => new Sheet().{|#0:Margin|}(5);", "Markup's Margin() sets 'View.Margin', not 'Popup.Margin'. Use .Set(Popup.MarginProperty, value).")]
	[TestCase("class TitledPage : ContentPage { public static new readonly BindableProperty TitleProperty = null!; public new string Title { get; set; } = \"\"; } object Create() => new TitledPage().{|#0:Title|}(\"Home\");", "Markup's Title() sets 'Page.Title', not 'TitledPage.Title'. Use .Set(TitledPage.TitleProperty, value).")]
	public async Task Call_ControlHidesTheProperty_ReportsWarning(string member, string message)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"class Views {{ {member} }}"), Diagnostic().WithLocation(0).WithMessage(message));
	}

	// An app's own search handler, shell and tab
	[TestCase("class NewsSearch : SearchHandler { public static new readonly BindableProperty QueryProperty = BindableProperty.Create(nameof(Query), typeof(string), typeof(NewsSearch)); public new string Query { get => (string)GetValue(QueryProperty); set => SetValue(QueryProperty, value); } } object Create() => new NewsSearch().Placeholder(\"Search\").{|#0:Query|}(\"a\");", "Markup's Query() sets 'SearchHandler.Query', not 'NewsSearch.Query'. Use .Set(NewsSearch.QueryProperty, value).")]
	[TestCase("class AppShell : Shell { public static new readonly BindableProperty FlyoutHeaderProperty = BindableProperty.Create(nameof(FlyoutHeader), typeof(object), typeof(AppShell)); public new object FlyoutHeader { get => GetValue(FlyoutHeaderProperty); set => SetValue(FlyoutHeaderProperty, value); } } object Create() => new AppShell().FlyoutWidth(200).{|#0:FlyoutHeader|}(\"App\");", "Markup's FlyoutHeader() sets 'Shell.FlyoutHeader', not 'AppShell.FlyoutHeader'. Use .Set(AppShell.FlyoutHeaderProperty, value).")]
	[TestCase("class AccountTab : Tab { public new string Route { get; set; } = \"\"; } object Create() => new AccountTab().Title(\"Account\").{|#0:Route|}(\"account\");", "Markup's Route() sets 'BaseShellItem.Route', not 'AccountTab.Route'. Set the property directly.")]
	public async Task Call_AppsPartOfShellHidesTheProperty_ReportsWarning(string member, string message)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"class Views {{ {member} }}"), Diagnostic().WithLocation(0).WithMessage(message));
	}

	[TestCase("class NewsSearch : SearchHandler; object Create() => new NewsSearch().Placeholder(\"Search\").Query(\"a\").BackgroundColor(Colors.Red).OnQueryChanged(query => { });")]
	[TestCase("class AppShell : Shell { public string Tag { get; set; } = \"\"; } object Create() => new AppShell().Items(new Tab().Route(\"a\")).BackgroundColor(Colors.Red).FlyoutBehavior(FlyoutBehavior.Disabled).FlyoutBackgroundColor(Colors.Red).ShellTitleColor(Colors.Red);")]
	public async Task Call_AppsPartOfShellHidesNothing_ReportsNothing(string member)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"class Views {{ {member} }}"));
	}

	[TestCase("new Avatar().{|#0:Size|}(40)", "Size", "VisualElement", "WidthRequest", "HeightRequest", "Avatar")]
	[TestCase("new Avatar().{|#0:Size|}(40, 20)", "Size", "VisualElement", "WidthRequest", "HeightRequest", "Avatar")]
	[TestCase("new Popup().{|#0:Center|}()", "Center", "View", "HorizontalOptions", "VerticalOptions", "Popup")]
	public async Task Call_ControlHidesBothProperties_ReportsEach(string call, string method, string baseType, string first, string second, string control)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(
			CreateSource($"class Views {{ object Create() => {call}; }}"),
			Diagnostic().WithLocation(0).WithMessage($"Markup's {method}() sets '{baseType}.{first}', not '{control}.{first}'. Use .Set({control}.{first}Property, value)."),
			Diagnostic().WithLocation(0).WithMessage($"Markup's {method}() sets '{baseType}.{second}', not '{control}.{second}'. Use .Set({control}.{second}Property, value)."));
	}

	[TestCase("object Create() => new ContentView().Padding(1).CascadeInputTransparent(true).IsClippedToBounds(true).Handler(null);")]
	[TestCase("object Create() => new ScrollView().Padding(1).CascadeInputTransparent(true).Handler(null);")]
	[TestCase("object Create() => new ContentPresenter().Padding(1).CascadeInputTransparent(true).Handler(null);")]
	[TestCase("object Create() => new StateTrigger().IsActive(true);")]
	[TestCase("object Create() => new DataTemplate().Set(Label.TextProperty, \"a\").Bind(Label.TextColorProperty, new Binding(\"Color\"));")]
	[TestCase("class CardList : ScrollView; object Create() => new CardList().Padding(1).CascadeInputTransparent(true);")]
	public async Task Call_MauiHidesItsOwnProperty_ReportsNothing(string member)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"class Views {{ {member} }}"));
	}

	// Why the analyzer skips MAUI's own controls
	[Test]
	public void MauiFields_ThatHideAnotherField_HoldTheSameBindableProperty()
	{
		// Act
		var hidingFields = typeof(BindableObject).Assembly.GetExportedTypes()
			.Where(static type => type.IsSubclassOf(typeof(BindableObject)) && !type.ContainsGenericParameters)
			.SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			// Shell.BackgroundColorProperty is an attached property, and Shell doesn't hide BackgroundColor
			.Where(static field => field.DeclaringType!.GetProperty(field.Name[..^"Property".Length], BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is not null)
			.Select(static field => (Field: field, HiddenField: field.DeclaringType!.BaseType!.GetField(field.Name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)))
			.Where(static pair => pair.HiddenField is not null)
			.ToList();

		// Assert
		Assert.That(hidingFields, Is.Not.Empty);
		Assert.That(hidingFields.Where(static pair => !ReferenceEquals(pair.Field.GetValue(null), pair.HiddenField!.GetValue(null))).Select(static pair => $"{pair.Field.DeclaringType}.{pair.Field.Name}"), Is.Empty);
	}

	[TestCase("object Create() => new Popup().Padding(5);", TestName = "{m}(HidingPropertyUsesTheBaseBindableProperty)")]
	[TestCase("object Create(ContentView view) => view.Content(new Label());", TestName = "{m}(ReceiverTypedAsTheBase)")]
	[TestCase("object Create() => ((View)new Popup()).Margin(5);", TestName = "{m}(ReceiverCastToTheBase)")]
	[TestCase("T Create<T>(T view) where T : View => view.Margin(5);", TestName = "{m}(TypeParameterOfTheBase)")]
	[TestCase("object Create() => new Popup().Set(Popup.MarginProperty, new Thickness(5));", TestName = "{m}(Set)")]
	[TestCase("object Create() => new Heading().Text(\"Hi\").FontSize(12).Bold().TextCenter().Margin(1);", TestName = "{m}(PropertiesThatTheControlDoesNotHide)")]
	[TestCase("class Page<T> : ContentPage where T : class { public new T BindingContext => (T)base.BindingContext; } object Create() => new Page<string>().BindingContext(\"a\");", TestName = "{m}(TypedBindingContext)")]
	[TestCase("class Locked : ContentView { public static new readonly BindableProperty MarginProperty = null!; public new Thickness Margin { get; } } object Create() => new Locked().Margin(5);", TestName = "{m}(HidingPropertyWithoutSetter)")]
	[TestCase("class Locked : ContentView { public static new readonly BindableProperty MarginProperty = null!; public new Thickness Margin { get; private set; } } object Create() => new Locked().Margin(5);", TestName = "{m}(HidingPropertyWithPrivateSetter)")]
	[TestCase("class Caption : Label { public static new readonly BindableProperty TextProperty = null!; public new string Text { get; set; } = \"\"; } object Create() => new Caption().Bind(\"Name\");", TestName = "{m}(Bind)")]
	[TestCase("class Tile : ContentView { protected new Thickness Margin { get; set; } } object Create() => new Tile().Margin(5);", TestName = "{m}(HidingPropertyThatIsNotPublic)")]
	[TestCase("class Seat : ContentView { public int Row { get; set; } public double Size { get; set; } } object Create() => new Seat().Row(1).Size(5);", TestName = "{m}(OwnPropertyThatHidesNothing)")]
	public async Task Call_SetsTheRightProperty_ReportsNothing(string member)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"class Views {{ {member} }}"));
	}

	// The benchmarks run these two
	[TestCase("Label")]
	[TestCase("CardTitle")]
	public async Task Call_HundredCallsOnOneControl_ReportsNothing(string control)
	{
		// Arrange
		var calls = string.Concat(Enumerable.Repeat(".Text(\"Hi\").Height(40).Margin(5).Center()", 25));

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"class CardTitle : Label; class Views {{ object Create() => new {control}(){calls}; }}"));
	}

	[TestCase("", TestName = "{m}(HandWritten)")]
	[TestCase("[GeneratedCode(\"AnotherGenerator\", \"1.0.0.0\")] ", TestName = "{m}(FromAnotherGenerator)")]
	public async Task Call_AppsOwnMethod_ReportsNothing(string attribute)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"static class AppExtensions {{ {attribute}public static T Margin<T>(this T view, string size) where T : View => view; }} class Views {{ object Create() => new Popup().Margin(\"wide\"); }}"));
	}

	[TestCase("public static new readonly BindableProperty MarginProperty", "Use .Set(Tile.MarginProperty, value)")]
	[TestCase("internal static new readonly BindableProperty MarginProperty", "Use .Set(Tile.MarginProperty, value)")]
	[TestCase("static new readonly BindableProperty MarginProperty", "Set the property directly")]
	public async Task Call_BindablePropertyFieldAccess_DecidesTheAdvice(string field, string advice)
	{
		// Arrange
		var tile = $"class Tile : ContentView {{ {field} = BindableProperty.Create(nameof(Margin), typeof(Thickness), typeof(Tile), default(Thickness)); public new Thickness Margin {{ get => (Thickness)GetValue(MarginProperty); set => SetValue(MarginProperty, value); }} }}";

		// Act & Assert
		await VerifyAnalyzerAsync(
			CreateSource($"{tile} class Views {{ object Create() => new Tile().{{|#0:Margin|}}(5); }}"),
			Diagnostic().WithLocation(0).WithMessage($"Markup's Margin() sets 'View.Margin', not 'Tile.Margin'. {advice}."));
	}

	[Test]
	public async Task Call_ControlHasTheNameOfItsBase_ReportsFullNames()
	{
		// Arrange
		const string label = "namespace Demo { public class Label : Microsoft.Maui.Controls.Label { public static new readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(Label)); public new Color? TextColor { get => (Color?)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); } } }";

		// Act & Assert
		await VerifyAnalyzerAsync(
			CreateSource($"{label} class Views {{ object Create() => new Demo.Label().{{|#0:TextColor|}}(Colors.Red); }}"),
			Diagnostic().WithLocation(0).WithMessage("Markup's TextColor() sets 'Microsoft.Maui.Controls.Label.TextColor', not 'Demo.Label.TextColor'. Use .Set(Demo.Label.TextColorProperty, value)."));
	}

	[TestCase("new IconLabel().Font(size: 12)")]
	[TestCase("new IconLabel().Font(bold: true)")]
	[TestCase("new ScaledLabel().Font(family: \"Icons\")")]
	[TestCase("new BoldLabel().Font(size: 12)")]
	public async Task Call_FontLeavesOutTheHiddenProperty_ReportsNothing(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource($"{fontLabels} class Views {{ object Create() => {call}; }}"));
	}

	[TestCase("new IconLabel().{|#0:Font|}(family: \"Icons\")", "FontFamily", "IconLabel")]
	[TestCase("new ScaledLabel().{|#0:Font|}(size: 12)", "FontSize", "ScaledLabel")]
	[TestCase("new BoldLabel().{|#0:Font|}(bold: true)", "FontAttributes", "BoldLabel")]
	[TestCase("new BoldLabel().{|#0:Font|}(italic: true)", "FontAttributes", "BoldLabel")]
	public async Task Call_FontSetsTheHiddenProperty_ReportsWarning(string call, string property, string control)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(
			CreateSource($"{fontLabels} class Views {{ object Create() => {call}; }}"),
			Diagnostic().WithLocation(0).WithMessage($"Markup's Font() sets 'Label.{property}', not '{control}.{property}'. Use .Set({control}.{property}Property, value)."));
	}

	[TestCase("[assembly: GenerateMarkupExtensions(typeof(SfButton))]\n")]
	[TestCase("[assembly: GenerateMarkupExtensions(typeof(SfChip))]\n[assembly: GenerateMarkupExtensions(typeof(SfButton))]\n")]
	public async Task GeneratedMethod_ControlIsOptedIn_ReportsNothing(string attributes)
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + attributes + "class Views { object Create() => new SfButton().CornerRadius(8).TextColor(Colors.Red).TextColor(light: Colors.Black, dark: Colors.White).Title(\"a\"); }" + buttons,
			typeof(GenerateMarkupExtensionsGenerator));
	}

	[Test]
	public async Task GeneratedMethod_OnlySiblingIsOptedIn_ReportsWarning()
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + "[assembly: GenerateMarkupExtensions(typeof(SfChip))]\nclass Views { object Create() => new SfButton().{|#0:CornerRadius|}(8).{|#1:Title|}(\"a\").{|#2:TextColor|}(Colors.Red).{|#3:TextColor|}(light: Colors.Black, dark: Colors.White); object Chip() => new SfChip().CornerRadius(8).Title(\"a\").TextColor(Colors.Red); }" + buttons,
			typeof(GenerateMarkupExtensionsGenerator),
			Diagnostic().WithLocation(0).WithMessage("Markup's CornerRadius() sets 'ButtonBase.CornerRadius', not 'SfButton.CornerRadius'. Use .Set(SfButton.CornerRadiusProperty, value)."),
			Diagnostic().WithLocation(1).WithMessage("Markup's Title() sets 'ButtonBase.Title', not 'SfButton.Title'. Set the property directly."),
			Diagnostic().WithLocation(2).WithMessage("Markup's TextColor() sets 'ButtonBase.TextColor', not 'SfButton.TextColor'. Use .Set(SfButton.TextColorProperty, value)."),
			Diagnostic().WithLocation(3).WithMessage("Markup's TextColor() sets 'ButtonBase.TextColor', not 'SfButton.TextColor'. Use .AppThemeBinding(SfButton.TextColorProperty, light, dark)."));
	}

	[Test]
	public async Task GeneratedMethod_ChecksForAnotherControl_ReportsWarning()
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + "[assembly: GenerateMarkupExtensions(typeof(SfButton))]\nclass Views { object Create() => new ToggleButton().{|#0:CornerRadius|}(8); }" + buttons,
			typeof(GenerateMarkupExtensionsGenerator),
			Diagnostic().WithLocation(0).WithMessage("Markup's CornerRadius() sets 'ButtonBase.CornerRadius', not 'ToggleButton.CornerRadius'. Use .Set(ToggleButton.CornerRadiusProperty, value)."));
	}

	[Test]
	public async Task GeneratedMethod_GenericBaseIsOptedIn_ReportsOnlyTheControlThatHidesTheProperty()
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + "[assembly: GenerateMarkupExtensions(typeof(PickerBase<string>))]\nclass Views { object Create() => new PickerBase<string>().Title(\"a\"); object Named() => new NamePicker().{|#0:Title|}(\"a\"); }\npublic class PickerBase<T> : ContentView { public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(PickerBase<T>)); public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); } }\npublic class NamePicker : PickerBase<string> { public static new readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(NamePicker)); public new string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); } }",
			typeof(GenerateMarkupExtensionsGenerator),
			Diagnostic().WithLocation(0).WithMessage("Markup's Title() sets 'PickerBase<T>.Title', not 'NamePicker.Title'. Use .Set(NamePicker.TitleProperty, value)."));
	}

	// CS1955 shows that the generator emits no HeightRequest() method, and Depth() that it ran
	[Test]
	public async Task GeneratedMethod_ControlHidesAMauiProperty_IsNotEmittedAndMarkupsMethodReportsWarning()
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + "[assembly: GenerateMarkupExtensions(typeof(Tile))]\nclass Views { object Create() => new Tile().Depth(1).{|#0:Height|}(40); object Own() => new Tile().{|CS1955:HeightRequest|}(40d); }\npublic class Tile : ContentView { public static new readonly BindableProperty HeightRequestProperty = BindableProperty.Create(nameof(HeightRequest), typeof(double), typeof(Tile), 0.0); public new double HeightRequest { get => (double)GetValue(HeightRequestProperty); set => SetValue(HeightRequestProperty, value); } public int Depth { get; set; } }",
			typeof(GenerateMarkupExtensionsGenerator),
			Diagnostic().WithLocation(0).WithMessage("Markup's Height() sets 'VisualElement.HeightRequest', not 'Tile.HeightRequest'. Use .Set(Tile.HeightRequestProperty, value)."));
	}

	[Test]
	public async Task GeneratedMethod_NamedFont_ReportsWarning()
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + "[assembly: GenerateMarkupExtensions(typeof(Chart))]\nclass Views { object Create() => new BigChart().{|#0:Font|}(default); }\npublic class Chart : ContentView { public Microsoft.Maui.Font Font { get; set; } }\npublic class BigChart : Chart { public new Microsoft.Maui.Font Font { get; set; } }",
			typeof(GenerateMarkupExtensionsGenerator),
			Diagnostic().WithLocation(0).WithMessage("Markup's Font() sets 'Chart.Font', not 'BigChart.Font'. Set the property directly."));
	}

	[Test]
	public async Task GeneratedMethod_ControlOverridesTheProperty_ReportsNothing()
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + "[assembly: GenerateMarkupExtensions(typeof(Card))]\nclass Views { object Create() => new BigCard().Heading(\"a\"); }\npublic class Card : ContentView { public virtual string Heading { get; set; } = \"\"; }\npublic class BigCard : Card { public override string Heading { get; set; } = \"\"; }",
			typeof(GenerateMarkupExtensionsGenerator));
	}

	[Test]
	public async Task InterfaceMethod_NothingIsOptedIn_ReportsNothing()
	{
		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(
			usings + "class Views { object Create() => new SfButton().TextColor(Colors.Red); }" + buttons,
			typeof(GenerateMarkupExtensionsGenerator));
	}

	[Test]
	public void SupportedDiagnostics_HiddenProperty_IsAWarningThatIsOnByDefault()
	{
		// Act
		var diagnostics = new HiddenPropertyAnalyzer().SupportedDiagnostics;

		// Assert
		Assert.That(diagnostics, Has.Length.EqualTo(1));
		Assert.Multiple(() =>
		{
			Assert.That(diagnostics[0].Id, Is.EqualTo("MCTM003"));
			Assert.That(diagnostics[0].DefaultSeverity, Is.EqualTo(DiagnosticSeverity.Warning));
			Assert.That(diagnostics[0].Category, Is.EqualTo("Usage"));
			Assert.That(diagnostics[0].IsEnabledByDefault, Is.True);
			// The warning has to show up in the editor while the developer types, not only at the end of a build
			Assert.That(diagnostics[0].CustomTags, Does.Not.Contain(WellKnownDiagnosticTags.CompilationEnd));
		});
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Call_InCultureWithDotlessI_KeepsTheLettersOfTheNames(string cultureName)
	{
		// Arrange
		using var culture = new CultureScope(cultureName);

		// Act & Assert
		await VerifyAnalyzerAsync(
			CreateSource("class IconTile : ContentView { public static new readonly BindableProperty IsVisibleProperty = BindableProperty.Create(nameof(IsVisible), typeof(bool), typeof(IconTile), true); public new bool IsVisible { get => (bool)GetValue(IsVisibleProperty); set => SetValue(IsVisibleProperty, value); } } class Views { object Create() => new IconTile().{|#0:IsVisible|}(true); }"),
			Diagnostic().WithLocation(0).WithMessage("Markup's IsVisible() sets 'VisualElement.IsVisible', not 'IconTile.IsVisible'. Use .Set(IconTile.IsVisibleProperty, value)."));
		Assert.That(new HiddenPropertyAnalyzer().SupportedDiagnostics[0].HelpLinkUri, Is.EqualTo("https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm003"));
	}

	static string CreateSource(string code) => usings + code + controls + plannedMethods;

	sealed class CultureScope : IDisposable
	{
		readonly System.Globalization.CultureInfo originalCulture = System.Globalization.CultureInfo.CurrentCulture;
		readonly System.Globalization.CultureInfo originalUICulture = System.Globalization.CultureInfo.CurrentUICulture;

		public CultureScope(string cultureName) => System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = new(cultureName);

		public void Dispose() => (System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture) = (originalCulture, originalUICulture);
	}
}