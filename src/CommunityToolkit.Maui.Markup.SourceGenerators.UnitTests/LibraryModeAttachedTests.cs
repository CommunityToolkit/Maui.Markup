using System.Globalization;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// The MarkupAttached rows: methods that call the owner's Set<Name> method
[TestFixture]
class LibraryModeAttachedTests
{
	const string owners =
		"""
		public static class Glow
		{
			public static readonly BindableProperty StrengthProperty = BindableProperty.CreateAttached("Strength", typeof(float), typeof(Glow), 0f);

			public static void SetStrength(BindableObject target, float value) => target.SetValue(StrengthProperty, value);

			public static readonly BindableProperty IsOnProperty = BindableProperty.CreateAttached("IsOn", typeof(bool), typeof(Glow), false);

			public static void SetIsOn(BindableObject target, bool value) => target.SetValue(IsOnProperty, value);

		#nullable disable
			public static readonly BindableProperty CaptionProperty = BindableProperty.CreateAttached("Caption", typeof(string), typeof(Glow), null);

			public static void SetCaption(BindableObject target, string value) => target.SetValue(CaptionProperty, value);
		#nullable restore

			public static readonly BindableProperty HintProperty = BindableProperty.CreateAttached("Hint", typeof(string), typeof(Glow), "");

			public static void SetHint(BindableObject target, [System.Diagnostics.CodeAnalysis.AllowNull] string value) => target.SetValue(HintProperty, value);

			public static readonly BindableProperty NameProperty = BindableProperty.CreateAttached("Name", typeof(string), typeof(Glow), "");

			public static void SetName(BindableObject target, string value) => target.SetValue(NameProperty, value);

			[System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
			public static readonly BindableProperty HapticProperty = BindableProperty.CreateAttached("Haptic", typeof(int), typeof(Glow), 0);

			public static void SetHaptic(BindableObject target, int value) => target.SetValue(HapticProperty, value);

			[Obsolete("Glow.Old goes away")]
			public static readonly BindableProperty OldProperty = BindableProperty.CreateAttached("Old", typeof(int), typeof(Glow), 0);

			public static void SetOld(BindableObject target, int value) { }

			public static readonly BindableProperty ReadOnlyProperty = BindableProperty.CreateAttached("ReadOnly", typeof(int), typeof(Glow), 0);

			public static readonly string TextProperty = "";

			public static void SetText(BindableObject target, string value) { }

			public static readonly BindableProperty Radius = BindableProperty.CreateAttached("Radius", typeof(int), typeof(Glow), 0);

			public static void SetRadius(BindableObject target, int value) { }

			public static readonly BindableProperty SpeedProperty = BindableProperty.CreateAttached("Speed", typeof(int), typeof(Glow), 0);

			[Obsolete("Glow.SetSpeed goes away")]
			public static void SetSpeed(BindableObject target, int value) { }

			public static readonly BindableProperty VibrationProperty = BindableProperty.CreateAttached("Vibration", typeof(int), typeof(Glow), 0);

			[System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
			public static void SetVibration(BindableObject target, int value) { }
		}

		[Obsolete("OldGlow goes away")]
		public static class OldGlow
		{
			public static readonly BindableProperty StrengthProperty = BindableProperty.CreateAttached("Strength", typeof(int), typeof(OldGlow), 0);

			public static void SetStrength(BindableObject target, int value) { }
		}

		[Obsolete("OldView goes away")]
		public class OldView : View { }

		public class GenericGlow<T>
		{
			public static readonly BindableProperty StrengthProperty = BindableProperty.CreateAttached("Strength", typeof(int), typeof(View), 0);

			public static void SetStrength(BindableObject target, int value) { }
		}

		public class GenericView<T> : View { }

		public sealed class SealedView : View { }

		public class Gauge : View
		{
			public int Level { get; set; }

			public static readonly BindableProperty MarkProperty = BindableProperty.CreateAttached("Mark", typeof(int), typeof(Gauge), 0);

			public static void SetMark(BindableObject target, int value) => target.SetValue(MarkProperty, value);
		}
		""";

