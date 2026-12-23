using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class LibraryModeObsoletionTests
{
	const string obsoletionId = "TEST0001";

	const string obsoletePropertyControl =
		"""
		public class Gauge : View
		{
			[Obsolete("Use Peak instead")]
			public int Level { get; set; }

			public int Peak { get; set; }
		}
		""";

	const string obsoleteSetterControl =
		"""
		public class Gauge : View
		{
			public int Level
			{
				get => 0;
				[Obsolete("Use Peak instead")]
				set { }
			}

			public int Peak { get; set; }
		}
		""";

	// As MAUI did to ScrollView.LayoutAreaOverride
	const string obsoleteAndHiddenPropertyControl =
		"""
		public class Gauge : View
		{
			[Obsolete("Use Peak instead")]
			[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
			public int Level { get; set; }

			public int Peak { get; set; }
		}
		""";

	const string setterRows =
		"""
		#pragma warning disable CS0618
		[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]
		#pragma warning restore CS0618
		[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Peak))]
		""";

	const string wholeTypeRow = "[assembly: GenerateMarkupExtensions(typeof(Gauge))]";

	static IEnumerable<TestCaseData> ObsoleteControls =>
	[
		new TestCaseData(obsoletePropertyControl).SetArgDisplayNames("obsolete property"),
		new TestCaseData(obsoleteSetterControl).SetArgDisplayNames("obsolete setter"),
		new TestCaseData(obsoleteAndHiddenPropertyControl).SetArgDisplayNames("obsolete and hidden property")
	];

	[Test]
	public void ObsoleteProperty_WithAnObsoletionRow_IsEmittedAsObsolete()
	{
		// Arrange
		var source = LibraryModeHost.Source(obsoletePropertyControl, $"""
			{setterRows}
			[assembly: MarkupObsoletion(typeof(Gauge), "{obsoletionId}")]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Snapshot.AssertMatches($"LibraryMode/{nameof(ObsoleteProperty_WithAnObsoletionRow_IsEmittedAsObsolete)}.txt", generated);
			Assert.That(LibraryModeHost.CompileCalls(source, "new Gauge().Level(1)").Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { obsoletionId }));
			Assert.That(LibraryModeHost.CompileCalls(source, "new Gauge().Peak(1)"), Is.Empty);
		}
	}

	[TestCaseSource(nameof(ObsoleteControls))]
	public void WholeType_WithAnObsoletionRow_EmitsTheMethodAsObsolete(string control)
	{
		// Arrange
		var source = LibraryModeHost.Source(control, $"""
			{wholeTypeRow}
			[assembly: MarkupObsoletion(typeof(Gauge), "{obsoletionId}")]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain($"#pragma warning disable CS0618\n\t/// <summary>Sets <see cref=\"global::Demo.Gauge.Level\"/>."));
			Assert.That(generated, Does.Contain($"[global::System.Obsolete(\"Use Peak instead. This method will be removed in the .NET 12 release.\", DiagnosticId = \"{obsoletionId}\""));
			Assert.That(LibraryModeHost.CompileCalls(source, "new Gauge().Level(1)").Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { obsoletionId }));
			Assert.That(LibraryModeHost.CompileCalls(source, "new Gauge().Peak(1)"), Is.Empty);
		}
	}

	[TestCaseSource(nameof(ObsoleteControls))]
	public void WholeType_WithASkipRow_EmitsNoMethodForTheObsoleteProperty(string control)
	{
		// Arrange
		var source = LibraryModeHost.Source(control, $"""
			{wholeTypeRow}
			[assembly: MarkupSkip(typeof(Gauge), "Level")]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Not.Contain("Level"));
			Assert.That(generated, Does.Contain("Peak<TGauge>"));
		}
	}

	[TestCaseSource(nameof(ObsoleteControls))]
	public void WholeType_WithoutARowForTheObsoleteProperty_ReportsAnErrorWithBothChoices(string control)
	{
		// Act & Assert
		AssertObsoleteError(control, wholeTypeRow);
	}

	[TestCaseSource(nameof(ObsoleteControls))]
	public void SetterRow_WithoutAnObsoletionRow_ReportsAnErrorWithBothChoices(string control)
	{
		// Act & Assert
		AssertObsoleteError(control, setterRows);
	}

	[Test]
	public void TwoObsoleteProperties_EachHaveTheirOwnId()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Gauge : View
			{
				[Obsolete]
				public int Level { get; set; }

				[Obsolete]
				public int Peak { get; set; }
			}
			""",
			"""
			#pragma warning disable CS0612
			[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]
			[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Peak))]
			[assembly: MarkupObsoletion(typeof(Gauge), "TEST0001", PropertyName = nameof(Gauge.Level))]
			[assembly: MarkupObsoletion(typeof(Gauge), "TEST0002", PropertyName = nameof(Gauge.Peak))]
			#pragma warning restore CS0612
			""");

		// Act
		var levelDiagnostics = LibraryModeHost.CompileCalls(source, "new Gauge().Level(1)");
		var peakDiagnostics = LibraryModeHost.CompileCalls(source, "new Gauge().Peak(1)");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(levelDiagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { "TEST0001" }));
			Assert.That(peakDiagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { "TEST0002" }));
		}
	}

	[Test]
	public void ObsoleteType_KeepsTheMethodWithAnObsoletionRowAndDropsTheSkippedOne()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			[Obsolete("Use a border.")]
			public class Gauge : View
			{
				public int Level { get; set; }

				public int Peak { get; set; }
			}
			""",
			$"""
			#pragma warning disable CS0618
			[assembly: GenerateMarkupExtensions(typeof(Gauge))]
			[assembly: MarkupObsoletion(typeof(Gauge), "{obsoletionId}", PropertyName = nameof(Gauge.Level))]
			[assembly: MarkupSkip(typeof(Gauge), nameof(Gauge.Peak))]
			#pragma warning restore CS0618
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain($"[global::System.Obsolete(\"Use a border. This method will be removed in the .NET 12 release.\", DiagnosticId = \"{obsoletionId}\""));
			Assert.That(generated, Does.Not.Contain("Peak"));
		}
	}

	static void AssertObsoleteError(string control, string rows)
	{
		// Act
		var (output, result) = LibraryModeHost.Run(LibraryModeHost.Source(control, rows));

		// Assert
		Assert.That(result.Diagnostics, Has.Length.EqualTo(1));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics[0].Id, Is.EqualTo(MarkupDiagnosticIds.InvalidLibrarySetup));
			Assert.That(result.Diagnostics[0].Severity, Is.EqualTo(DiagnosticSeverity.Error));
			Assert.That(result.Diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo("Demo.Gauge.Level can't be generated: MAUI has made it obsolete. If the method has shipped, add a MarkupObsoletion row to keep it. If not, remove its MarkupSetter row or add a MarkupSkip row."));
			Assert.That(result.Diagnostics[0].Location.SourceTree?.FilePath, Is.EqualTo("Library.cs"));
			Assert.That(output.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.GaugeExtensions")?.GetMembers().Select(static member => member.Name), Is.EqualTo(new[] { "Peak" }));
		}
	}
}