using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// The On<Event> methods that Markup's own build adds to the DLL for .NET MAUI's events
[TestFixture]
class LibraryModeEventTests
{
	const string rows =
		"""
		[assembly: MarkupEvents]
		[assembly: MarkupEvent(typeof(@switch), nameof(@switch.Synchronous), HasAsyncMethods = false, Remarks = "Set it before the handler returns.")]
		[assembly: MarkupEvent(typeof(@switch), nameof(@switch.Weak), IsWeak = true)]
		""";

	const string futureMauiSource =
		"""
		using System;
		using System.ComponentModel;
		using System.Runtime.Versioning;

		namespace Microsoft.Maui.Controls
		{
			public interface IGestureRecognizer { }

			public class BindableObject { }

			public class LevelEventArgs : EventArgs
			{
				public int Level { get; set; }
			}

			public class NoDataEventArgs : EventArgs { }

			public delegate void LevelChangedEventHandler(object sender, LevelEventArgs e);

			public class @switch : BindableObject
			{
				public event EventHandler Plain;

				public event EventHandler<LevelEventArgs> WithData;

				public event EventHandler<NoDataEventArgs> WithoutData;

				public event LevelChangedEventHandler WithItsOwnDelegate;

				public event EventHandler<LevelEventArgs> Synchronous;

				public event EventHandler<LevelEventArgs> Weak;

				[SupportedOSPlatform("android33.0")]
				public event EventHandler Limited;
			}

			public sealed class Indicator : BindableObject
			{
				public event EventHandler IsInvoked;
			}

			public class Page : BindableObject { }

			public class PageHost<TPage> : BindableObject where TPage : Page
			{
				public event EventHandler PageChanged;
			}

			public class TabHost : PageHost<Page> { }

			public class DetailPage : Page { }

			public class DetailHost : PageHost<DetailPage> { }

			// Nothing below gets a method
			public class DerivedSwitch : @switch
			{
				[Obsolete]
				public event EventHandler Old;

				[EditorBrowsable(EditorBrowsableState.Never)]
				public event EventHandler Hidden;

				public event Action WithoutArgs;

				public static event EventHandler Shared;

				internal event EventHandler Internal;
			}

			[Obsolete]
			public class OldGauge : BindableObject
			{
				public event EventHandler Read;
			}

			public class TapRecognizer : BindableObject, IGestureRecognizer
			{
				public event EventHandler Tapped;
			}

			public class Timer
			{
				public event EventHandler Ticked;
			}
		}
		""";

	[Test]
	public void EveryKindOfEvent_GetsItsMethods()
	{
		// Act
		var (output, result) = LibraryModeHost.RunOnFutureMaui(futureMauiSource, rows);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning), Is.Empty);
			Assert.That(result.GeneratedSources.Select(static generated => generated.HintName), Is.EquivalentTo(new[] { "IndicatorEvents.g.cs", "PageHostEvents.g.cs", "switchEvents.g.cs" }));
		}

		Snapshot.AssertMatches("LibraryMode/EveryKindOfEvent_GetsItsMethods.txt", AppModeHost.Format(result.GeneratedSources.OrderBy(static generated => generated.HintName, StringComparer.Ordinal)));
	}

	[TestCase("typeof(@switch), \"Missing\"")]
	[TestCase("typeof(DerivedSwitch), nameof(DerivedSwitch.Plain)")]
	[TestCase("typeof(TapRecognizer), nameof(TapRecognizer.Tapped)")]
	public void RowForAnEventWithoutMethods_ReportsAnError(string arguments)
	{
		// Act
		var (_, result) = LibraryModeHost.RunOnFutureMaui(futureMauiSource, $"{rows}\n[assembly: MarkupEvent({arguments}, IsWeak = true)]");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics.Single().Id, Is.EqualTo(MarkupDiagnosticIds.InvalidLibrarySetup));
			Assert.That(result.Diagnostics.Single().GetMessage(CultureInfo.InvariantCulture), Does.Contain("the type that declares it"));
		}
	}

	[Test]
	public void WithoutTheMarkupEventsRow_NothingIsEmitted()
	{
		// Act
		var (_, result) = LibraryModeHost.RunOnFutureMaui(futureMauiSource, "");

		// Assert
		Assert.That(result.GeneratedSources, Is.Empty);
	}

	// A family of setters puts a second generated file into the same class
	[Test]
	public void TypeWithSetters_DocumentsItsClassOnce()
	{
		// Arrange
		const string setterRow = "[assembly: GenerateMarkupExtensions(typeof(Gauge))]";
		const string gauge = "public class Gauge : BindableObject { public int Level { get; set; } public event System.EventHandler Read; }";

		// Act
		var (output, result) = LibraryModeHost.RunOnFutureMaui(futureMauiSource, $"{rows}\n{setterRow}", gauge);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(result.GeneratedSources.Select(static file => file.HintName), Has.Member("GaugeExtensions.g.cs").And.Member("GaugeEvents.g.cs"));
			Assert.That(AppModeHost.Format(result.GeneratedSources).Split("/// <summary>Markup methods for <see cref=\"global::Microsoft.Maui.Controls.Gauge\"/>."), Has.Length.EqualTo(2));
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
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
			Assert.That(expected, Does.Contain("OnIsInvoked(this global::Microsoft.Maui.Controls.Indicator indicator, global::System.Action handleIsInvoked)"));
		}
	}

	[Test]
	public void UnrelatedEdit_ReusesTheEventFiles()
	{
		// Arrange
		var (compilation, driver) = LibraryModeHost.CreateFutureMauiBuild(futureMauiSource, rows, handWrittenSource: "class Unrelated { }");
		var unrelatedTree = compilation.SyntaxTrees.Single(static tree => tree.FilePath is "HandWritten.cs");
		driver = driver.RunGenerators(compilation);

		// Act
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(unrelatedTree, LibraryModeHost.Parse("class Unrelated { void Run() { } }", "HandWritten.cs")));

		// Assert
		var result = driver.GetRunResult().Results.Single();

		Assert.That(result.TrackedSteps["Events"].SelectMany(static step => step.Outputs).Select(static output => output.Reason),
			Has.Exactly(3).Items.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
	}

	static string GenerateIn(CultureInfo culture)
	{
		var originalCulture = CultureInfo.CurrentCulture;
		var originalUICulture = CultureInfo.CurrentUICulture;
		try
		{
			CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;

			return AppModeHost.Format(LibraryModeHost.RunOnFutureMaui(futureMauiSource, rows).Result.GeneratedSources);
		}
		finally
		{
			CultureInfo.CurrentCulture = originalCulture;
			CultureInfo.CurrentUICulture = originalUICulture;
		}
	}
}