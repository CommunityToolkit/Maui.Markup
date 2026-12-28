using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ObjectInitializerVerifier;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Which call sets a list or a new collection.</summary>
[TestFixture]
public class ObjectInitializerCollectionTests
{
	// Stand-ins for `params` methods that Markup doesn't have yet. The analyzer takes a generated method for Markup's.
	const string paramsMethods = """

		namespace CommunityToolkit.Maui.Markup
		{
			static class Stand_Ins
			{
				[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
				public static TBrush GradientStops<TBrush>(this TBrush brush, params ReadOnlySpan<GradientStop> stops) where TBrush : GradientBrush { brush.GradientStops = [.. stops]; return brush; }

				[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
				public static TElement StyleClass<TElement>(this TElement element, params ReadOnlySpan<string> styleClass) where TElement : StyleableElement { element.StyleClass = [.. styleClass]; return element; }
			}
		}
		""";

	[Test]
	public async Task Fix_NewFormattedStringWithSpans_PassesTheSpans()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(Span a, Span b) => [|new Label|] { FormattedText = new FormattedString { Spans = { a, b } } };
				View B(Span a) => [|new Label|] { FormattedText = new() { Spans = { a } } };
				View C(Span a) => [|new Label|] { FormattedText = new FormattedString() { Spans = { a, }, } };
				View D(Span b) => [|new Label|]
				{
					FormattedText = new FormattedString
					{
						Spans =
						{
							new Span
							{
								Parent = new Label()
							},
							b
						}
					},
					Padding = 2
				};
				View E(Span a, Span b) => [|new Label|]
				{
					FormattedText = new FormattedString {
						Spans = {
							a,
							b }
					}
				};
			}
			""";
		const string after = """
			class V
			{
				View A(Span a, Span b) => new Label().FormattedText(a, b);
				View B(Span a) => new Label().FormattedText(a);
				View C(Span a) => new Label().FormattedText(a);
				View D(Span b) => new Label()
					.FormattedText(
						new Span
						{
							Parent = new Label()
						},
						b)
					.Padding(2);
				View E(Span a, Span b) => new Label()
					.FormattedText(
						a,
						b);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_InitializersInsideTheElements_ConvertsThemToo()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|] { FormattedText = new FormattedString { Spans = { [|new Span|] { FontSize = 12 } } } };
				View B() => [|new Label|]
				{
					FormattedText = new FormattedString
					{
						Spans =
						{
							[|new Span|]
							{
								FontSize = 12,
								FontAttributes = FontAttributes.Bold
							}
						}
					}
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label().FormattedText(new Span().FontSize(12));
				View B() => new Label()
					.FormattedText(
						new Span()
							.FontSize(12)
							.Bold());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NewCollectionOfEveryForm_PassesTheElements()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|] { StyleClass = ["a", "b"] };
				View B() => [|new Label|] { StyleClass = new List<string> { "a", "b" } };
				View C() => [|new Label|] { StyleClass = new[] { "a", "b" } };
				View D() => [|new Label|] { StyleClass = new string[] { "a", "b" } };
				View E() => [|new Label|] { StyleClass = new List<string>() { "a" } };
				Brush F(GradientStop a, GradientStop b) => [|new LinearGradientBrush|] { GradientStops = new GradientStopCollection { a, b } };
				Brush G(GradientStop a) => [|new LinearGradientBrush|] { GradientStops = new() { a } };
				Brush H(GradientStop a) => [|new RadialGradientBrush|] { GradientStops = [a] };
				View I() => [|new Label|]
				{
					StyleClass =
					[
						"a",
						"b"
					],
					Text = "c"
				};
				View J() => [|new Label|]
				{
					StyleClass = new[]
						{
							"a",
							"b"
						}
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label().StyleClass("a", "b");
				View B() => new Label().StyleClass("a", "b");
				View C() => new Label().StyleClass("a", "b");
				View D() => new Label().StyleClass("a", "b");
				View E() => new Label().StyleClass("a");
				Brush F(GradientStop a, GradientStop b) => new LinearGradientBrush().GradientStops(a, b);
				Brush G(GradientStop a) => new LinearGradientBrush().GradientStops(a);
				Brush H(GradientStop a) => new RadialGradientBrush().GradientStops(a);
				View I() => new Label()
					.StyleClass(
						"a",
						"b")
					.Text("c");
				View J() => new Label()
					.StyleClass(
						"a",
						"b");
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + paramsMethods, after + paramsMethods);
	}

	[Test]
	public async Task Fix_CommentsAroundNewCollection_KeepsEveryOne()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(Span a, Span b) => [|new Label|]
				{
					FormattedText = /* one */ new FormattedString // two
					{
						// three
						Spans = // four
						{
							// five
							a, // six
							b // seven
						} // eight
					}, // nine
					Padding = 2
				};
				View B(Span a) => [|new Label|] { FormattedText = new /* one */ FormattedString /* two */ { /* three */ Spans /* four */ = /* five */ { /* six */ a /* seven */ } /* eight */ } /* nine */ };
				View C() => [|new Label|]
				{
					StyleClass =
					[
						"a"

						// last
					]
				};
			}
			""";
		const string after = """
			class V
			{
				View A(Span a, Span b) => new Label()
					.FormattedText( /* one */ // two
						// three
						// four
						// five
						a, // six
						b // seven
						// eight
					) // nine
					.Padding(2);
				View B(Span a) => new Label() /* nine */ .FormattedText(/* one */ /* two */ /* three */ /* four */ /* five */ /* six */ a /* seven */ /* eight */);
				View C() => new Label()
					.StyleClass(
						"a"
						// last
					);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + paramsMethods, after + paramsMethods);
	}

	[Test]
	public async Task Fix_InterfacePropertyWithListOrArray_PassesTheElements()
	{
		// Arrange
		const string members = """

			class Card : ContentView { public IEnumerable<string> Tags { get; set; } = []; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, params ReadOnlySpan<string> tags) where TCard : Card { card.Tags = [.. tags]; return card; }
				}
			}
			""";
		const string before = """
			class V
			{
				object A() => [|new Card|] { Tags = new List<string> { "a" } };
				object B() => [|new Card|] { Tags = new[] { "a" } };
				object C() => [|new Card|] { Tags = ["a"] };
			}
			""";
		const string after = """
			class V
			{
				object A() => new Card().Tags("a");
				object B() => new Card().Tags("a");
				object C() => new Card().Tags("a");
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + members, after + members);
	}

	[Test]
	public async Task Fix_MarkupAlsoHasMethodsWithOtherParameters_CallsTheParamsOne()
	{
		// Arrange
		const string members = """

			class Digits : Behavior<VisualElement>;
			namespace CommunityToolkit.Maui.Markup
			{
				static class Behaviors_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TElement Behaviors<TElement>(this TElement element, bool isEnabled, params ReadOnlySpan<Behavior> behaviors) where TElement : VisualElement => element;
				}
			}
			""";
		const string before = """
			class V
			{
				View A() => [|new Label|] { Behaviors = { new Digits() } };
				View B() => [|new Label|] { Behaviors = { new Digits(), new Digits() } };
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label().Behaviors(new Digits());
				View B() => new Label().Behaviors(new Digits(), new Digits());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + members, after + members);
	}

	[Test]
	public async Task Fix_CompilerPrefersTheParamsMethodForTwoElementsOnly_ConvertsOnlyThose()
	{
		// Arrange
		const string members = """

			class Digits : Behavior<VisualElement>;
			namespace CommunityToolkit.Maui.Markup
			{
				static class Behaviors_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TElement Behaviors<TElement>(this TElement element, Behavior behavior) where TElement : VisualElement => element;
				}
			}
			""";
		const string before = """
			class V
			{
				View A(Digits a) => new Label { Behaviors = { a } };
				View B(Digits a, Digits b) => [|new Label|] { Behaviors = { a, b } };
			}
			""";
		const string after = """
			class V
			{
				View A(Digits a) => new Label { Behaviors = { a } };
				View B(Digits a, Digits b) => new Label().Behaviors(a, b);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + members, after + members);
	}

	[Test]
	public async Task Analyze_CompilerPrefersAnotherMethodForTheNewCollection_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Card : ContentView { public IList<object> Tags { get; set; } = []; }
			class V { object A() => new Card { Tags = ["a"] }; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, params ReadOnlySpan<object> tags) where TCard : Card => card;
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, string tag) where TCard : Card => card;
				}
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_NoneOrSeveralParamsMethods_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Card : ContentView
			{
				public IList<string> Tags { get; } = [];
				public IList<string> Names { get; } = [];
			}
			class V
			{
				object A() => new Card { Tags = { "a" } };
				object B() => new Card { Names = { "a" } };
			}
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, string tag) where TCard : Card => card;
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Names<TCard>(this TCard card, params ReadOnlySpan<string> names) where TCard : Card => card;
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Names<TCard>(this TCard card, params ReadOnlySpan<object> names) where TCard : Card => card;
				}
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_CollectionThatHoldsMoreThanElements_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V
			{
				object A(Span a) => new Label { FormattedText = new FormattedString { Parent = a, Spans = { a } } };
				object B(Span a) => new Label { FormattedText = new FormattedString { Spans = { a }, Parent = a } };
				object C() => new Label { FormattedText = new FormattedString { Spans = { } } };
				object D() => new Label { FormattedText = new FormattedString { Parent = new Span() } };
				object E() => new Label { StyleClass = [] };
				object F() => new Label { StyleClass = new List<string>() };
				object G() => new Label { StyleClass = new string[1] { "a" } };
				object H() => new Label { StyleClass = new List<string>(4) { "a" } };
				object I(string[] more) => new Label { StyleClass = ["a", .. more] };
				object J() => new Label { StyleClass = new List<string> { { "a", "b" } } };
				object K(List<string> tags) => new Label { StyleClass = tags };
			}
			static class Extensions { public static void Add(this List<string> list, string first, string second) { } }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code + paramsMethods);
	}

	[Test]
	public async Task Analyze_CollectionOfAnotherType_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Paragraph : BindableObject { public IList<Span> Spans { get; } = new List<Span>(); }
			class Names : List<string> { public void Add(object name) { } }
			class Card : ContentView
			{
				public Paragraph? Summary { get; set; }
				public Names Tags { get; set; } = [];
				public object? Extra { get; set; }
			}
			class V
			{
				object B() => new Label { StyleClass = new System.Collections.ObjectModel.ObservableCollection<string> { "a" } };
				object C(Span a) => new Card { Summary = new Paragraph { Spans = { a } } };
				object D() => new Card { Tags = new Names { "a" } };
				object E() => new Card { Extra = new[] { "a" } };
				object F() => new Card { Extra = new List<string> { "a" } };
			}
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Summary<TCard>(this TCard card, params ReadOnlySpan<Span> spans) where TCard : Card => card;
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, params ReadOnlySpan<string> tags) where TCard : Card => card;
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Extra<TCard>(this TCard card, params ReadOnlySpan<string> extra) where TCard : Card => card;
				}
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code + paramsMethods);
	}

	[Test]
	public async Task Analyze_ElementThatTheParamsMethodCantTake_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Card : ContentView { public IEnumerable<object> Tags { get; set; } = []; }
			class V
			{
				object A() => new Card { Tags = new object[] { new object() } };
				object B(string? name) => new Label { StyleClass = [{|CS8601:name|}] };
				object C(string? name) => new Label { StyleClass = new List<string> { {|CS8604:name|} } };
				object E(Span a) => new Label { FormattedText = new FormattedString { Spans = { a, new Span { Parent = a.Parent } } } };
				object F(Label first) => new Label { StyleClass = [first.Assign(out Label other).Text ?? "", other.BindingContext?.ToString() ?? ""] };
			}
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, params ReadOnlySpan<string> tags) where TCard : Card => card;
				}
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code + paramsMethods);
	}

	[Test]
	public async Task Analyze_AppMethodHasTheSameName_ReportsNothing()
	{
		// Arrange
		const string code = """
			class V { object A() => new Label { StyleClass = ["a"] }; }
			static class Own { public static Label StyleClass(this Label label, int size) => label; }
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Fix_NewFormattedStringOfAControl_PassesTheSpansToTheLabel()
	{
		// Arrange
		const string before = """
			class V { View A(Span a) => [|new Label|] { FormattedText = new FormattedString { Spans = { a } } }; }
			""";
		const string after = """
			class V { View A(Span a) => new Label().FormattedText(a); }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NewFormattedStringOfAControlThatKeepsItsInitializer_CallsSpans()
	{
		// Arrange
		const string before = """
			class Card : ContentView { public FormattedString? FormattedText { get; set; } }
			class Note : FormattedString;
			class V
			{
				View A(Span a) => new Label { FormattedText = [|new FormattedString|] { Spans = { a } }, Visual = VisualMarker.Default };
				View B(Span a) => new Label { Visual = VisualMarker.Default, FormattedText = [|new FormattedString|] { Spans = { a } } };
				View C(Span a) => new Card { FormattedText = [|new FormattedString|] { Spans = { a } } };
				View D(Span a) => new Label { FormattedText = [|new Note|] { Spans = { a } } };
				View E(Span a, View b) => [|new Card|] { FormattedText = [|new FormattedString|] { Spans = { a } }, Content = b };
			}
			""";
		const string after = """
			class Card : ContentView { public FormattedString? FormattedText { get; set; } }
			class Note : FormattedString;
			class V
			{
				View A(Span a) => new Label { FormattedText = new FormattedString().Spans(a), Visual = VisualMarker.Default };
				View B(Span a) => new Label { Visual = VisualMarker.Default, FormattedText = new FormattedString().Spans(a) };
				View C(Span a) => new Card { FormattedText = new FormattedString().Spans(a) };
				View D(Span a) => new Label { FormattedText = new Note().Spans(a) };
				View E(Span a, View b) => new Card { FormattedText = new FormattedString().Spans(a) }.Content(b);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NewFormattedStringOutsideAnInitializer_CallsSpans()
	{
		// Arrange
		const string before = """
			class V
			{
				object A(Span a, Span b) => [|new FormattedString|] { Spans = { a, b } };
				void B(Label label, Span a) => label.FormattedText = [|new FormattedString|] { Spans = { a } };
			}
			""";
		const string after = """
			class V
			{
				object A(Span a, Span b) => new FormattedString().Spans(a, b);
				void B(Label label, Span a) => label.FormattedText = new FormattedString().Spans(a);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_OnlyElementIsNewWithoutType_WritesItsType()
	{
		// Arrange
		const string members = """

			namespace CommunityToolkit.Maui.Markup
			{
				static class MenuFlyoutItem_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TItem KeyboardAccelerators<TItem>(this TItem item, params ReadOnlySpan<KeyboardAccelerator> accelerators) where TItem : MenuFlyoutItem => item;
				}
			}
			""";
		const string before = """
			class V
			{
				View A() => [|new Label|] { FormattedText = new() { Spans = { new() { Parent = new Label() } } } };
				View B() => [|new Label|] { FormattedText = new() { Spans = { new() { Parent = new Label() }, new() { Parent = new Label() } } } };
				View C() => [|new Label|] { FormattedText = new() { Spans = { [|new()|] { FontSize = 12 } } } };
				Brush D() => [|new LinearGradientBrush|] { GradientStops = [new(Colors.Red, 0)] };
				object E() => [|new MenuFlyoutItem|] { KeyboardAccelerators = { new() { Key = "A" } } };
				View H(bool isNew) => [|new Label|] { FormattedText = new() { Spans = { isNew ? new() { Parent = new Label() } : (new() { Parent = new Label() }) } } };
				View J() => [|new Label|] { FormattedText = new() { Spans = { new() { Parent = new Label() }! } } };
				View I(int count) => [|new Label|] { FormattedText = new() { Spans = { count switch { 0 => new() { Parent = new Label() }, _ => new() { Parent = new Label() } } } } };
			Brush F() => [|new LinearGradientBrush|] { GradientStops = new() { new(Colors.Red, 0) } };
			View G() => [|new Label|]
			{
				FormattedText = new()
				{
					Spans =
					{
						new()
						{
							Parent = new Label()
						}
					}
				}
			};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label().FormattedText(new Span() { Parent = new Label() });
				View B() => new Label().FormattedText(new() { Parent = new Label() }, new() { Parent = new Label() });
				View C() => new Label().FormattedText(new Span().FontSize(12));
				Brush D() => new LinearGradientBrush().GradientStops(new GradientStop(Colors.Red, 0));
				object E() => new MenuFlyoutItem().KeyboardAccelerators(new KeyboardAccelerator() { Key = "A" });
				View H(bool isNew) => new Label().FormattedText(isNew ? new Span() { Parent = new Label() } : (new Span() { Parent = new Label() }));
				View J() => new Label().FormattedText(new Span() { Parent = new Label() }!);
				View I(int count) => new Label().FormattedText(count switch { 0 => new Span() { Parent = new Label() }, _ => new Span() { Parent = new Label() } });
			Brush F() => new LinearGradientBrush().GradientStops(new GradientStop(Colors.Red, 0));
			View G() => new Label()
				.FormattedText(
					new Span()
					{
						Parent = new Label()
					});
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + paramsMethods + members, after + paramsMethods + members);
	}

	[Test]
	public async Task Fix_ElementsOnTheLineOfTheirBrace_StayOnTheLineOfTheCall()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(Span a, Span b) => [|new Label|]
				{
					FormattedText = new FormattedString
					{
						Spans = { a, b }
					},
					Padding = 2
				};
				View B(Span a, Span b) => [|new Label|]
				{
					FormattedText = new FormattedString // text
					{
						Spans = { a, b } // both
					}
				};
				View C() => [|new Label|]
				{
					StyleClass = new List<string>
					{ "a", "b" }
				};
				View D(Span a) => [|new Label|]
				{
					FormattedText = new FormattedString
					{
						Spans = { a,
							new Span { Parent = new Label() } }
					}
				};
			}
			""";
		const string after = """
			class V
			{
				View A(Span a, Span b) => new Label()
					.FormattedText(a, b)
					.Padding(2);
				View B(Span a, Span b) => new Label()
					.FormattedText( // text
						a, b // both
					);
				View C() => new Label()
					.StyleClass("a", "b");
				View D(Span a) => new Label()
					.FormattedText(a,
						new Span { Parent = new Label() });
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + paramsMethods, after + paramsMethods);
	}

	[Test]
	public async Task Fix_FirstElementOnTheLineOfItsBrace_StaysOnTheLineOfTheCall()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(Span a, Span b) => [|new Label|]
				{
					FormattedText =
						new FormattedString { Spans = { a, b } }
				};
				View B() => [|new Label|]
				{
					StyleClass =
						["a", "b"]
				};
				View C(Span b) => [|new Label|]
				{
					FormattedText = new()
					{
						Spans = { new Span
						{
							Parent = new Label()
						}, b }
					}
				};
			}
			""";
		const string after = """
			class V
			{
				View A(Span a, Span b) => new Label()
					.FormattedText(a, b);
				View B() => new Label()
					.StyleClass("a", "b");
				View C(Span b) => new Label()
					.FormattedText(new Span
					{
						Parent = new Label()
					}, b);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + paramsMethods, after + paramsMethods);
	}

	[Test]
	public async Task Fix_MarkupAlsoHasMethodForTheWholeCollection_PassesTheElementsWhenItCan()
	{
		// Arrange
		const string members = """

			class Card : ContentView { public IList<string> Tags { get; set; } = []; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, IList<string> tags) where TCard : Card { card.Tags = tags; return card; }
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Tags<TCard>(this TCard card, params ReadOnlySpan<string> tags) where TCard : Card { card.Tags = [.. tags]; return card; }
				}
			}
			""";
		const string before = """
			class V
			{
				object A() => [|new Card|] { Tags = new List<string> { "a" } };
				object B() => [|new Card|] { Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "a" } };
				object C() => [|new Card|] { Tags = new List<string>(4) { "a" } };
				object D(View a) => [|new Border|] { Content = [|new Grid|] { a } };
			}
			""";
		const string after = """
			class V
			{
				object A() => new Card().Tags("a");
				object B() => new Card().Tags(new System.Collections.ObjectModel.ObservableCollection<string> { "a" });
				object C() => new Card().Tags(new List<string>(4) { "a" });
				object D(View a) => new Border().Content(new Grid().Children(a));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + members, after + members);
	}

	[Test]
	public async Task Fix_CodeIndentedWithSpaces_IndentsTheElementsWithSpaces()
	{
		// Arrange
		const string before = """
			class V
			{
			    View A(Span a, Span b) => [|new Label|]
			    {
			        FormattedText = new FormattedString // text
			        {
			            Spans = { a, b } // both
			        }
			    };
			  View B(Span a, Span b) => [|new Label|]
			  {
			    FormattedText = new FormattedString
			    {
			      Spans =
			      {
			        a,
			        b
			      }
			    }
			  };
			}
			""";
		const string after = """
			class V
			{
			    View A(Span a, Span b) => new Label()
			        .FormattedText( // text
			            a, b // both
			        );
			  View B(Span a, Span b) => new Label()
			    .FormattedText(
			      a,
			      b);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_OnlyElementAfterMembersThatStay_WritesItsType()
	{
		// Arrange
		const string members = """

			class Card : ContentView { public required string Number { get; set; } public IList<Span> Lines { get; } = []; public IList<Span> Notes { get; set; } = []; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Lines<TCard>(this TCard card, params ReadOnlySpan<Span> lines) where TCard : Card { foreach (var line in lines) { card.Lines.Add(line); } return card; }
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TCard Notes<TCard>(this TCard card, IList<Span> notes) where TCard : Card { card.Notes = notes; return card; }
				}
			}
			""";
		const string before = """
			class V
			{
				object A(View a) => [|new Card|] { Number = "a", Lines = { new() { Parent = new Label() } }, Content = a };
				object B(View a) => [|new Card|] { Number = "a", Notes = new List<Span> { new() { Parent = new Label() } }, Content = a };
			}
			""";
		const string after = """
			class V
			{
				object A(View a) => new Card { Number = "a" }.Lines(new Span() { Parent = new Label() }).Content(a);
				object B(View a) => new Card { Number = "a" }.Notes(new List<Span> { new() { Parent = new Label() } }).Content(a);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before + members, after + members);
	}
}