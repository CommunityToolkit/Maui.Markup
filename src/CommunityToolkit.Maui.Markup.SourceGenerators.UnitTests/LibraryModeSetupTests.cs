using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class LibraryModeSetupTests
{
	const string controls =
		"""
		public class Gauge : View
		{
			public int Level { get; set; }

			public int Peak { get; }

			public Action? Draw { get; set; }
		}

		public class Meter : Gauge { }

		public class Chart<TItem> : View
		{
			public TItem? Item { get; set; }
		}
		""";

	[Test]
	public void UnknownProperty_ReportsAnError()
	{
		// Act & Assert
		AssertRowError("""[assembly: MarkupSetter(typeof(Gauge), "Missing")]""", "Demo.Gauge.Missing", "has no such property");
	}

	[Test]
	public void InheritedProperty_ReportsAnError()
	{
		// Act & Assert
		AssertRowError("[assembly: MarkupSetter(typeof(Meter), nameof(Meter.Level))]", "Demo.Meter.Level", "declared on Demo.Gauge");
	}

	[Test]
	public void ReadOnlyProperty_ReportsAnError()
	{
		// Act & Assert
		AssertRowError("[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Peak))]", "Demo.Gauge.Peak", "no public setter");
	}

	[Test]
	public void DelegateProperty_ReportsAnError()
	{
		// Act & Assert
		AssertRowError("[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Draw))]", "Demo.Gauge.Draw", "no public setter");
	}

	[Test]
	public void OpenGenericType_ReportsAnError()
	{
		// Act & Assert
		AssertRowError("""[assembly: MarkupSetter(typeof(Chart<>), "Item")]""", "Demo.Chart<>.Item", "open generic type");
	}

	[Test]
	public void MissingDocumentationFile_ReportsAnError()
	{
		// Arrange
		var source = LibraryModeHost.Source(controls, "[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]");

		// Act
		var (_, result) = LibraryModeHost.Run(source, documentation: null);

		// Assert
		AssertError(result, "Microsoft.Maui.Controls.xml isn't in AdditionalFiles");
	}

	[Test]
	public void MissingShippedApiFile_ReportsAnError()
	{
		// Arrange
		var source = LibraryModeHost.Source(controls, "[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]");

		// Act
		var (_, result) = LibraryModeHost.Run(source, shippedApi: null);

		// Assert
		AssertError(result, "PublicAPI.Shipped.txt isn't in AdditionalFiles");
	}

	[Test]
	public void NoRows_ReportsNothingWithoutTheFiles()
	{
		// Act
		var (_, result) = LibraryModeHost.Run(LibraryModeHost.Source(controls), documentation: null, shippedApi: null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(result.GeneratedSources, Is.Empty);
		}
	}

	// The error names the row and the reason, and points at the row
	static void AssertRowError(string row, string member, string reason)
	{
		// Act
		var (_, result) = LibraryModeHost.Run(LibraryModeHost.Source(controls, row));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AssertError(result, reason);
			Assert.That(result.Diagnostics.Single().GetMessage(), Does.StartWith(member));
			Assert.That(result.Diagnostics.Single().Location.SourceTree?.FilePath, Is.EqualTo("Library.cs"));
			Assert.That(result.Diagnostics.Single().Location.SourceTree?.ToString().Substring(result.Diagnostics.Single().Location.SourceSpan.Start, result.Diagnostics.Single().Location.SourceSpan.Length), Does.StartWith("MarkupSetter("));
			Assert.That(result.GeneratedSources, Is.Empty);
		}
	}

	static void AssertError(GeneratorRunResult result, string reason)
	{
		Assert.That(result.Diagnostics, Has.Length.EqualTo(1));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics[0].Id, Is.EqualTo(MarkupDiagnosticIds.InvalidLibrarySetup));
			Assert.That(result.Diagnostics[0].Severity, Is.EqualTo(DiagnosticSeverity.Error));
			Assert.That(result.Diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture), Does.Contain(reason));
		}
	}
}