	[Test]
	public void AttachedRows_EmitMethodsThatCallTheSetMethods()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			owners,
			"""
			[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TitleColorProperty), typeof(Page))]
			[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.HasBackButtonProperty), typeof(Page))]
			[assembly: MarkupAttached(typeof(ToolTipProperties), nameof(ToolTipProperties.TextProperty), typeof(VisualElement), MethodName = "ToolTip")]
			[assembly: MarkupAttached(typeof(Glow), nameof(Glow.StrengthProperty), typeof(View))]
			[assembly: MarkupAttached(typeof(Glow), nameof(Glow.IsOnProperty), typeof(View))]
			[assembly: MarkupAttached(typeof(Glow), nameof(Glow.CaptionProperty), typeof(SealedView))]
			[assembly: MarkupAttached(typeof(Glow), nameof(Glow.HintProperty), typeof(View), ReceiverName = "target", ParameterName = "hintText", Description = "Gets or sets the hint.")]
			[assembly: MarkupAttached(typeof(Glow), nameof(Glow.NameProperty), typeof(View))]
			[assembly: MarkupAttached(typeof(Glow), nameof(Glow.HapticProperty), typeof(View))]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		Snapshot.AssertMatches("LibraryMode/AttachedRows_EmitMethodsThatCallTheSetMethods.txt", generated);
		LibraryModeHost.AssertCalls(source,
			"new ContentPage().ShellTitleColor(null).NavigationPageHasBackButton(false)",
			"new Label().ToolTip(1).GlowStrength(1.5).GlowIsOn(true).GlowHint(null).GlowName(\"a\")",
			"new SealedView().GlowCaption(null)");
	}

	[Test]
	public void AttachedColorAndBrush_OnAnElement_AlsoEmitALightDarkMethod()
	{
		// Arrange
		const string marker =
			"""
			public static class Marker
			{
				public static readonly BindableProperty InkProperty = BindableProperty.CreateAttached("Ink", typeof(Microsoft.Maui.Graphics.Color), typeof(Marker), null);

				public static void SetInk(BindableObject target, Microsoft.Maui.Graphics.Color? value) => target.SetValue(InkProperty, value);

				public static readonly BindableProperty PaperProperty = BindableProperty.CreateAttached("Paper", typeof(Brush), typeof(Marker), Brush.White);

				public static void SetPaper(BindableObject target, Brush value) => target.SetValue(PaperProperty, value);

				public static readonly BindableProperty WidthProperty = BindableProperty.CreateAttached("Width", typeof(int), typeof(Marker), 0);

