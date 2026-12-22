using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class LibraryModeObsoletionTests
{
	const string obsoletionId = "TEST0001";

	const string shippedApi =
		"""
		#nullable enable
		static CommunityToolkit.Maui.Markup.GaugeExtensions.Level<TGauge>(this TGauge! gauge, int level) -> TGauge!
		""";

	const string control =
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

	const string setterRows =
		"""
		#pragma warning disable CS0618
		[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]
		#pragma warning restore CS0618
		[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Peak))]
		""";

	[Test]
	public void ShippedMethod_OfANowObsoleteProperty_IsEmittedAsObsolete()
	{
		// Arrange
		var source = LibraryModeHost.Source(control, $"""
			{setterRows}
			[assembly: MarkupObsoletion(typeof(Gauge), "{obsoletionId}")]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source, shippedApi: shippedApi);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Snapshot.AssertMatches($"LibraryMode/{nameof(ShippedMethod_OfANowObsoleteProperty_IsEmittedAsObsolete)}.txt", generated);
			Assert.That(LibraryModeHost.CompileCalls(source, shippedApi, "new Gauge().Level(1)").Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { obsoletionId }));
			Assert.That(LibraryModeHost.CompileCalls(source, shippedApi, "new Gauge().Peak(1)"), Is.Empty);
		}
	}

	[Test]
	public void ShippedMethod_WithoutAnIdRow_ReportsAnError()
	{
		// Arrange
		var source = LibraryModeHost.Source(control, setterRows);

		// Act
		var (_, result) = LibraryModeHost.Run(source, shippedApi: shippedApi);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { MarkupDiagnosticIds.InvalidLibrarySetup }));
			Assert.That(result.Diagnostics.Select(static diagnostic => diagnostic.GetMessage()), Has.One.Contains("needs a MarkupObsoletion row"));
		}
	}

	[Test]
	public void UnshippedObsoleteProperty_IsSkipped()
	{
		// Arrange
		var source = LibraryModeHost.Source(control, setterRows);

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Not.Contain("Level"));
			Assert.That(generated, Does.Contain("Peak<TGauge>"));
		}
	}

	[Test]
	public void UnshippedObsoleteSetter_IsSkipped()
	{
		// Arrange
		var source = LibraryModeHost.Source(obsoleteSetterControl, setterRows);

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Not.Contain("Level"));
			Assert.That(generated, Does.Contain("Peak<TGauge>"));
		}
	}

	[Test]
	public void ShippedMethod_OfANowObsoleteSetter_IsEmittedAsObsolete()
	{
		// Arrange
		var source = LibraryModeHost.Source(obsoleteSetterControl, $"""
			{setterRows}
			[assembly: MarkupObsoletion(typeof(Gauge), "{obsoletionId}")]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source, shippedApi: shippedApi);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain($"#pragma warning disable CS0618\n\t/// <summary>Sets <see cref=\"global::Demo.Gauge.Level\"/>."));
			Assert.That(generated, Does.Contain($"[global::System.Obsolete(\"Use Peak instead. This method will be removed in the .NET 12 release.\", DiagnosticId = \"{obsoletionId}\""));
			Assert.That(LibraryModeHost.CompileCalls(source, shippedApi, "new Gauge().Level(1)").Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { obsoletionId }));
		}
	}

	[Test]
	public void ShippedMethods_OfTwoObsoleteProperties_EachHaveTheirOwnId()
	{
		// Arrange
		const string twoMethodsShippedApi =
			"""
			#nullable enable
			static CommunityToolkit.Maui.Markup.GaugeExtensions.Level<TGauge>(this TGauge! gauge, int level) -> TGauge!
			static CommunityToolkit.Maui.Markup.GaugeExtensions.Peak<TGauge>(this TGauge! gauge, int peak) -> TGauge!
			""";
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
		var levelDiagnostics = LibraryModeHost.CompileCalls(source, twoMethodsShippedApi, "new Gauge().Level(1)");
		var peakDiagnostics = LibraryModeHost.CompileCalls(source, twoMethodsShippedApi, "new Gauge().Peak(1)");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(levelDiagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { "TEST0001" }));
			Assert.That(peakDiagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { "TEST0002" }));
		}
	}

	[Test]
	public void ObsoleteProperty_WhoseMethodNameShippedOnAnotherClass_IsSkipped()
	{
		// Arrange
		const string otherClassShippedApi =
			"""
			#nullable enable
			static CommunityToolkit.Maui.Markup.DialExtensions.Level<TDial>(this TDial! dial, int level) -> TDial!
			""";
		var source = LibraryModeHost.Source(control, setterRows);

		// Act
		var generated = LibraryModeHost.Generate(source, shippedApi: otherClassShippedApi);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Not.Contain("Level"));
			Assert.That(generated, Does.Contain("Peak<TGauge>"));
		}
	}

	[Test]
	public void ShippedMethod_OfAWholeObsoleteType_IsEmittedAsObsolete()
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
			#pragma warning restore CS0618
			""");

		// Act
		var generated = LibraryModeHost.Generate(source, shippedApi: shippedApi);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain($"[global::System.Obsolete(\"Use a border. This method will be removed in the .NET 12 release.\", DiagnosticId = \"{obsoletionId}\""));
			Assert.That(generated, Does.Not.Contain("Peak"));
		}
	}
}