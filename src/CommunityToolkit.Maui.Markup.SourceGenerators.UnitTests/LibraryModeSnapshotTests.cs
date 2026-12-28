using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class LibraryModeSnapshotTests
{
	[Test]
	public void RowWithShippedNames_KeepsThem()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Gauge : View
			{
				public double LevelRequest { get; set; }
			}
			""",
			"""[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.LevelRequest), MethodName = "Level", ReceiverName = "element", ParameterName = "amount")]""");

		// Act & Assert
		AssertSnapshot(source);
		LibraryModeHost.AssertCalls(source, "new Gauge().Level(amount: 1)", "GaugeExtensions.Level(element: new Gauge(), amount: 1)");
	}

	[Test]
	public void WholeType_EmitsEveryEligibleProperty()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Badge : View
			{
				public int Count { get; set; }

				public bool IsRound { get; set; }

				public float Depth { get; set; }

				public string? Caption { get; set; }

				public string ReadOnly { get; } = "";

				public static int Shared { get; set; }

				public int Once { get; init; }

				public Action? Draw { get; set; }

				[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
				public int Secret { get; set; }

				public new string Margin { get; set; } = "";
			}
			""",
			"[assembly: GenerateMarkupExtensions(typeof(Badge))]")
			+ """

			namespace CommunityToolkit.Maui.Markup
			{
				public static class CaptionExtensions
				{
					public static TView Caption<TView>(this TView view, string? caption) where TView : global::Microsoft.Maui.Controls.View => view;
				}
			}
			""";

		// Act & Assert
		AssertSnapshot(source);
		LibraryModeHost.AssertCalls(source, "new Badge().Count(1).IsRound(true).Depth(1.5)");
	}

	[Test]
	public void TemplateProperty_AlsoTakesALambda()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Board : View
			{
				/// <summary>Gets or sets the template of each card.</summary>
				public DataTemplate? CardTemplate { get; set; }

				public ControlTemplate? ControlTemplate { get; set; }
			}
			""",
			"[assembly: GenerateMarkupExtensions(typeof(Board))]");

		// Act & Assert
		AssertSnapshot(source);
		LibraryModeHost.AssertCalls(source, "new Board().CardTemplate(() => new Label()).CardTemplate(new DataTemplate(typeof(Label))).CardTemplate(null).ControlTemplate(() => new Label())");
	}

	[Test]
	public void WholeType_UsesTheClosedRenames()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Box : BindableObject
			{
				public double HeightRequest { get; set; }

				public double WidthRequest { get; set; }

				public double MinimumHeightRequest { get; set; }

				public double MinimumWidthRequest { get; set; }

				public double MaximumHeightRequest { get; set; }

				public double MaximumWidthRequest { get; set; }

				public double MinimumWidth { get; set; }
			}
			""",
			"""
			[assembly: GenerateMarkupExtensions(typeof(Box))]
			[assembly: GenerateMarkupExtensions(typeof(Window))]
			""");

		// Act
		LibraryModeHost.Generate(source);

		// Assert
		LibraryModeHost.AssertCalls(source,
			"new Box().Height(1).Width(1).MinHeight(1).MinWidth(1).MaxHeight(1).MaxWidth(1).MinimumWidth(1)",
			"new Window().MinWidth(1).MaxWidth(1).MinHeight(1).MaxHeight(1)");
	}

	// `control.MinWidth(1)` would call the control's own member, so no method may have its name
	[Test]
	public void WholeType_SkipsANameThatTheTypeAlreadyHas()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Panel : BindableObject
			{
				public double MinimumWidthRequest { get; set; }

				public event Action? MinWidth;

				public double MaximumWidthRequest { get; set; }

				public void MaxWidth() { }

				public double HeightRequest { get; set; }
			}
			""",
			"[assembly: GenerateMarkupExtensions(typeof(Panel))]");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain(" Height<TPanel>("));
			Assert.That(generated, Does.Not.Contain(" MinWidth<TPanel>("));
			Assert.That(generated, Does.Not.Contain(" MaxWidth<TPanel>("));
		}
	}

	[Test]
	public void WholeType_RowOverridesNames()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Dial : View
			{
				public int Ticks { get; set; }

				public double Angle { get; set; }
			}
			""",
			"""
			[assembly: GenerateMarkupExtensions(typeof(Dial))]
			[assembly: MarkupSetter(typeof(Dial), nameof(Dial.Ticks), MethodName = "Notches", ParameterName = "notches")]
			""");

		// Act & Assert
		AssertSnapshot(source);
		LibraryModeHost.AssertCalls(source, "new Dial().Notches(notches: 1).Angle(angle: 2)");
		Assert.That(LibraryModeHost.CompileCalls(source, "new Dial().Ticks(1)"), Is.Not.Empty);
	}

	[Test]
	public void RowThatAllowsNull_MakesTheParameterNullable()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Gauge : View
			{
				public Brush Needle { get; set; } = Brush.Red;

				public Brush Scale { get; set; } = Brush.Red;
			}
			""",
			"""
			[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Needle), AllowsNull = true)]
			[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Scale))]
			""");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain("global::Microsoft.Maui.Controls.Brush? needle)"));
			Assert.That(generated, Does.Contain("gauge.Needle = needle!;"));
			Assert.That(generated, Does.Contain("global::Microsoft.Maui.Controls.Brush scale)"));
			Assert.That(generated, Does.Contain("gauge.Scale = scale;"));
		}
	}

	[Test]
	public void Skip_RemovesOneProperty()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Dial : View
			{
				public int Ticks { get; set; }

				public double Angle { get; set; }
			}
			""",
			"""
			[assembly: GenerateMarkupExtensions(typeof(Dial))]
			[assembly: MarkupSkip(typeof(Dial), nameof(Dial.Ticks))]
			""");

		// Act & Assert
		AssertSnapshot(source);
	}

	[Test]
	public void CommandPair_UsesTheRowNames()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Launcher : View
			{
				public ICommand? FireCommand { get; set; }

				public object? FireCommandParameter { get; set; }
			}
			""",
			"""
			[assembly: MarkupSetter(typeof(Launcher), nameof(Launcher.FireCommand), MethodName = "Fire", ReceiverName = "element", ParameterName = "command")]
			[assembly: MarkupSetter(typeof(Launcher), nameof(Launcher.FireCommandParameter), ParameterName = "parameter")]
			""");

		// Act & Assert
		AssertSnapshot(source);
		LibraryModeHost.AssertCalls(source, "new Launcher().Fire(command: null)", "new Launcher().Fire(command: null, parameter: 1)", "new Launcher().FireCommandParameter(parameter: 1)");
	}

	[Test]
	public void OpenGenericType_IsSkipped()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Chart<TItem> : View
			{
				public TItem? Item { get; set; }

				public int Series { get; set; }
			}
			""",
			"[assembly: GenerateMarkupExtensions(typeof(Chart<>))]");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		Assert.That(generated, Is.Empty);
	}

	[Test]
	public void SealedType_IsNotGeneric()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public sealed class Leaf : View
			{
				public int Veins { get; set; }
			}
			""",
			"[assembly: MarkupSetter(typeof(Leaf), nameof(Leaf.Veins))]");

		// Act & Assert
		AssertSnapshot(source);
		LibraryModeHost.AssertCalls(source, "new Leaf().Veins(1)");
	}

	[Test]
	public void KeywordNamedProperties_AreEscaped()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Switch : View
			{
				public bool @default { get; set; }

				public int @event { get; set; }
			}
			""",
			"""
			[assembly: MarkupSetter(typeof(Demo.Switch), nameof(Demo.Switch.@default))]
			[assembly: MarkupSetter(typeof(Demo.Switch), nameof(Demo.Switch.@event))]
			""");

		// Act & Assert
		AssertSnapshot(source);
		LibraryModeHost.AssertCalls(source, "new Demo.Switch().@default(true).@event(1)");
	}

	[Test]
	public void PlatformAttributes_AreCopied()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Gauge : View
			{
				[System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
				public int Level { get; set; }
			}
			""",
			"[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]");

		// Act
		var generated = LibraryModeHost.Generate(source);

		// Assert
		Assert.That(generated, Does.Contain("\t[global::System.Runtime.Versioning.SupportedOSPlatformAttribute(\"android33.0\")]\n"));
	}

	static void AssertSnapshot(string source, [System.Runtime.CompilerServices.CallerMemberName] string testName = "") =>
		Snapshot.AssertMatches($"LibraryMode/{testName}.txt", LibraryModeHost.Generate(source));
}