				public static void SetWidth(BindableObject target, int value) => target.SetValue(WidthProperty, value);
			}
			""";
		var source = LibraryModeHost.Source(
			marker,
			"""
			[assembly: MarkupAttached(typeof(Marker), nameof(Marker.InkProperty), typeof(Element))]
			[assembly: MarkupAttached(typeof(Marker), nameof(Marker.PaperProperty), typeof(View))]
			[assembly: MarkupAttached(typeof(Marker), nameof(Marker.WidthProperty), typeof(View))]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain("MarkerInk<TElement>(this TElement element, global::Microsoft.Maui.Graphics.Color? light, global::Microsoft.Maui.Graphics.Color? dark)"));
			Assert.That(generated, Does.Contain("MarkerPaper<TView>(this TView view, global::Microsoft.Maui.Controls.Brush light, global::Microsoft.Maui.Controls.Brush dark)"));
			Assert.That(generated, Does.Contain("Marker.InkProperty\"/> to <paramref name=\"light\"/>"));
			Assert.That(generated, Does.Not.Contain("int light"));
			LibraryModeHost.AssertCalls(source,
				"new Label().MarkerInk(light: Microsoft.Maui.Graphics.Colors.Black, dark: null).MarkerPaper(light: Brush.White, dark: Brush.Black)");
		}
	}

	// .NET MAUI tells only an Element that the theme changed
	[Test]
	public void AttachedColor_OnABindableObject_EmitsNoLightDarkMethod()
	{
		// Arrange
		var source = LibraryModeHost.Source("", """[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TitleColorProperty), typeof(BindableObject))]""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain("ShellTitleColor<TBindableObject>"));
			Assert.That(generated, Does.Not.Contain("dark"));
		}
	}

	[Test]
	public void AttachedTemplate_AlsoEmitsAMethodThatTakesItsLambda()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public static class Cards
			{
				public static readonly BindableProperty FrontProperty = BindableProperty.CreateAttached("Front", typeof(DataTemplate), typeof(Cards), null);

				public static void SetFront(BindableObject target, DataTemplate? value) => target.SetValue(FrontProperty, value);
			}
			""",
			"""[assembly: MarkupAttached(typeof(Cards), nameof(Cards.FrontProperty), typeof(View))]""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain("Cards.SetFront(view, new global::Microsoft.Maui.Controls.DataTemplate(loadTemplate));"));
			LibraryModeHost.AssertCalls(source, "new Label().CardsFront(() => new Label()).CardsFront(new DataTemplate()).CardsFront(null)");
		}
	}

	[Test]
	public void AttachedAndWholeType_ShareOneClass()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			owners,
			"""
			[assembly: GenerateMarkupExtensions(typeof(Gauge))]
			[assembly: MarkupAttached(typeof(Gauge), nameof(Gauge.MarkProperty), typeof(View))]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated.Split("static partial class GaugeExtensions"), Has.Length.EqualTo(2));
			LibraryModeHost.AssertCalls(source, "new Gauge().Level(1).GaugeMark(2)");
		}
	}

	[Test]
	public void ObsoleteAttachedProperty_WithAnObsoletionRow_IsEmittedAsObsolete()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			owners,
			"""
			[assembly: MarkupAttached(typeof(Glow), "OldProperty", typeof(View))]
			[assembly: MarkupObsoletion(typeof(Glow), "DEMO001", PropertyName = "Old")]
			""");

		// Act
		var (output, result) = LibraryModeHost.Run(source);
		var generated = result.GeneratedSources.Single().SourceText.ToString();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(generated, Does.Contain("DiagnosticId = \"DEMO001\""));
			Assert.That(generated, Does.Contain("#pragma warning disable CS0618"));
		}
	}

	[Test]
	public void ObsoleteOwner_WithAnObsoletionRowForTheType_IsEmittedAsObsolete()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			owners,
			"""
			[assembly: MarkupAttached(typeof(OldGlow), "StrengthProperty", typeof(View))]
			[assembly: MarkupObsoletion(typeof(OldGlow), "DEMO002")]
			""");

		// Act
		var (output, result) = LibraryModeHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(result.GeneratedSources.Single().SourceText.ToString(), Does.Contain("DiagnosticId = \"DEMO002\""));
		}
	}

	[Test]
	public void PlatformLimitOfTheSetMethod_IsCopied()
	{
		// Arrange
		var source = LibraryModeHost.Source(owners, """[assembly: MarkupAttached(typeof(Glow), nameof(Glow.VibrationProperty), typeof(View))]""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		Assert.That(generated, Does.Contain("SupportedOSPlatformAttribute(\"android33.0\")"));
	}

	[TestCase("""typeof(Glow), "MissingProperty", typeof(View)""", "Demo.Glow.MissingProperty", "no public static BindableProperty field")]
	[TestCase("""typeof(Glow), "TextProperty", typeof(View)""", "Demo.Glow.TextProperty", "no public static BindableProperty field")]
	[TestCase("""typeof(Glow), "ReadOnlyProperty", typeof(View)""", "Demo.Glow.ReadOnlyProperty", "no public static SetReadOnly(target, value) method")]
	[TestCase("""typeof(Shell), nameof(Shell.TitleColorProperty), typeof(string)""", "Microsoft.Maui.Controls.Shell.TitleColorProperty", "string can't be passed to SetTitleColor")]
	[TestCase("""typeof(Glow), nameof(Glow.StrengthProperty), typeof(Label), MethodName = nameof(Label.Opacity)""", "Demo.Glow.StrengthProperty", "has a property named Opacity")]
	[TestCase("""typeof(Glow), nameof(Glow.StrengthProperty), typeof(VisualElement), MethodName = nameof(VisualElement.Opacity)""", "Demo.Glow.StrengthProperty", "has a property named Opacity")]
	[TestCase("""typeof(Glow), "OldProperty", typeof(View)""", "Demo.Glow.OldProperty", "made it obsolete")]
	[TestCase("""typeof(Glow), nameof(Glow.SpeedProperty), typeof(View)""", "Demo.Glow.SpeedProperty", "made it obsolete")]
	[TestCase("""typeof(OldGlow), "StrengthProperty", typeof(View)""", "Demo.OldGlow.StrengthProperty", "made it obsolete")]
	[TestCase("""typeof(Glow), nameof(Glow.StrengthProperty), typeof(OldView)""", "Demo.Glow.StrengthProperty", "made it obsolete")]
	[TestCase("""typeof(Glow), nameof(Glow.Radius), typeof(View)""", "Demo.Glow.Radius", "ends in 'Property'")]
	[TestCase("""typeof(GenericGlow<>), "StrengthProperty", typeof(View)""", "Demo.GenericGlow", "open generic type")]
	[TestCase("""typeof(Glow), nameof(Glow.StrengthProperty), typeof(GenericView<>)""", "Demo.Glow.StrengthProperty", "open generic type")]
	public void WrongRow_ReportsAnError(string row, string member, string reason)
	{
		// Act
		var (_, result) = LibraryModeHost.Run(LibraryModeHost.Source(owners, $"[assembly: MarkupAttached({row})]"));

		// Assert
		Assert.That(result.Diagnostics, Has.Length.EqualTo(1));

		using (Assert.EnterMultipleScope())
		{
			var message = result.Diagnostics[0].GetMessage(CultureInfo.InvariantCulture);
			Assert.That(result.Diagnostics[0].Id, Is.EqualTo(MarkupDiagnosticIds.InvalidLibrarySetup));
			Assert.That(message, Does.StartWith(member));
			Assert.That(message, Does.Contain(reason));
			Assert.That(result.GeneratedSources, Is.Empty);
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public void AttachedRowText_IsTheSameInEveryCulture(string cultureName)
	{
		// Arrange
		var source = LibraryModeHost.Source(
			owners,
			"""[assembly: MarkupAttached(typeof(Glow), nameof(Glow.IsOnProperty), typeof(View))]""");
		var (originalCulture, originalUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
		var expected = LibraryModeHost.Generate(source);

		try
		{
			CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

			// Act
			var actual = LibraryModeHost.Generate(source);

			// Assert
			using (Assert.EnterMultipleScope())
			{
				Assert.That(actual, Is.EqualTo(expected));
				Assert.That(expected, Does.Contain("bool isOn"));
				Assert.That(expected, Does.Contain("where TView"));
			}
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (originalCulture, originalUICulture);
		}
	}
}