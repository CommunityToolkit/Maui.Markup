using System.Globalization;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class CultureTests
{
	// Names that casing and sorting treat differently in Turkish, and enough of them for the order to show
	static readonly string source = AppModeHost.App(
		$$"""
		public class IİiıBase<TItem> : ContentView
		{
			public float IndicatorWidth { get; set; }

			public bool isİnline { get; set; }

			public bool IsInline { get; set; }

			public bool ısInline { get; set; }

			public ICommand? İptalCommand { get; set; }

			public object? İptalCommandParameter { get; set; }

			public TItem? Item { get; set; }

			public static readonly BindableProperty TextProperty = null!;

			public static readonly BindableProperty IsOpaqueProperty = null!;

			public static readonly BindableProperty IndicatorColorProperty = null!;

			public string Text { get; set; } = "";

			public bool IsOpaque { get; set; }

			public Color? IndicatorColor { get; set; }
		}

		[GenerateMarkupExtensions]
		public class TITLE : IİiıBase<int>
		{
			public double I { get; set; }

			public double i { get; set; }

			public double İ { get; set; }

			public double ı { get; set; }
		}

		[GenerateMarkupExtensions]
		public class Title : ContentView
		{
			public int Width2 { get; set; }
		}

		public class {{new string('I', 210)}} { }

		[GenerateMarkupExtensions]
		public class Long : IİiıBase<{{new string('I', 210)}}> { }
		""");

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	[TestCase("sv-SE")]
	[TestCase("ar-SA")]
	public void EmittedText_IsTheSameInEveryCulture(string cultureName)
	{
		// Arrange
		var expected = GenerateIn(CultureInfo.InvariantCulture);

		// Act
		var actual = GenerateIn(CultureInfo.GetCultureInfo(cultureName));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.EqualTo(expected));
			Assert.That(expected, Does.Contain("IndicatorWidth = (float)indicatorWidth;"));
			Assert.That(expected, Does.Contain("\"IsOpaque\""));
			Assert.That(expected, Does.Contain(".IndicatorColorProperty, light, dark);"));
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	[TestCase("sv-SE")]
	[TestCase("ar-SA")]
	public void LibraryModeText_IsTheSameInEveryCulture(string cultureName)
	{
		// Arrange
		var expected = GenerateLibraryIn(CultureInfo.InvariantCulture);

		// Act
		var actual = GenerateLibraryIn(CultureInfo.GetCultureInfo(cultureName));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.EqualTo(expected));
			Assert.That(expected, Does.Contain("IndicatorWidth = (float)indicatorWidth;"));
			Assert.That(expected, Does.Contain("TIİiı"));
		}
	}

	static string GenerateIn(CultureInfo culture) => RunIn(culture, static () => AppModeHost.Generate(source));

	static string GenerateLibraryIn(CultureInfo culture) => RunIn(culture, static () => LibraryModeHost.Generate(
		LibraryModeHost.Source(
			"""
			public class IİiıBase : View
			{
				public float IndicatorWidth { get; set; }

				public bool isİnline { get; set; }

				public bool IsInline { get; set; }

				public bool ısInline { get; set; }

				public ICommand? İptalCommand { get; set; }

				public object? İptalCommandParameter { get; set; }
			}
			""",
			"""
			[assembly: GenerateMarkupExtensions(typeof(IİiıBase))]
			"""),
		LibraryModeHost.Documentation(("P:Demo.IİiıBase.IndicatorWidth", "Gets or sets the WIDTH of the indicator."))));

	static string RunIn(CultureInfo culture, Func<string> generate)
	{
		var (originalCulture, originalUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		try
		{
			CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;

			return generate();
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (originalCulture, originalUICulture);
		}
	}
}