using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.StyleForAnotherControlAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.StyleForAnotherControlCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.StyleForAnotherControlSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class StyleForAnotherControlAnalyzerTests
{
	static DiagnosticResult Expect(string targetName, string controlName, string? missingPropertyName = null)
		=> new DiagnosticResult(new StyleForAnotherControlAnalyzer().SupportedDiagnostics[missingPropertyName is null ? 0 : 1])
			.WithLocation(0)
			.WithArguments(missingPropertyName is null ? [targetName, controlName] : [targetName, controlName, missingPropertyName]);

	[TestCase("new Span().Style({|#0:AppStyles.TextStyle|});")]
	[TestCase("new Span().Style({|#0:AppStyles.Title|});")]
	[TestCase("new Span().Style({|#0:AppStyles.ResourceTitle|});")]
	[TestCase("new Span().Style({|#0:labelStyle|});")]
	[TestCase("new Span().Style({|#0:CreateStyle(Label.MaxLinesProperty)|});")]
	[TestCase("new Span().Style({|#0:isBig ? labelStyle : AppStyles.Title|});")]
	[TestCase("var hintStyle = new Style<Label>(Label.FontSizeProperty, 12d); new Span().Text(\"a\").Style({|#0:hintStyle|}).Bold();")]
	[TestCase("new Span().Style({|#0:new Style<Label>(Label.FontSizeProperty, 12d)|});")]
	[TestCase("new Span().Style(({|#0:new Style<Label>(Label.FontSizeProperty, 12d)|}));")]
	[TestCase("new Span().Style({|#0:new Style(typeof(Label))|});")]
	[TestCase("new Span().Style({|#0:new(typeof(Label))|});")]
	[TestCase("optionalSpan?.Style({|#0:AppStyles.TextStyle|});")]
	[TestCase("SpanExtensions.Style(new Span(), {|#0:AppStyles.TextStyle|});")]
	public async Task Style_ForALabelOnASpan_IsReported(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Styles, Expect("Label", "Span"));
	}

	[TestCase("new Span().Style({|#0:AppStyles.LabelStyle|});", "Label", "Span", "MaxLines")]
	[TestCase("new Span().Style({|#0:AppStyles.MauiStyle|});", "Label", "Span", "MaxLines")]
	[TestCase("new Span().Style({|#0:AppStyles.ViewStyle|});", "View", "Span", "Margin")]
	[TestCase("new LinkSpan().Style({|#0:AppStyles.LabelStyle|});", "Label", "LinkSpan", "MaxLines")]
	[TestCase("new Span().Style({|#0:new Style<Label>((Label.TextColorProperty, Colors.Red), (Label.PaddingProperty, new Thickness(8)))|});", "Label", "Span", "Padding")]
	[TestCase("new Button().Text(\"a\").Style({|#0:AppStyles.LabelStyle|}).Height(40);", "Label", "Button", "MaxLines")]
	[TestCase("button.Style({|#0:AppStyles.HeadlineStyle|});", "Label", "Button", "MaxLines")]
	[TestCase("button.Style({|#0:AppStyles.ReadonlyStyle|});", "Label", "Button", "MaxLines")]
	[TestCase("button.Style({|#0:new Style<Label>(Label.MaxLinesProperty, 2)|});", "Label", "Button", "MaxLines")]
	[TestCase("new Editor().Style({|#0:AppStyles.PasswordStyle|});", "Entry", "Editor", "IsPassword")]
	[TestCase("new VerticalStackLayout().Style({|#0:AppStyles.GridStyle|});", "Grid", "VerticalStackLayout", "RowSpacing")]
	[TestCase("button.Style({|#0:AppStyles.StarStyle|});", "StarView", "Button", "Stars")]
	[TestCase("new RatingView<int>().Style({|#0:AppStyles.LabelStyle|});", "Label", "RatingView<int>", "TextColor")]
	public async Task Style_ThatSetsAPropertyTheControlLacks_IsReportedWithItsName(string call, string targetName, string controlName, string missingPropertyName)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Styles, Expect(targetName, controlName, missingPropertyName));
	}

	// Each of these works in apps with the Style methods of VisualElement that shipped before the rule
	[TestCase("button.Style(AppStyles.TextStyle);")]
	[TestCase("button.Style(new Style<Label>(Label.PaddingProperty, new Thickness(8)));")]
	[TestCase("new Editor().Style(AppStyles.EntryStyle);")]
	[TestCase("new VerticalStackLayout().Style(AppStyles.StackStyle);")]
	[TestCase("new ImageButton().Style(AppStyles.HelpStyle);")]
	[TestCase("new ContentPage().Style(AppStyles.LoginPageStyle);")]
	public async Task Style_WhosePropertiesTheControlHasToo_IsNotReported(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Styles);
	}

	// The type alone doesn't say that a style sets a property which a Button doesn't have
	[TestCase("button.Style(labelStyle);")]
	[TestCase("button.Style(AppStyles.Title);")]
	[TestCase("button.Style(CreateStyle(Label.MaxLinesProperty));")]
	public async Task Style_WhosePropertiesTheCodeDoesNotShow_IsNotReportedOnAControl(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Styles);
	}

	[TestCase("label.Style(AppStyles.LabelStyle);")]
	[TestCase("new Span().Style(AppStyles.SharedTextStyle); label.Style(AppStyles.SharedTextStyle); button.Style(AppStyles.SharedTextStyle);")]
	[TestCase("new LinkSpan().Style(new Style<Span>(Span.TextColorProperty, Colors.Red));")]
	[TestCase("new PrimaryButton().Style(AppStyles.ViewStyle);")]
	[TestCase("button.Style(new Style<PrimaryButton>(Button.TextColorProperty, Colors.Red));")]
	[TestCase("new Span().Style(new Style<LinkSpan>(Span.TextColorProperty, Colors.Red));")]
	[TestCase("view.Style(AppStyles.LabelStyle);")]
	[TestCase("((View)button).Style(AppStyles.LabelStyle);")]
	[TestCase("new RatingView<int>().Style(AppStyles.StarStyle);")]
	public async Task Style_ThatCanFit_IsNotReported(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Styles);
	}

	[TestCase("new Span().Style(null);")]
	[TestCase("new Span().Style(style);")]
	[TestCase("new Span().Style((Style)Resources[\"Title\"]);")]
	[TestCase("new Span().Style(AppStyles.ResourceStyle);")]
	[TestCase("new Span().Style(AppStyles.CurrentStyle);")]
	[TestCase("new Span().Style(AppStyles.MutableStyle);")]
	[TestCase("new Span().Style(AppStyles.ItselfStyle);")]
	[TestCase("new Span().Style(VirtualStyle);")]
	[TestCase("new Span().Style(AbstractStyle);")]
	[TestCase("new Span().Style(OverriddenStyle);")]
	[TestCase("Style hintStyle = new Style<Label>(); new Span().Style(hintStyle);")]
	public async Task Style_WhoseTargetTheCodeDoesNotProve_IsNotReported(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Styles);
	}

	[Test]
	public async Task Style_InTheObjectInitializer_IsNotReported()
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage("_ = new Span { Style = AppStyles.LabelStyle }; optionalSpan!.Style = AppStyles.LabelStyle;"), Styles);
	}

	[Test]
	public async Task Style_WithTheAppsOwnMethod_IsNotReported()
	{
		// Arrange
		const string source = Usings + """
			static class SpanHelpers
			{
				public static Span Style(this Span span, Style<Label> style) => span.Text("a");
				static Span title = new Span().Style(AppStyles.Title);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(source, Styles);
	}

	[Test]
	public async Task Style_PropertyOfTheAppsOwnClass_IsNotReported()
	{
		// Arrange
		const string source = Usings + """
			[assembly: GenerateMarkupExtensions(typeof(ButtonStyleBehavior))]

			public class ButtonStyleBehavior : Behavior<Button>
			{
				public Style? Style { get; set; }
			}

			class HomePage : ContentPage
			{
				static readonly Style<Button> primaryStyle = new(Button.TextColorProperty, Colors.Red);
				Behavior behavior = new ButtonStyleBehavior().Style(primaryStyle);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(source, typeof(GenerateMarkupExtensionsGenerator));
	}

	[Test]
	public async Task Style_OnATypeParameter_IsNotReported()
	{
		// Arrange
		const string source = Usings + """
			static class ButtonHelpers
			{
				static TView Emphasize<TView>(TView view, Style<Label> style) where TView : View => view.Style((Style)style);
				static TSpan EmphasizeSpan<TSpan>(TSpan span, Style<Label> style) where TSpan : Span => span.Style(style);
				static Span Style<T>(Style<T> style) where T : BindableObject => new Span().Style(style);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(source);
	}

	const string packageSource = Usings + """
		public static class PackageStyles
		{
			public static Style<Label> Title { get; } = new(Label.MaxLinesProperty, 2);
			public static Style TitleStyle { get; } = new Style<Label>(Label.MaxLinesProperty, 2);
		}
		""";

	[Test]
	public async Task Style_FromAPackage_IsReportedByItsTypeOnly()
	{
		// Arrange
		const string source = Usings + """
			class HomePage : ContentPage
			{
				Span title = new Span().Style({|#0:PackageStyles.Title|});
				Span untypedTitle = new Span().Style(PackageStyles.TitleStyle);
				Button button = new Button().Style(PackageStyles.Title);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(source, packageSource, "Package", Expect("Label", "Span"));
	}

	[Test]
	public async Task Style_FromAnotherProject_IsTheSameInTheEditorAsInABuild()
	{
		// Act & Assert
		await VerifyAnalyzerWithReferencedProjectAsync(Usings + "class HomePage : ContentPage { Span title = new Span().Style(PackageStyles.TitleStyle); Button button = new Button().Style(PackageStyles.TitleStyle); }", packageSource);
	}

	[Test]
	public async Task Style_TwoControlsWithOneName_AreReportedWithTheirNamespaces()
	{
		// Act & Assert
		await VerifyAnalyzerAsync(
			Usings + "namespace Company { class Label : ContentView; } class HomePage : ContentPage { View label = new Company.Label().Style({|#0:new Style<Label>(Label.MaxLinesProperty, 2)|}); }",
			Expect("Microsoft.Maui.Controls.Label", "Company.Label", "MaxLines"));
	}

	[Test]
	public async Task Style_ForAControlWhoseBaseTypeIsMissing_IsNotReported()
	{
		// Arrange
		var test = new Test
		{
			TestCode = Usings + "class BrokenLabel : MissingLabel; class HomePage : ContentPage { Span span = new Span().Style(new Style<BrokenLabel>()); }",
			CompilerDiagnostics = CompilerDiagnostics.None
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public async Task Message_InTurkish_KeepsTheLetterI() => await VerifyMessageWithTheLetterIAsync();

	[Test]
	[SetCulture("az-Latn-AZ")]
	[SetUICulture("az-Latn-AZ")]
	public async Task Message_InAzerbaijani_KeepsTheLetterI() => await VerifyMessageWithTheLetterIAsync();

	static async Task VerifyMessageWithTheLetterIAsync()
	{
		// Act & Assert
		await VerifyAnalyzerAsync(
			CreatePage("new Image().Style({|#0:new Style<ImageButton>(ImageButton.BorderWidthProperty, 2d)|});"),
			Styles,
			Expect("ImageButton", "Image", "BorderWidth").WithMessage("This style is for 'ImageButton' and sets 'BorderWidth', which 'Image' doesn't have. .NET MAUI ignores that setter or throws an exception. Use a 'Style<Image>'."));
	}
}