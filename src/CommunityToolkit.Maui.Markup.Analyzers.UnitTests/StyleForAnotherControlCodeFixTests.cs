using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.StyleForAnotherControlAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.StyleForAnotherControlCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.StyleForAnotherControlSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class StyleForAnotherControlCodeFixTests
{
	[TestCase(
		"new Span().Text(\"a\").Style([|new Style<Label>((Label.TextColorProperty, Colors.Red), (Label.FontSizeProperty, 16d))|]).Bold()",
		"new Span().Text(\"a\").Style(new Style<Span>((Span.TextColorProperty, Colors.Red), (Span.FontSizeProperty, 16d))).Bold()",
		"Change the style to 'Style<Span>'")]
	[TestCase(
		"new Span().Style([|new Style<Label>((Label.PaddingProperty, new Thickness(8)), (Label.TextColorProperty, Colors.Red), (Label.MaxLinesProperty, 2), (Label.FontSizeProperty, 16d), (Label.MarginProperty, new Thickness(8)))|])",
		"new Span().Style(new Style<Span>((Span.TextColorProperty, Colors.Red), (Span.FontSizeProperty, 16d)))",
		"Change the style to 'Style<Span>' without Padding, MaxLines, Margin")]
	[TestCase(
		"new Span().Style([|new Style<Label>(Label.PaddingProperty, new Thickness(8)).Add(Label.TextColorProperty, Colors.Red)|])",
		"new Span().Style(new Style<Span>().Add(Span.TextColorProperty, Colors.Red))",
		"Change the style to 'Style<Span>' without Padding")]
	[TestCase(
		"new Span().Style([|new Style<Label>(Label.TextColorProperty, Colors.Red).Add(Label.PaddingProperty, new Thickness(8)).Add((Label.MaxLinesProperty, 2)).AddAppThemeBinding(VisualElement.BackgroundColorProperty, Colors.Red, Colors.Blue).AddAppThemeBindings((Label.TextTypeProperty, TextType.Html, TextType.Text), (Label.FontSizeProperty, 12d, 14d)).ApplyToDerivedTypes(true).CanCascade(true)|])",
		"new Span().Style(new Style<Span>(Span.TextColorProperty, Colors.Red).AddAppThemeBinding(Span.BackgroundColorProperty, Colors.Red, Colors.Blue).AddAppThemeBindings((Span.FontSizeProperty, 12d, 14d)).ApplyToDerivedTypes(true).CanCascade(true))",
		"Change the style to 'Style<Span>' without Padding, MaxLines, TextType")]
	[TestCase(
		"new BoxView().Style([|new Style<Button>((Button.CornerRadiusProperty, 8), (Button.TextColorProperty, Colors.Red), (Button.OpacityProperty, 0.5))|])",
		"new BoxView().Style(new Style<BoxView>((BoxView.OpacityProperty, 0.5)))",
		"Change the style to 'Style<BoxView>' without CornerRadius, TextColor")]
	[TestCase(
		"new Controls.Chip().Style([|new Style<Label>((Label.FontSizeProperty, 8d), (Label.MaxLinesProperty, 2))|])",
		"new Controls.Chip().Style(new Style<Controls.Chip>((Controls.Chip.FontSizeProperty, 8d)))",
		"Change the style to 'Style<Chip>' without MaxLines")]
	public async Task Fix_StyleWrittenInTheCall_BecomesAStyleForTheControl(string call, string fixedCall, string title)
	{
		// Arrange
		static string CreateSource(string call) => $$"""
			namespace Shop.Controls { class Chip : Button; }
			namespace Shop.Pages { class HomePage : ContentPage { object view = {{call}}; } }
			""";

		// Act & Assert
		await VerifyAsync(CreateSource(call), CreateSource(fixedCall), title);
	}

	[TestCase(".Add(Label.PaddingProperty, new Thickness(8))\n\t\t.Add(Label.FontSizeProperty, 8d)", ".Add(Span.FontSizeProperty, 8d)")]
	[TestCase(".Add(Label.FontSizeProperty, 8d)\n\t\t.Add(Label.PaddingProperty, new Thickness(8))", ".Add(Span.FontSizeProperty, 8d)")]
	[TestCase(".Add(Label.FontSizeProperty, 8d)\n\t\t.Add(Label.PaddingProperty, new Thickness(8))\n\t\t.ApplyToDerivedTypes(true)", ".Add(Span.FontSizeProperty, 8d)\n\t\t.ApplyToDerivedTypes(true)")]
	public async Task Fix_StyleOnManyLines_KeepsTheLinesOfTheSettersThatStay(string calls, string fixedCalls)
	{
		// Arrange
		var source = "class HomePage : ContentPage\n{\n\tSpan title = new Span().Style([|new Style<Label>()\n\t\t" + calls + "|]);\n}";
		var fixedSource = "class HomePage : ContentPage\n{\n\tSpan title = new Span().Style(new Style<Span>()\n\t\t" + fixedCalls + ");\n}";

		// Act & Assert
		await VerifyAsync(source, fixedSource, "Change the style to 'Style<Span>' without Padding");
		await VerifyAsync(source.ReplaceLineEndings("\r\n"), fixedSource.ReplaceLineEndings("\r\n"), "Change the style to 'Style<Span>' without Padding");
	}

	[TestCase("()\n\t\t.Add(Label.FontSizeProperty, 8d) // small\n\t\t.Add(Label.PaddingProperty, new Thickness(8)) // room\n\t\t.CanCascade(true)", "()\n\t\t.Add(Span.FontSizeProperty, 8d) // small\n\t\t.CanCascade(true)")]
	[TestCase("()\n\t\t.Add(Label.FontSizeProperty, 8d) // small\n\t\t.Add(Label.PaddingProperty, new Thickness(8))", "()\n\t\t.Add(Span.FontSizeProperty, 8d) // small\n\t\t")]
	[TestCase("(\n\t\t(Label.FontSizeProperty, 8d), // small\n\t\t(Label.PaddingProperty, new Thickness(8)) // room\n\t)", "(\n\t\t(Span.FontSizeProperty, 8d) // small\n\t)")]
	[TestCase("(\n\t\t(Label.FontSizeProperty, 8d),\n\t\t(Label.PaddingProperty, new Thickness(8))\n\t)", "(\n\t\t(Span.FontSizeProperty, 8d)\n\t)")]
	[TestCase("(\n\t\t(Label.PaddingProperty, new Thickness(8)), // room\n\t\t(Label.FontSizeProperty, 8d) // small\n\t)", "(\n\t\t(Span.FontSizeProperty, 8d) // small\n\t)")]
	[TestCase("(\n\t\t(Label.PaddingProperty, new Thickness(8))\n\t).Add(Label.FontSizeProperty, 8d)", "().Add(Span.FontSizeProperty, 8d)")]
	[TestCase("()\n\t\t.Add(Label.FontSizeProperty, 8d)\n\t\t.Add(Label.PaddingProperty, new Thickness(8)) // room\n\t\t.CanCascade(true)", "()\n\t\t.Add(Span.FontSizeProperty, 8d)\n\t\t.CanCascade(true)")]
	[TestCase("(\n\t\t(Label.FontSizeProperty, 8d),\n\t\t(Label.PaddingProperty, new Thickness(8)) // room\n\t)", "(\n\t\t(Span.FontSizeProperty, 8d)\n\t)")]
	[TestCase("()\n\t\t.Add(Label.FontSizeProperty, 8d) /* small */\n\t\t.Add(Label.PaddingProperty, new Thickness(8)) /* room */\n\t\t.CanCascade(true)", "()\n\t\t.Add(Span.FontSizeProperty, 8d) /* small */\n\t\t.CanCascade(true)")]
	[TestCase("(\n\t\tLabel.PaddingProperty,\n\t\tnew Thickness(8)\n\t).Add(Label.FontSizeProperty, 8d)", "().Add(Span.FontSizeProperty, 8d)")]
	public async Task Fix_LeftOutSetter_LeavesTheCommentsAndLinesOfTheOthers(string setters, string fixedSetters)
	{
		// Arrange
		var source = "class HomePage : ContentPage\n{\n\tSpan title = new Span().Style([|new Style<Label>" + setters + "|]);\n}";
		var fixedSource = "class HomePage : ContentPage\n{\n\tSpan title = new Span().Style(new Style<Span>" + fixedSetters + ");\n}";

		// Act & Assert
		await VerifyAsync(source, fixedSource, "Change the style to 'Style<Span>' without Padding");
		await VerifyAsync(source.ReplaceLineEndings("\r\n"), fixedSource.ReplaceLineEndings("\r\n"), "Change the style to 'Style<Span>' without Padding");
	}

	[Test]
	public async Task Fix_SharedStyle_GetsACopyAndStaysAsItIs()
	{
		// Act & Assert
		await VerifyAsync(
			"""
			class HomePage : ContentPage
			{
				Label title = new Label().Style(AppStyles.LabelStyle);
				Span subtitle = new Span().Text("a").Style([|AppStyles.LabelStyle|]);
			}
			""",
			"""
			class HomePage : ContentPage
			{
				Label title = new Label().Style(AppStyles.LabelStyle);
				Span subtitle = new Span().Text("a").Style(AppStyles.SpanStyle);
			}
			""",
			"Create 'SpanStyle' from 'LabelStyle' without Padding",
			("""
			static class AppStyles
			{
				static readonly Color accent = Colors.Red;

				#region Text
				/// <summary>For every text</summary>
				public static Style LabelStyle { get; } = new Style<Label>()
					.AddAppThemeBinding(Label.TextColorProperty, accent, Colors.White)
					.Add(Label.PaddingProperty, new Thickness(8));
				#endregion

				public static Style ButtonStyle { get; } = new Style<Button>();
			}
			""",
			"""
			static class AppStyles
			{
				static readonly Color accent = Colors.Red;

				#region Text
				/// <summary>For every text</summary>
				public static Style LabelStyle { get; } = new Style<Label>()
					.AddAppThemeBinding(Label.TextColorProperty, accent, Colors.White)
					.Add(Label.PaddingProperty, new Thickness(8));

				public static Style SpanStyle { get; } = new Style<Span>()
					.AddAppThemeBinding(Span.TextColorProperty, accent, Colors.White);
				#endregion

				public static Style ButtonStyle { get; } = new Style<Button>();
			}
			"""));
	}

	[TestCase("public static Style<Label> Title = new(Label.TextColorProperty, Colors.Red);", "Title", "public static Style<Span> TitleSpan = new(Span.TextColorProperty, Colors.Red);", "TitleSpan")]
	[TestCase("internal static readonly Style titleStyle = new Style<Label>(Label.TextColorProperty, Colors.Red);", "titleStyle", "internal static readonly Style titleSpanStyle = new Style<Span>(Span.TextColorProperty, Colors.Red);", "titleSpanStyle")]
	[TestCase("public static Style WhiteLabelStyle => new Style<Label>(Label.TextColorProperty, Colors.White);", "WhiteLabelStyle", "public static Style WhiteSpanStyle => new Style<Span>(Span.TextColorProperty, Colors.White);", "WhiteSpanStyle")]
	public async Task Fix_SharedStyle_CopyKeepsItsFormAndIsNamedAfterTheControl(string declaration, string name, string copy, string copyName)
	{
		// Act & Assert
		await VerifyAsync(
			$$"""class HomePage : ContentPage { Span span = new Span().Style([|AppStyles.{{name}}|]); }""",
			$$"""class HomePage : ContentPage { Span span = new Span().Style(AppStyles.{{copyName}}); }""",
			null,
			($"static class AppStyles\n{{\n\t{declaration}\n}}", $"static class AppStyles\n{{\n\t{declaration}\n\t{copy}\n}}"));
	}

	[Test]
	public async Task Fix_LocalStyle_GetsACopyBelowIt()
	{
		// Act & Assert
		await VerifyAsync(
			"""
			class HomePage : ContentPage
			{
				public HomePage()
				{
					var hintStyle = new Style<Label>(Label.TextColorProperty, Colors.Red);
					Content = new Label().Style(hintStyle).FormattedText(new Span().Style([|hintStyle|]), new Span().Style([|hintStyle|]));
				}
			}
			""",
			"""
			class HomePage : ContentPage
			{
				public HomePage()
				{
					var hintStyle = new Style<Label>(Label.TextColorProperty, Colors.Red);
					var hintSpanStyle = new Style<Span>(Span.TextColorProperty, Colors.Red);
					Content = new Label().Style(hintStyle).FormattedText(new Span().Style(hintSpanStyle), new Span().Style(hintSpanStyle));
				}
			}
			""",
			null);
	}

	[Test]
	public async Task Fix_StyleForTheControlIsThereAlready_UsesIt()
	{
		// Arrange
		const string styles = "static class AppStyles { public static Style LabelStyle { get; } = new Style<Label>(Label.MaxLinesProperty, 2); public static Style<Entry> EntryStyle = new(); }";

		// Act & Assert
		await VerifyAsync(
			"class HomePage : ContentPage { Entry entry = new Entry().Style([|AppStyles.LabelStyle|]); }",
			"class HomePage : ContentPage { Entry entry = new Entry().Style(AppStyles.EntryStyle); }",
			"Use 'EntryStyle'",
			(styles, styles));
	}

	[TestCase("static Style LabelStyle { get; } = new Style<Label>(Label.MaxLinesProperty, 2); static int SpanStyle => 1; Span span = new Span().Style([|LabelStyle|]);")]
	[TestCase("static Style LabelStyle { get; } = new Style<Label>(Label.FontSizeProperty, 2); static Style<Button> SpanStyle = new(); Span span = new Span().Style([|LabelStyle|]);")]
	public async Task Fix_NameIsTakenBySomethingElse_IsNotOffered(string members)
	{
		// Act & Assert
		await VerifyNoFixAsync(members);
	}

	[TestCase("new Style<Label>(Label.TextColorProperty, Colors.Red).BasedOn(new Style<Label>(Label.FontSizeProperty, 12d))")]
	[TestCase("new Style<Label>(Label.TextColorProperty, Colors.Red).Add(new Trigger(typeof(Label)) { Property = Label.TextProperty, Value = \"\" })")]
	[TestCase("new Style<Label>((Label.TextColorProperty, Colors.Red), (VisualStateManager.VisualStateGroupsProperty, new VisualStateGroupList()))")]
	[TestCase("new Style<Label>((Label.TextColorProperty, Colors.Red), (ToolTipProperties.TextProperty, \"Help\"))")]
	[TestCase("new Style<Label>(new Style(typeof(Label)))")]
	[TestCase("new Style<Label>(Label.PaddingProperty, new Thickness(8))")]
	[TestCase("new Style<Label>()")]
	[TestCase("new Style(typeof(Label)) { Setters = { new Setter { Property = Label.TextColorProperty, Value = Colors.Red } } }")]
	[TestCase("new Style<Label>(\n#if WINDOWS\n(Label.PaddingProperty, new Thickness(8)),\n#endif\n(Label.TextColorProperty, Colors.Red))")]
	public async Task Fix_StyleThatNeedsADecision_IsNotOffered(string style)
	{
		// Act & Assert
		await VerifyNoFixAsync($"static readonly Style labelStyle = {style}; Span span = new Span().Style([|labelStyle|]);");
		await VerifyNoFixAsync($"Span span = new Span().Style([|{style}|]);");
	}

	[TestCase("static Style<Label> labelStyle = CreateStyle(); static Style<Label> CreateStyle() => new(Label.FontSizeProperty, 12d); Span span = new Span().Style([|labelStyle|]);")]
	[TestCase("static Style<Label> labelStyle = new(Label.FontSizeProperty, 12d), otherStyle = new(); Span span = new Span().Style([|labelStyle|]);")]
	[TestCase("static Span Create(Style<Label> labelStyle) => new Span().Style([|labelStyle|]);")]
	[TestCase("\n#if WINDOWS\nstatic Style<Label> labelStyle = new(Label.FontSizeProperty, 14d);\n#else\nstatic Style<Label> labelStyle = new(Label.FontSizeProperty, 12d);\n#endif\nSpan span = new Span().Style([|labelStyle|]);")]
	public async Task Fix_StyleWithoutADeclarationToCopy_IsNotOffered(string members)
	{
		// Act & Assert
		await VerifyNoFixAsync(members);
	}

	// A setter behind #if can throw on the other platform
	[TestCase("static readonly Style labelStyle = new Style<Label>(Label.FontSizeProperty, 12d)\n#if WINDOWS\n.Add(Label.PaddingProperty, new Thickness(8))\n#endif\n; Span span = new Span().Style([|labelStyle|]);")]
	[TestCase("Span span = new Span().Style([|new Style<Label>(Label.FontSizeProperty, 12d)|]\n#if WINDOWS\n.Add(Label.PaddingProperty, new Thickness(8))\n#endif\n);")]
	public async Task Fix_StyleThatEndsWithIfDirective_IsNotOffered(string members)
	{
		// Act & Assert
		await VerifyNoFixAsync(members);
	}

	[TestCase("static void Build(bool isImportant) { var hintStyle = new Style<Label>(Label.FontSizeProperty, 12d); if (isImportant) { hintStyle.Add(Label.TextColorProperty, Colors.Red); } var span = new Span().Style([|hintStyle|]); }")]
	[TestCase("static void Build(Style baseStyle) { var captionStyle = new Style<Label>(Label.FontSizeProperty, 12d); captionStyle.BasedOn(baseStyle); var span = new Span().Style([|captionStyle|]); }")]
	[TestCase("static readonly Style<Label> labelStyle = new(Label.FontSizeProperty, 12d); static HomePage() => labelStyle.ApplyToDerivedTypes(true).CanCascade(true); Span span = new Span().Style([|labelStyle|]);")]
	[TestCase("static readonly Style<Label> labelStyle = new(Label.FontSizeProperty, 12d); static HomePage() => labelStyle.MauiStyle.CanCascade = true; Span span = new Span().Style([|labelStyle|]);")]
	[TestCase("static Style<Label> labelStyle = new(Label.FontSizeProperty, 12d); static void Reset() => HomePage.labelStyle = new(Label.FontSizeProperty, 24d); Span span = new Span().Style([|labelStyle|]);")]
	[TestCase("static void Build() { Style<Label> redStyle; var labelStyle = new Style<Label>(Label.FontSizeProperty, 12d); redStyle = labelStyle.Add(Label.TextColorProperty, Colors.Red); var span = new Span().Style([|labelStyle|]); }")]
	public async Task Fix_StyleChangedAfterItsDeclaration_IsNotOffered(string members)
	{
		// Act & Assert
		await VerifyNoFixAsync(members);
	}

	[Test]
	public async Task Fix_SharedStyleChangedInAnotherFile_IsNotOffered()
	{
		// Arrange
		const string page = "class HomePage : ContentPage { Span span = new Span().Style([|AppStyles.LabelStyle|]); }";
		const string styles = "static class AppStyles { public static Style<Label> LabelStyle { get; } = new(Label.FontSizeProperty, 12d); }";
		const string app = "class App { App() => AppStyles.LabelStyle.Add(Label.TextColorProperty, Colors.Red); }";

		// Act & Assert
		await VerifyAsync(page, page, null, (styles, styles), (app, app));
	}

	[Test]
	public async Task Fix_CallHasItsOwnStyleWithTheNewName_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoFixAsync(
			"static readonly Style SpanStyle = new Style<Span>(); Span span = new Span().Style([|LabelStyle|]);",
			"class BasePage : ContentPage { protected static readonly Style LabelStyle = new Style<Label>(Label.FontSizeProperty, 12d); }",
			"BasePage");
	}

	[Test]
	public async Task Fix_CopyWouldClashWithALocalOfABlockBelow_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoFixAsync("static void Build() { var labelStyle = new Style<Label>(Label.FontSizeProperty, 12d); var span = new Span().Style([|labelStyle|]); { var spanStyle = 1; } }");
	}

	[Test]
	public async Task Fix_CopyWouldExposeAnInternalControl_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoFixAsync("Span span = new LinkSpan().Style([|AppStyles.Title|]);", "class LinkSpan : Span; public static class AppStyles { public static Style<Label> Title = new(Label.FontSizeProperty, 12d); }");
	}

	[Test]
	public async Task FixAll_OneStyleOnSpansInTwoFiles_CreatesOneCopy()
	{
		// Act & Assert
		await VerifyAsync(
			"class HomePage : ContentPage { Span first = new Span().Style([|AppStyles.LabelStyle|]); Span second = new Span().Style([|AppStyles.LabelStyle|]); }",
			"class HomePage : ContentPage { Span first = new Span().Style(AppStyles.SpanStyle); Span second = new Span().Style(AppStyles.SpanStyle); }",
			null,
			("class DetailPage : ContentPage { Span first = new Span().Style([|AppStyles.LabelStyle|]); }", "class DetailPage : ContentPage { Span first = new Span().Style(AppStyles.SpanStyle); }"),
			(
				"static class AppStyles\n{\n\tpublic static Style LabelStyle { get; } = new Style<Label>(Label.FontSizeProperty, 12d);\n}",
				"static class AppStyles\n{\n\tpublic static Style LabelStyle { get; } = new Style<Label>(Label.FontSizeProperty, 12d);\n\tpublic static Style SpanStyle { get; } = new Style<Span>(Span.FontSizeProperty, 12d);\n}"
			));
	}

	[Test]
	public async Task FixAllInDocument_StyleUsedInTwoFiles_ChangesOnlyTheCallsOfThatDocument()
	{
		// Arrange
		const string style = "static class AppStyles\n{\n\tpublic static Style LabelStyle { get; } = new Style<Label>(Label.FontSizeProperty, 12d);";
		var test = new Test
		{
			TestCode = Usings + "class HomePage : ContentPage { Span first = new Span().Style([|AppStyles.LabelStyle|]); }",
			FixedCode = Usings + "class HomePage : ContentPage { Span first = new Span().Style(AppStyles.SpanStyle); }",
			MarkupOptions = MarkupOptions.UseFirstDescriptor,
			// One for each document
			NumberOfFixAllInDocumentIterations = 2
		};
		test.TestState.Sources.Add(Usings + "class DetailPage : ContentPage { Span first = new Span().Style([|AppStyles.LabelStyle|]); }");
		test.TestState.Sources.Add(Usings + style + "\n}");
		test.FixedState.Sources.Add(Usings + "class DetailPage : ContentPage { Span first = new Span().Style(AppStyles.SpanStyle); }");
		test.FixedState.Sources.Add(Usings + style + "\n\tpublic static Style SpanStyle { get; } = new Style<Span>(Span.FontSizeProperty, 12d);\n}");

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[Test]
	public async Task FixAll_ManyCallsRightBelowTheirStyle_CreatesOneCopyForAllOfThem()
	{
		// Arrange
		static string CreateSource(string copy, Func<string, string> getStyleName) => $$"""
			class HomePage : ContentPage
			{
				static readonly Style titleStyle = new Style<Label>(Label.FontSizeProperty, 24d);{{copy.Replace("hint", "title")}}
				readonly Span first = new Span().Style({{getStyleName("title")}});
				readonly Span second = new Span().Style({{getStyleName("title")}});
				readonly Span third = new Span().Style({{getStyleName("title")}});

				static void Build()
				{
					var hintStyle = new Style<Label>(Label.FontSizeProperty, 24d);{{copy.Replace("static readonly Style", "\tvar")}}
					var first = new Span().Style({{getStyleName("hint")}});
					var second = new Span().Style({{getStyleName("hint")}});
					var third = new Span().Style({{getStyleName("hint")}});
				}
			}
			""".ReplaceLineEndings();
		var test = new Test
		{
			TestCode = Usings + CreateSource("", static name => $"[|{name}Style|]"),
			FixedCode = Usings + CreateSource("\n\tstatic readonly Style hintSpanStyle = new Style<Span>(Span.FontSizeProperty, 24d);", static name => $"{name}SpanStyle"),
			// One for each style
			NumberOfFixAllIterations = 2,
			MarkupOptions = MarkupOptions.UseFirstDescriptor
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	// The title names the copy for one control
	[Test]
	public async Task FixAll_OneStyleOnASpanAndAButton_ChangesOnlyTheCallsOfOneControl()
	{
		// Arrange
		const string buttonPage = Usings + "class DetailPage : ContentPage { Button button = new Button().Style([|AppStyles.LabelStyle|]); }";
		var test = new Test
		{
			TestCode = Usings + "class HomePage : ContentPage { Span span = new Span().Style([|AppStyles.LabelStyle|]); }",
			FixedCode = Usings + "class HomePage : ContentPage { Span span = new Span().Style(AppStyles.SpanStyle); }",
			CodeActionEquivalenceKey = StyleForAnotherControlCodeFixProvider.EquivalenceKeyPrefix + "global::Microsoft.Maui.Controls.Span_AppStyles.LabelStyle",
			MarkupOptions = MarkupOptions.UseFirstDescriptor
		};
		test.TestState.Sources.Add(buttonPage);
		test.TestState.Sources.Add(Usings + "static class AppStyles\n{\n\tpublic static Style LabelStyle { get; } = new Style<Label>((Label.FontSizeProperty, 12d), (Label.MaxLinesProperty, 2));\n}");
		test.FixedState.Sources.Add(buttonPage);
		test.FixedState.Sources.Add(Usings + "static class AppStyles\n{\n\tpublic static Style LabelStyle { get; } = new Style<Label>((Label.FontSizeProperty, 12d), (Label.MaxLinesProperty, 2));\n\tpublic static Style SpanStyle { get; } = new Style<Span>((Span.FontSizeProperty, 12d));\n}");
		test.FixedState.MarkupHandling = MarkupMode.Allow;

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public async Task Fix_InTurkish_KeepsTheLetterI() => await VerifyNameWithTheLetterIAsync();

	[Test]
	[SetCulture("az-Latn-AZ")]
	[SetUICulture("az-Latn-AZ")]
	public async Task Fix_InAzerbaijani_KeepsTheLetterI() => await VerifyNameWithTheLetterIAsync();

	static async Task VerifyAsync(string source, string fixedSource, string? title, params (string Source, string FixedSource)[] otherFiles)
	{
		var test = new Test
		{
			TestCode = Usings + source,
			FixedCode = Usings + fixedSource,
			MarkupOptions = MarkupOptions.UseFirstDescriptor,
			CodeActionVerifier = (action, verifier) =>
			{
				if (title is not null)
				{
					verifier.Equal(title, action.Title);
				}
			}
		};

		foreach (var (otherSource, otherFixedSource) in otherFiles)
		{
			test.TestState.Sources.Add(Usings + otherSource);
			test.FixedState.Sources.Add(Usings + otherFixedSource);
		}

		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	static async Task VerifyNoFixAsync(string members, string types = "", string baseType = "ContentPage")
	{
		var source = $"class HomePage : {baseType}\n{{\n\t{members}\n}}\n{types}";
		await VerifyAsync(source, source, null);
	}

	static async Task VerifyNameWithTheLetterIAsync()
	{
		// Act & Assert
		await VerifyAsync(
			"class HomePage : ContentPage\n{\n\tstatic readonly Style labelStyle = new Style<Label>((Label.PaddingProperty, new Thickness(8)), (Label.LineHeightProperty, 2d));\n\tView button = new ImageButton().Style([|labelStyle|]);\n}",
			"class HomePage : ContentPage\n{\n\tstatic readonly Style labelStyle = new Style<Label>((Label.PaddingProperty, new Thickness(8)), (Label.LineHeightProperty, 2d));\n\tstatic readonly Style imageButtonStyle = new Style<ImageButton>((ImageButton.PaddingProperty, new Thickness(8)));\n\tView button = new ImageButton().Style(imageButtonStyle);\n}",
			"Create 'imageButtonStyle' from 'labelStyle' without LineHeight");
	}
}