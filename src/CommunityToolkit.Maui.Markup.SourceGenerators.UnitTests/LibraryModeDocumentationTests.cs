using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class LibraryModeDocumentationTests
{
	const string target = "<see cref=\"global::Demo.Gauge.Level\"/>";

	const string classSummary = "/// <summary>Markup methods for <see cref=\"global::Demo.Gauge\"/>.</summary>";

	const string control =
		"""
		public class Gauge : View
		{
			public int Level { get; set; }
		}
		""";

	[Test]
	public void GetsOrSets_BecomesSets()
	{
		// Act
		var summary = GetSummary("Gets or sets the level.");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}: the level."));
	}

	[Test]
	public void GetOrSet_BecomesSets()
	{
		// Act
		var summary = GetSummary("Gets or set the level.");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}: the level."));
	}

	[Test]
	public void OtherSummary_FollowsAsItsOwnSentence()
	{
		// Act
		var summary = GetSummary("\n    Specifies the level,\n    in <see cref=\"T:System.Int32\" /> steps.\n  ");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}. Specifies the level, in <see cref=\"T:System.Int32\" /> steps."));
	}

	[Test]
	public void NoSummary_UsesTheTemplate()
	{
		// Act
		var summary = GetSummary(null);

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}."));
	}

	[Test]
	public void BindablePropertySentence_IsRemoved()
	{
		// Act
		var summary = GetSummary("Gets or sets the level. This is a bindable property.");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}: the level."));
	}

	[Test]
	public void RowDescription_ReplacesThePropertySummary()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			control,
			"""[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level), Description = "Gets or sets how full the gauge is.")]""");
		var documentation = LibraryModeHost.Documentation(("P:Demo.Gauge.Level", "Gets or sets a misleading level."));

		// Act
		var generated = LibraryModeHost.Generate(source, documentation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain($"\t/// <summary>Sets {target}: how full the gauge is.</summary>\n"));
			Assert.That(generated, Does.Not.Contain("misleading"));
		}
	}

	[Test]
	public void ClassWithoutAHandWrittenPart_GetsASummary()
	{
		// Arrange
		var source = LibraryModeHost.Source(control, "[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		Assert.That(generated, Does.Contain(classSummary));
	}

	[Test]
	public void ClassWithAHandWrittenPart_GetsNoSecondSummary()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			control,
			"""
			[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]

			namespace CommunityToolkit.Maui.Markup
			{
				/// <summary>Hand-written Markup methods.</summary>
				public static partial class GaugeExtensions;
			}
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain(" Level<TGauge>("));
			Assert.That(generated, Does.Not.Contain(classSummary));
		}
	}

	// The summary of the method that is generated for a property with this summary
	static string GetSummary(string? propertySummary)
	{
		var source = LibraryModeHost.Source(control, "[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]");
		var documentation = propertySummary is null ? LibraryModeHost.EmptyDocumentation : LibraryModeHost.Documentation(("P:Demo.Gauge.Level", propertySummary));

		var line = LibraryModeHost.Generate(source, documentation).Split('\n').Single(static line => line.StartsWith("\t/// <summary>", StringComparison.Ordinal));

		return line["\t/// <summary>".Length..^"</summary>".Length];
	}
}