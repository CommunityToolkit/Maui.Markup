using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class LightDarkMethodTests
{
	// A Color and a Brush property that get a (light, dark) method, and properties that only the one-value method can set
	const string badge =
		"""
		public class Badge : View
		{
			public static readonly BindableProperty AccentColorProperty = BindableProperty.Create(nameof(AccentColor), typeof(Microsoft.Maui.Graphics.Color), typeof(Badge));
			public static readonly BindableProperty FillProperty = BindableProperty.Create(nameof(Fill), typeof(Brush), typeof(Badge));
			public static readonly BindableProperty CountProperty = BindableProperty.Create(nameof(Count), typeof(int), typeof(Badge), 0);

			public Microsoft.Maui.Graphics.Color? AccentColor { get => (Microsoft.Maui.Graphics.Color?)GetValue(AccentColorProperty); set => SetValue(AccentColorProperty, value); }

			public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }

			public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }

			public Microsoft.Maui.Graphics.Color? ColorWithoutBindableProperty { get; set; }
		}
		""";

	const string obsoleteBadge =
		"""
		public class Badge : View
		{
			[Obsolete("Use a brush.")]
			public static readonly BindableProperty OldColorProperty = BindableProperty.Create("OldColor", typeof(Microsoft.Maui.Graphics.Color), typeof(Badge));

			[Obsolete("Use a brush.")]
			public Microsoft.Maui.Graphics.Color? OldColor { get => (Microsoft.Maui.Graphics.Color?)GetValue(OldColorProperty); set => SetValue(OldColorProperty, value); }
		}
		""";

	// Markup's hand-written setter, which the library-mode tests don't compile
	const string handWrittenTextColor =
		"""

		namespace CommunityToolkit.Maui.Markup
		{
			public static class ElementExtensions
			{
				public static TBindable TextColor<TBindable>(this TBindable element, Microsoft.Maui.Graphics.Color? textColor) where TBindable : BindableObject, ITextStyle => element;
			}
		}
		""";

	[Test]
	public void LibraryMode_ColorAndBrushProperties_GetALightDarkMethod()
	{
		// Arrange
		var source = LibraryModeHost.Source(badge, "[assembly: GenerateMarkupExtensions(typeof(Badge))]");

		// Act & Assert
		Snapshot.AssertMatches("LibraryMode/ColorAndBrushProperties_GetALightDarkMethod.txt", LibraryModeHost.Generate(source));
	}

	[TestCase("[assembly: MarkupSetter(typeof(Label), nameof(Label.TextColor))]")]
	[TestCase("[assembly: GenerateMarkupExtensions(typeof(Label))]")]
	[TestCase("[assembly: MarkupSetter(typeof(Label), nameof(Label.TextColor))]\n[assembly: GenerateMarkupExtensions(typeof(Label))]")]
	[TestCase("[assembly: MarkupSetter(typeof(Grid), nameof(Grid.RowSpacing))]")]
	public void LibraryMode_PropertyWithSeveralSources_GetsOneLightDarkMethod(string rows)
	{
		// Arrange
		var source = LibraryModeHost.Source("", rows) + handWrittenTextColor;

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		Assert.That(Regex.Count(generated, Regex.Escape("TextColor<TLabel>(this TLabel label, global::Microsoft.Maui.Graphics.Color? light, global::Microsoft.Maui.Graphics.Color? dark)")), Is.EqualTo(1));
	}

	[Test]
	public void LibraryMode_RowWithShippedNames_LightDarkMethodHasThem()
	{
		// Arrange
		var source = LibraryModeHost.Source(badge, """
			[assembly: GenerateMarkupExtensions(typeof(Badge))]
			[assembly: MarkupSetter(typeof(Badge), nameof(Badge.AccentColor), MethodName = "Accent", ReceiverName = "element", ParameterName = "color")]
			""");

		// Act & Assert
		LibraryModeHost.AssertCalls(source, "BadgeExtensions.Accent(element: new Badge(), light: null, dark: null)", "new Badge().Accent(color: null)");
	}

	// AppThemeBinding never updates a type that isn't an Element, so its method would keep the old color
	[Test]
	public void LibraryMode_SearchHandler_GetsNoLightDarkMethod()
	{
		// Arrange
		var source = LibraryModeHost.Source("", "[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.PlaceholderColor))]");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain("PlaceholderColor<TSearchHandler>("));
			Assert.That(generated, Does.Not.Contain("SetAppTheme"));
		}
	}

	[Test]
	public void LibraryMode_SkippedProperty_GetsNoLightDarkMethod()
	{
		// Arrange
		var source = LibraryModeHost.Source(badge, "[assembly: GenerateMarkupExtensions(typeof(Badge))]\n[assembly: MarkupSkip(typeof(Badge), nameof(Badge.AccentColor))]");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Not.Contain("AccentColor"));
			Assert.That(generated, Does.Contain("Badge.FillProperty, light, dark);"));
		}
	}

	// GradientStop.Color, for example: null crashes MAUI, so its hand-written setter forbids it
	[Test]
	public void LibraryMode_HandWrittenSetterForbidsNull_LightDarkMethodForbidsItToo()
	{
		// Arrange
		var source = LibraryModeHost.Source("", "[assembly: GenerateMarkupExtensions(typeof(Label))]") + handWrittenTextColor.Replace("Color? textColor", "Color textColor", StringComparison.Ordinal);

		// Act
		var warnings = LibraryModeHost.CompileCalls(source, "new Label().TextColor(light: Microsoft.Maui.Graphics.Colors.Black, dark: null)", "new Label().TextColor(null)");

		// Assert
		Assert.That(warnings.Select(static warning => warning.Id), Is.EqualTo(new[] { "CS8625", "CS8625" }));
	}

	// MAUI declares TitleBar.ForegroundColor as never null, but null clears it, so its hand-written setter takes null
	[Test]
	public void LibraryMode_HandWrittenSetterTakesNull_LightDarkMethodTakesItToo()
	{
		// Arrange
		const string handWrittenForegroundColor =
			"""

			namespace CommunityToolkit.Maui.Markup
			{
				public static partial class TitleBarExtensions
				{
					public static TTitleBar ForegroundColor<TTitleBar>(this TTitleBar titleBar, Microsoft.Maui.Graphics.Color? foregroundColor) where TTitleBar : TitleBar => titleBar;
				}
			}
			""";
		var source = LibraryModeHost.Source("", "[assembly: GenerateMarkupExtensions(typeof(TitleBar))]") + handWrittenForegroundColor;

		// Act & Assert
		LibraryModeHost.AssertCalls(source, "new TitleBar().ForegroundColor(null).ForegroundColor(light: null, dark: Microsoft.Maui.Graphics.Colors.White)");
	}

	[Test]
	public void LibraryMode_SkippedPropertyWithHandWrittenSetter_GetsNoLightDarkMethod()
	{
		// Arrange
		var source = LibraryModeHost.Source("", "[assembly: GenerateMarkupExtensions(typeof(Label))]\n[assembly: MarkupSkip(typeof(Label), nameof(Label.TextColor))]") + handWrittenTextColor;

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		Assert.That(generated, Does.Not.Contain("Label.TextColorProperty"));
	}

	[Test]
	public void LibraryMode_ObsoletePropertyWithAnObsoletionRow_LightDarkMethodIsObsoleteToo()
	{
		// Arrange
		var source = LibraryModeHost.Source(obsoleteBadge, "[assembly: GenerateMarkupExtensions(typeof(Badge))]\n[assembly: MarkupObsoletion(typeof(Badge), \"TEST0001\")]");

		// Act
		var diagnostics = LibraryModeHost.CompileCalls(source, "new Badge().OldColor(null)", "new Badge().OldColor(light: null, dark: null)");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(diagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { "TEST0001", "TEST0001" }));
			Assert.That(() => LibraryModeHost.Generate(source), Throws.Nothing);
		}
	}

	[Test]
	public void LibraryMode_ObsoletePropertyWithoutAnObsoletionRow_ReportsOneError()
	{
		// Arrange
		var source = LibraryModeHost.Source(obsoleteBadge, "[assembly: GenerateMarkupExtensions(typeof(Badge))]");

		// Act
		var (_, result) = LibraryModeHost.Run(source);

		// Assert
		Assert.That(result.Diagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { MarkupDiagnosticIds.InvalidLibrarySetup }));
	}

	[Test]
	public void AppMode_ColorAndBrushProperties_GetALightDarkMethod()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions]\n" + badge);

		// Act & Assert
		Snapshot.AssertMatches("AppMode/ColorAndBrushProperties_GetALightDarkMethod.txt", AppModeHost.Generate(source));
		AppModeHost.AssertCalls(source + "public class MyBadge : Badge { }",
			("new Badge().AccentColor(Colors.Red)", "Demo_Badge_MarkupExtensions"),
			("new Badge().AccentColor(light: Colors.Black, dark: null)", "Demo_Badge_MarkupExtensions"),
			("new MyBadge().AccentColor(Colors.Black, Colors.White)", "Demo_Badge_MarkupExtensions"),
			("new Badge().Fill(light: Colors.White, dark: Brush.Black)", "Demo_Badge_MarkupExtensions"),
			("new Badge().ColorWithoutBindableProperty(Colors.Red)", "Demo_Badge_MarkupExtensions"),
			("new Badge().ColorWithoutBindableProperty(Colors.Black, Colors.White)", null),
			("new Badge().Count(1, 2)", null));
	}

	// Markup's TextColor(color) takes every ITextStyle, but its TextColor(light, dark) methods take only MAUI's controls
	[Test]
	public void AppMode_PropertyThatMarkupsOwnSetterCovers_GetsALightDarkMethod()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Avatar : ContentView, ITextStyle
			{
				public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(Avatar));

				public Color TextColor { get => (Color)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }

				public Microsoft.Maui.Font Font => default;

				public double CharacterSpacing => 0;
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Avatar().TextColor(Colors.Red)", "ElementExtensions"),
			("new Avatar().TextColor(light: Colors.Black, dark: Colors.White)", "Demo_Avatar_MarkupExtensions"));
		Assert.That(AppModeHost.Diagnose(AppModeHost.Compile(source)), Is.Empty);
	}

	[Test]
	public void AppMode_ControlHidesTheProperty_UsesItsOwnBindableProperty()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class ButtonBase : View
			{
				public static readonly BindableProperty RippleColorProperty = BindableProperty.Create(nameof(RippleColor), typeof(Color), typeof(ButtonBase));

				public Color? RippleColor { get => (Color?)GetValue(RippleColorProperty); set => SetValue(RippleColorProperty, value); }
			}

			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase
			{
				public static new readonly BindableProperty RippleColorProperty = BindableProperty.Create(nameof(RippleColor), typeof(Color), typeof(SfButton));

				public new Color? RippleColor { get => (Color?)GetValue(RippleColorProperty); set => SetValue(RippleColorProperty, value); }
			}
			""");

		// Act & Assert
		Snapshot.AssertMatches("AppMode/ControlHidesTheProperty_UsesItsOwnBindableProperty.txt", AppModeHost.Generate(source));
	}

	// The base type's method would set a color that the control hides behind its brush
	[Test]
	public void AppMode_ControlHidesTheColorWithABrush_OnlyTheBrushGetsALightDarkMethod()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class ButtonBase : View
			{
				public static readonly BindableProperty RippleProperty = BindableProperty.Create(nameof(Ripple), typeof(Color), typeof(ButtonBase));

				public Color? Ripple { get => (Color?)GetValue(RippleProperty); set => SetValue(RippleProperty, value); }
			}

			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase
			{
				public static new readonly BindableProperty RippleProperty = BindableProperty.Create(nameof(Ripple), typeof(Brush), typeof(SfButton));

				public new Brush? Ripple { get => (Brush?)GetValue(RippleProperty); set => SetValue(RippleProperty, value); }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new SfButton().Ripple(light: Colors.Black, dark: Colors.White)", "Demo_SfButton_MarkupExtensions"),
			("new ButtonBase().Ripple(light: Colors.Black, dark: Colors.White)", null));
	}

	[Test]
	public void AppMode_PropertyWithAnOSVersionLimit_LightDarkMethodHasItToo()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class GlassCard : View
			{
				public static readonly BindableProperty TintColorProperty = BindableProperty.Create(nameof(TintColor), typeof(Color), typeof(GlassCard));

				[System.Runtime.Versioning.SupportedOSPlatform("ios26.0")]
				public Color? TintColor { get => (Color?)GetValue(TintColorProperty); set => SetValue(TintColorProperty, value); }
			}
			""");

		// Act
		var generated = AppModeHost.Generate(source);

		// Assert
		Assert.That(Regex.Count(generated, Regex.Escape("SupportedOSPlatformAttribute(\"ios26.0\")")), Is.EqualTo(2));
	}

	[Test]
	public void AppMode_GenericBaseControl_UsesTheBindablePropertyOfTheClosedType()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class DataGridBase<TRow> : View
			{
				public static readonly BindableProperty HeaderColorProperty = BindableProperty.Create(nameof(HeaderColor), typeof(Color), typeof(DataGridBase<TRow>));

				public Color? HeaderColor { get => (Color?)GetValue(HeaderColorProperty); set => SetValue(HeaderColorProperty, value); }
			}

			[GenerateMarkupExtensions]
			public class OrderGrid : DataGridBase<string> { }
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source, ("new OrderGrid().HeaderColor(light: Colors.Black, dark: Colors.White)", "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions"));
		Assert.That(AppModeHost.Generate(source), Does.Contain("global::Demo.DataGridBase<string>.HeaderColorProperty, light, dark);"));
	}

	[Test]
	public void AppMode_ControlNamedLight_GetsAnotherReceiverName()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Light : View
			{
				public static readonly BindableProperty GlowColorProperty = BindableProperty.Create(nameof(GlowColor), typeof(Color), typeof(Light));

				public Color? GlowColor { get => (Color?)GetValue(GlowColorProperty); set => SetValue(GlowColorProperty, value); }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source, ("new Light().GlowColor(light: Colors.Black, dark: Colors.White)", "Demo_Light_MarkupExtensions"));
	}

	// CommunityToolkit.Maui's generator writes the BindableProperty, and generators don't see each other's output
	[Test]
	public void AppMode_BindablePropertyFromAnotherGenerator_GetsALightDarkMethod()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public partial class Ribbon : View
			{
				[CommunityToolkit.Maui.BindableProperty]
				public partial Color? EdgeColor { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source, new EdgeColorPropertyGenerator().AsSourceGenerator(),
			("new Ribbon().EdgeColor(Colors.Red)", "Demo_Ribbon_MarkupExtensions"),
			("new Ribbon().EdgeColor(light: Colors.Black, dark: Colors.White)", "Demo_Ribbon_MarkupExtensions"));
	}

	// Stands for CommunityToolkit.Maui's generator, without post-initialization output, because other generators can see that
	sealed class EdgeColorPropertyGenerator : IIncrementalGenerator
	{
		public void Initialize(IncrementalGeneratorInitializationContext context) => context.RegisterSourceOutput(context.CompilationProvider, static (output, _) => output.AddSource("Ribbon.g.cs",
			"""
			#nullable enable
			namespace Demo;

			partial class Ribbon
			{
				public static readonly global::Microsoft.Maui.Controls.BindableProperty EdgeColorProperty = global::Microsoft.Maui.Controls.BindableProperty.Create("EdgeColor", typeof(global::Microsoft.Maui.Graphics.Color), typeof(Ribbon));

				public partial global::Microsoft.Maui.Graphics.Color? EdgeColor { get => (global::Microsoft.Maui.Graphics.Color?)GetValue(EdgeColorProperty); set => SetValue(EdgeColorProperty, value); }
			}
			"""));
	}
}