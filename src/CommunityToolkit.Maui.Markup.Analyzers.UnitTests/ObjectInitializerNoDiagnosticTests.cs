using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ObjectInitializerVerifier;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class ObjectInitializerNoDiagnosticTests
{
	[Test]
	public async Task Analyze_LastMemberStaysOrNoMethodMoves_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new ColumnDefinition { Width = 50 };
				object B() => new Label { Text = "a", Visual = VisualMarker.Default };
				object C() => new FlexLayout { BackgroundColor = Colors.Red, Position = FlexPosition.Absolute, Opacity = 0.5 };
				object F() => new Span { Parent = new Label(), FontSize = 12, FontAttributes = FontAttributes.Bold };
				object G() => new FlexLayout { Position = FlexPosition.Absolute, Opacity = 0.5 };
				object H(View[] views) => new Card { Elevation = 1, Padding = 10, Behaviors = { new Digits() } };
				class Digits : Behavior<Border>;
				class Card : Border { public double Elevation { get; set; } }
				object D() => new Label { };
				object E() => new Grid { Children = { } };
				object I() => new RadioButton { Visual = VisualMarker.Default, Content = "Cat", Value = 1 };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_ScaleSetsOtherProperties_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new Label { Scale = 0.5 };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	// Markup's methods for EntryCell are obsolete, so the fix would add warning MCTM103.
	[Test]
	public async Task Analyze_MarkupMethodIsObsolete_ReportsNothing()
	{
		// Arrange
		const string code = """
			#pragma warning disable CS0618
			class V
			{
				object A() => new EntryCell { HorizontalTextAlignment = TextAlignment.Center };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_MethodReturnsBaseType_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new TabbedPage { Padding = 10 };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_PropertyHasNoMethod_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new ToolbarItem { IsDestructive = true };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_Statements_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V : ContentPage
			{
				public V()
				{
					Content = new Label();
					Title = "a";
					var layout = new Grid();
					layout.Children.Add(new Label());
					layout.Add(new Label(), 0, 1);
					Grid.SetRow(layout, 1);
					Loaded += (_, _) => { Title = "b"; layout.Padding = 4; };
				}
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_AppExtensionMethodHasSameName_ReportsNothing()
	{
		// Arrange
		const string code = """
			static class Own { public static Label Text(this Label label, string text) => label; }
			class V { object A() => new Label { Text = "a" }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	// Markup's methods of these names set attached properties, not the control's own
	[Test]
	public async Task Analyze_PropertyNamedLikeAnAttachedPropertyMethod_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Gadget : GraphicsView
			{
				public string ToolTipText { get; set; } = "";
				public HandlerDisconnectPolicy HandlerDisconnectPolicy { get; set; }
			}
			class V { object A() => new Gadget { ToolTipText = "tip", HandlerDisconnectPolicy = HandlerDisconnectPolicy.Manual }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	// Markup's Bold() for a Span returns Span, so the subclass would be lost.
	[Test]
	public async Task Analyze_MethodReturnsBaseTypeOfSpanSubclass_ReportsNothing()
	{
		// Arrange
		const string code = """
			class HyperlinkSpan : Span;
			class V { HyperlinkSpan A() => new HyperlinkSpan { FontSize = 12 }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_PropertyHiddenWithNew_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Fancy : Label { public new string Text { get; set; } = ""; }
			class V { object A() => new Fancy { Text = "a" }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_ContentHiddenWithNew_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Expander : ContentView { public new View? Content { get; set; } }
			class V { object A() => new Expander { Content = new Label() }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_MethodTakesNoNullAndValueMayBeNull_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A(string? heading) => new Card { Heading = heading };
				object B() => new Card { Heading = null };
				object C() => new Card { Heading = default };
			}
			class Card : ContentView { public string? Heading { get; set; } }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Heading<TCard>(this TCard card, string heading) where TCard : Card { card.Heading = heading; return card; }
				}
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_ValueFitsTwoOverloads_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new Grid { SafeAreaEdges = new(SafeAreaRegions.All) };
				object B() => new Label { Style = null };
				object C() => new Grid { SafeAreaEdges = default };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	// The fix would write a call that MCTM018 reports
	[TestCase("new TabbedPage { ItemTemplate = null }")]
	[TestCase("new TabbedPage { ItemTemplate = null! }")]
	[TestCase("new TabbedPage { ItemTemplate = default }")]
	[TestCase("new TabbedPage { ItemTemplate = (flag ? template : null)! }")]
	[TestCase("new FlyoutPage { Flyout = null! }")]
	[TestCase("new TabbedPage { Children = { null! } }")]
	[TestCase("new TabbedPage { Children = { flag ? new ContentPage() : null! } }")]
	[TestCase("new Label { FormattedText = new() { Spans = { null! } } }")]
	public async Task Analyze_NullThatTheMethodDoesNotAllow_ReportsNothing(string creation)
	{
		// Arrange
		var code = $"class V {{ object A(bool flag, DataTemplate template) => {creation}; }}";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code, static source => source.Replace("#nullable enable", "#nullable disable", StringComparison.Ordinal));
	}

	[Test]
	public async Task Analyze_StyleOfBaseType_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Fancy : Label;
			class V { object A(Style<Label> style) => new Fancy { Style = style }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_ExistingObjectOrListWithSetter_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new Label { Shadow = { Radius = 5 } };
				object B() => new FormGrid { ColumnDefinitions = { new ColumnDefinition() } };
				object C(View v) => new Grid { { v, 1, 2 } };
				object D(View[] views) => new Grid { views };
			}
			class FormGrid : Grid;
			static class Extensions { public static void Add(this Grid grid, View[] views) { } }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_LaterChildReadsWhatParentSetsOnEarlierOne_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				Label field = new();
				object A() => new Grid { Children = { new Label().Assign(out Label first), new Label().IsEnabled(first.IsEnabled) } };
				object B() => new Grid { Children = { new Label().Assign(out field), new Label { Text = field.BindingContext.ToString(), Visual = VisualMarker.Default } } };
				object C() => new Grid { Children = { new Label().Assign(out Label first), new Button().Invoke(b => b.IsVisible = first.IsEnabled) } };
				object D() => new Grid { Children = { new Label().Assign(out Label? first), new Label { Visual = VisualMarker.Default, Text = first?.BindingContext?.ToString() } } };
				object E(Label first) => new Grid { Children = { first, new Button().Invoke(b => { b.IsVisible = first.InputTransparent; }) } };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_DirectiveBetweenMembers_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new Label
				{
					Text = "a",
			#if WINDOWS
					Margin = 3,
			#endif
					FontSize = 4
				};
				object B() => new Label
				{
			#pragma warning disable CS0618
					Text = "a"
			#pragma warning restore CS0618
				};
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_TypeParameterDynamicOrAppControlWithoutMethods_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Card : ContentView { public Action? Tapped { get; set; } public string? Heading { get; set; } }
			class V
			{
				object A<T>() where T : Label, new() => new T { Text = "a" };
				object C(dynamic d) => new Label { Text = d };
				object D() => new Card { Tapped = () => { } };
				object E() => new Card { Heading = "a" };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_AppControlImplementsTextInterface_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Own : View, IText
			{
				public string Text { get; set; } = "";
				public Color TextColor { get; set; } = Colors.Red;
				public Microsoft.Maui.Font Font => default;
				public double CharacterSpacing => 0;
			}
			class V { object A() => new Own { Text = "a" }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_DirectiveInCallAfterInitializer_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new Label
				{
					Text = "a"
				}
			#if WINDOWS
				.Width(40)
			#else
				.Width(60)
			#endif
				.Row(1);

				object B() => new Label { Text = "a" }.Invoke(label =>
				{
			#if WINDOWS
					label.Margin = 3;
			#endif
				});
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_FileHasNoMarkupUsing_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V { object A() => new Label { Text = "a" }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code, static source => source.Replace("using CommunityToolkit.Maui.Markup;", "", StringComparison.Ordinal));
	}

	[Test]
	public async Task Analyze_SpanThatCanBeNull_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A(Span a, Span? b) => new Label { FormattedText = new FormattedString { Spans = { a, b } } };
				object B(Span a, Span? b) => new FormattedString { Spans = { a, b } };
				object C(bool isNew) => new FormattedString { Spans = { isNew ? new Span() : null } };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_CSharpVersionHasNoParamsSpans_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new Grid { Children = { new Label() } };
				object B(Span span) => new Label { FormattedText = new FormattedString { Spans = { span } } };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code, configure: static test => test.SolutionTransforms.Add(static (solution, projectId)
			=> solution.WithProjectParseOptions(projectId, ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!).WithLanguageVersion(LanguageVersion.CSharp12))));
	}

	[Test]
	public async Task Analyze_GeneratedCode_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V { object A() => new Label { Text = "a" }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code, static source => "// <auto-generated/>\n" + source);
	}

	[Test]
	public async Task Analyze_ProjectWithoutMarkup_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V { object A() => new Label { Text = "a" }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code,
			static source => source
				.Replace("using CommunityToolkit.Maui.Markup;", "", StringComparison.Ordinal)
				.Replace("using static CommunityToolkit.Maui.Markup.GridRowsColumns;", "", StringComparison.Ordinal),
			static test =>
			{
				foreach (var markupReference in test.TestState.AdditionalReferences.Where(static reference => reference.Display?.EndsWith("CommunityToolkit.Maui.Markup.dll", StringComparison.Ordinal) is true).ToList())
				{
					test.TestState.AdditionalReferences.Remove(markupReference);
				}
			});
	}

	[Test]
	public async Task Analyze_MemberWithMethodStandsBeforeOneThatStays_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class V
			{
				object A(View view) => new Card { Padding = 4, Elevation = 1, Content = view };
			}
			class Card : Border { public double Elevation { get; set; } }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_HiddenChildrenProperty_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Tile : Grid { public new IList<IView> Children { get; } = new List<IView>(); }
			class V { object A() => new Tile { Children = { new Label() } }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_HiddenHorizontalOptionsProperty_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Tile : Grid { public new LayoutOptions HorizontalOptions { get; set; } }
			class V { object A() => new Tile { HorizontalOptions = LayoutOptions.Center }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_OwnAddMethod_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Cards : VerticalStackLayout { public new void Add(IView view) => Children.Insert(0, view); }
			class V { object A() => new Cards { new Label() }; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_TypeThatIsNotBindable_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A() => new VisualState { Name = "Normal" };
				object B() => new GradientStopCollection { new GradientStop(Colors.Red, 0) };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_ListWithSetterAndGeneratedMethod_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Card : ContentView { public IList<string> Tags { get; set; } = new List<string>(); }
			class V { object A() => new Card { Tags = { "a", "b" } }; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard Tags<TCard>(this TCard card, params ReadOnlySpan<string> tags) where TCard : Card { card.Tags = [.. tags]; return card; }
				}
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	// As a method call, the style would be an MCTM017 error
	[Test]
	public async Task Analyze_StyleForAnotherControl_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				static Style TextStyle { get; } = new Style<Label>(Label.TextColorProperty, Colors.Red);
				static Style TitleStyle { get; } = new Style<Label>(Label.MaxLinesProperty, 2);
				object A() => new Span { Text = "a", Style = TextStyle };
				object B() => new Button { Text = "a", Style = TitleStyle };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}
}