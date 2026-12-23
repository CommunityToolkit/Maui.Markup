using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class AppModeRulesTests
{
	[Test]
	public void TwoControls_SharingABase_EmitTheBaseOnce()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class ButtonBase : ContentView
			{
				public double CornerRadius { get; set; }
			}

			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase { }

			[GenerateMarkupExtensions]
			public class SfChip : ButtonBase { }
			""");

		// Act
		var files = Generate(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Is.EqualTo(new[] { "Demo_ButtonBase_MarkupExtensions.g.cs" }));
		AppModeHost.AssertCalls(source,
			("new SfButton().CornerRadius(8)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfChip().CornerRadius(8)", "Demo_ButtonBase_MarkupExtensions"),
			("new ButtonBase().CornerRadius(8)", "Demo_ButtonBase_MarkupExtensions"));
	}

	[Test]
	public void TwoControls_WithTheSameSimpleName_DoNotCollide()
	{
		// Arrange
		var source = AppModeHost.Usings +
			"""
			namespace Demo
			{
				[GenerateMarkupExtensions]
				public class Badge : ContentView
				{
					public int Count { get; set; }
				}
			}

			namespace Other
			{
				[GenerateMarkupExtensions]
				public class Badge : ContentView
				{
					public int Count { get; set; }
				}
			}
			""";

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Demo.Badge().Count(1)", "Demo_Badge_MarkupExtensions"),
			("new Other.Badge().Count(1)", "Other_Badge_MarkupExtensions"));
	}

	[Test]
	public void ControlsFromTwoAssemblies_AreBothEmitted()
	{
		// Arrange
		MetadataReference[] libraries =
		[
			AppModeHost.CompileLibrary("LibraryA", AppModeHost.Usings + "namespace LibraryA; public class Gauge : ContentView { public double Level { get; set; } }"),
			AppModeHost.CompileLibrary("LibraryB", AppModeHost.Usings + "namespace LibraryB; public class Gauge : ContentView { public double Level { get; set; } }")
		];
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(LibraryA.Gauge))]\n[assembly: GenerateMarkupExtensions(typeof(LibraryB.Gauge))]");

		// Act & Assert
		AppModeHost.AssertCalls(source, libraries,
			("new LibraryA.Gauge().Level(1)", "LibraryA_Gauge_MarkupExtensions"),
			("new LibraryB.Gauge().Level(1)", "LibraryB_Gauge_MarkupExtensions"));
	}

	[Test]
	public void PropertyMarkedAllowNull_TakesNull()
	{
		// Arrange
		var source = AllowNullControls;

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Banner().Title(null)", "Demo_Banner_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.RatingView().FillColor(null)", "CommunityToolkit_Maui_Views_RatingView_MarkupExtensions"));
	}

	[Test]
	public void PropertyNotMarkedAllowNull_WarnsOnNull()
	{
		// Arrange
		var calls = AppModeHost.Usings + "static class Calls { static void Call() { new Demo.Banner().Caption(null); } }";
		var compilation = AppModeHost.Compile(AllowNullControls).AddSyntaxTrees(GeneratorTestHost.Parse(calls, "Calls.cs"));

		// Act
		var (output, _) = GeneratorTestHost.Run(compilation);

		// Assert
		var callDiagnostics = output.GetDiagnostics().Where(static diagnostic => diagnostic.Location.SourceTree?.FilePath is "Calls.cs" && diagnostic.Severity >= DiagnosticSeverity.Warning);
		Assert.That(callDiagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { "CS8625" }));
	}

	// A declaration has no name only while the developer is typing it
	[TestCase("[GenerateMarkupExtensions] public class Typing : ContentView { public int { get; set; } }")]
	[TestCase("[GenerateMarkupExtensions] public class : ContentView { public int Depth { get; set; } }")]
	public void DeclarationWithoutAName_KeepsTheOtherControlsMethods(string unfinishedDeclaration)
	{
		// Arrange
		var source = AppModeHost.App($"[GenerateMarkupExtensions] public class Complete : ContentView {{ public int Count {{ get; set; }} }}\n{unfinishedDeclaration}");

		// Act
		var (_, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Results.Select(static generatorResult => generatorResult.Exception), Is.All.Null);
			Assert.That(AppModeHost.GetMarkupFiles(result).Select(static file => file.HintName), Has.Member("Demo_Complete_MarkupExtensions.g.cs"));
		}
	}

	[Test]
	public void InterfaceCoveredText_IsSkipped()
	{
		// Arrange
		var source = TextControl;

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Avatar().Text(\"a\")", "ElementExtensions"),
			("new Avatar().TextColor(Colors.Red)", "ElementExtensions"),
			("new Avatar().FontSize(12)", "ElementExtensions"),
			("new Avatar().CharacterSpacing(1)", "Demo_Avatar_MarkupExtensions"));
	}

	// Markup's Font() takes a family name and more, so it doesn't compete with a method that takes a Font
	[Test]
	public void UnrelatedParameterType_IsEmitted()
	{
		// Arrange
		var source = TextControl;

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Avatar().Font(Microsoft.Maui.Font.Default)", "Demo_Avatar_MarkupExtensions"),
			("new Avatar().Font(\"family\")", "ElementExtensions"));
	}

	[Test]
	public void SizeOfTypeDouble_IsSkipped()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Seat : ContentView { public double Size { get; set; } }");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Seat().Size(2)", "VisualElementExtensions"),
			("new Seat().Size(2.5)", "VisualElementExtensions"));
	}

	// The method would take a double, the same as Markup's Size()
	[Test]
	public void SizeOfTypeFloat_IsSkipped()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Seat : ContentView { public float Size { get; set; } }");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Seat().Size(2)", "VisualElementExtensions"),
			("new Seat().Size(2f)", "VisualElementExtensions"));
	}

	[Test]
	public void ItemsSourceOnALayoutControl_IsSkipped()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Strip : Grid { public System.Collections.IEnumerable? ItemsSource { get; set; } }");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Strip().ItemsSource(new List<int>())", "BindableLayoutExtensions"),
			("new Strip().ItemsSource(\"text\")", "BindableLayoutExtensions"));
	}

	// With a method that takes object, a list would still bind to Markup's narrower ItemsSource(IEnumerable)
	[Test]
	public void ItemsSourceOfTypeObject_IsSkipped()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Strip : Grid { public object? ItemsSource { get; set; } }");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Strip().ItemsSource(new List<string>())", "BindableLayoutExtensions"),
			("new Strip().ItemsSource(1)", null));
	}

	[Test]
	public void NameCoveredForOneOfTwoControls_IsSkippedForBoth()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class Base1 : ContentView
			{
				public string Text { get; set; } = "";

				public int Count { get; set; }
			}

			[GenerateMarkupExtensions]
			public class Plain : Base1 { }

			[GenerateMarkupExtensions]
			public class Styled : Base1, IText
			{
				public Color TextColor { get; set; } = Colors.Black;

				public Microsoft.Maui.Font Font { get; set; }

				public double CharacterSpacing { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Plain().Text(\"a\")", null),
			("new Styled().Text(\"a\")", "ElementExtensions"),
			("new Plain().Count(1)", "Demo_Base1_MarkupExtensions"),
			("new Styled().Count(1)", "Demo_Base1_MarkupExtensions"));
	}

	[Test]
	public void NarrowerParameterType_IsEmitted()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Wrap : Grid { public IList<string>? ItemsSource { get; set; } }");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Wrap().ItemsSource(new List<string>())", "Demo_Wrap_MarkupExtensions"),
			("new Wrap().ItemsSource(null)", "Demo_Wrap_MarkupExtensions"),
			("new Wrap().ItemsSource(new Dictionary<int, int>())", "BindableLayoutExtensions"));
	}

	[Test]
	public void HiddenMauiProperty_IsSkipped()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Disclosure : ContentView
			{
				public new object? Content { get; set; }

				public new double HeightRequest { get; set; }

				public int Depth { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Disclosure().Content(new Label())", "ContentViewExtensions"),
			("new Disclosure().HeightRequest(1d)", null),
			("new Disclosure().Height(1)", "VisualElementExtensions"),
			("new Disclosure().Depth(1)", "Demo_Disclosure_MarkupExtensions"));
	}

	[Test]
	public void DelegateProperty_IsSkipped()
	{
		// Arrange
		var declarations =
			"""
			[GenerateMarkupExtensions]
			public class Canvas : ContentView
			{
				public Action<int>? DrawAction { get; set; }

				public EventHandler? Handler2 { get; set; }

				public int Kept { get; set; }
			}
			""";

		// Act & Assert
		AssertOnlyMethod("Kept", declarations,
			("new Canvas().DrawAction(default(Action<int>))", null),
			("new Canvas().Handler2(default(EventHandler))", null),
			("new Canvas().Kept(1)", "Demo_Canvas_MarkupExtensions"));
	}

	[Test]
	public void PropertyNamedLikeAnEvent_IsSkipped()
	{
		// Arrange
		var declarations =
			"""
			public class Switcher : ContentView
			{
				public event EventHandler? Flipped;
			}

			[GenerateMarkupExtensions]
			public class Lever : Switcher
			{
				public new bool Flipped { get; set; }

				public int Kept { get; set; }
			}
			""";

		// Act & Assert
		AssertOnlyMethod("Kept", declarations,
			("new Lever().Flipped(true)", null),
			("new Lever().Kept(1)", "Demo_Lever_MarkupExtensions"));
	}

	[Test]
	public void PropertyNamedLikeAMethod_IsSkipped()
	{
		// Arrange
		var declarations =
			"""
			public class Stopwatch : ContentView
			{
				public void Reset() { }
			}

			[GenerateMarkupExtensions]
			public class Countdown : Stopwatch
			{
				public new bool Reset { get; set; }

				public int Kept { get; set; }
			}
			""";

		// Act & Assert
		AssertOnlyMethod("Kept", declarations,
			("new Countdown().Reset(true)", null),
			("new Countdown().Reset()", "Stopwatch"),
			("new Countdown().Kept(1)", "Demo_Countdown_MarkupExtensions"));
	}

	[Test]
	public void ReadOnlyInitOnlyAndPrivateSetters_AreSkipped()
	{
		// Arrange
		var declarations =
			"""
			public class Base1 : ContentView
			{
				public virtual int Overridden { get; }
			}

			[GenerateMarkupExtensions]
			public class Card : Base1
			{
				public int ReadOnly { get; }

				public int InitOnly { get; init; }

				public int PrivateSetter { get; private set; }

				public int InternalSetter { get; internal set; }

				public int ProtectedSetter { get; protected set; }

				public static int Shared { get; set; }

				internal int Internal { get; set; }

				public override int Overridden => 0;

				public int this[int index]
				{
					get => index;
					set { }
				}

				public int Kept { get; set; }
			}
			""";

		// Act & Assert
		AssertOnlyMethod("Kept", declarations,
			("new Card().ReadOnly(1)", null),
			("new Card().InitOnly(1)", null),
			("new Card().PrivateSetter(1)", null),
			("new Card().InternalSetter(1)", null),
			("new Card().ProtectedSetter(1)", null),
			("new Card().Shared(1)", null),
			("new Card().Internal(1)", null),
			("new Card().Overridden(1)", null),
			("new Card().Item(1)", null),
			("new Base1().Overridden(1)", null),
			("new Card().Kept(1)", "Demo_Card_MarkupExtensions"));
	}

	[Test]
	public void ObsoleteAndNeverBrowsableProperties_AreSkipped()
	{
		// Arrange
		var declarations =
			"""
			[GenerateMarkupExtensions]
			public class Card : ContentView
			{
				[Obsolete]
				public int Old { get; set; }

				public int Retired
				{
					get => 0;
					[Obsolete]
					set { }
				}

				[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
				public int Hidden { get; set; }

				public int Kept { get; set; }
			}
			""";

		// Act & Assert
		AssertOnlyMethod("Kept", declarations,
			("new Card().Old(1)", null),
			("new Card().Retired(1)", null),
			("new Card().Hidden(1)", null),
			("new Card().Kept(1)", "Demo_Card_MarkupExtensions"));
	}

	[Test]
	public void ObsoleteBaseType_MembersAreSkipped()
	{
		// Arrange
		var declarations =
			"""
			[Obsolete]
			public class OldBase : ContentView
			{
				public int Depth { get; set; }
			}

			#pragma warning disable CS0612
			[GenerateMarkupExtensions]
			public class Card : OldBase
			{
				public int Kept { get; set; }
			}
			""";

		// Act & Assert
		AssertOnlyMethod("Kept", declarations,
			("new Card().Depth(1)", null),
			("new Card().Kept(1)", "Demo_Card_MarkupExtensions"));
	}

	[Test]
	public void MauiType_EmitsNothing()
	{
		// Arrange
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(Button))]\n[assembly: GenerateMarkupExtensions(typeof(BindableObject))]");

		// Act & Assert
		AssertNothingIsEmitted(source);
	}

	[TestCase("[assembly: GenerateMarkupExtensions(typeof(Thickness))]", "default(Thickness).Left(1)")]
	[TestCase("[assembly: GenerateMarkupExtensions(typeof(int[]))]", "new int[1].Length(1)")]
	[TestCase("[assembly: GenerateMarkupExtensions(typeof(Demo.IShape2))]", "default(IShape2)!.Sides(1)")]
	[TestCase("[assembly: GenerateMarkupExtensions(null!)]", null)]
	[TestCase("[assembly: GenerateMarkupExtensions]", null)]
	public void TypeThatIsNotAClass_EmitsNothing(string assemblyAttribute, string? call)
	{
		// Arrange
		var source = AppModeHost.App("public interface IShape2 { int Sides { get; set; } }", assemblyAttribute);

		// Act & Assert
		AssertNothingIsEmitted(source, call is null ? [] : [(call, null)]);
	}

	[Test]
	public void OpenGenericType_EmitsNothing()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class DataGridBase<TRow> : ContentView
			{
				public double RowHeight { get; set; }
			}

			[GenerateMarkupExtensions]
			public class Card<T> : ContentView
			{
				public int Depth { get; set; }
			}
			""",
			"[assembly: GenerateMarkupExtensions(typeof(Demo.DataGridBase<>))]");

		// Act & Assert
		AssertNothingIsEmitted(source,
			("new DataGridBase<int>().RowHeight(1)", null),
			("new Card<int>().Depth(1)", null));
	}

	[Test]
	public void UnresolvedType_EmitsNothing()
	{
		// Arrange
		var compilation = AppModeHost.Compile(AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(Missing))]"));

		// Act
		var (_, result) = GeneratorTestHost.Run(compilation);

		// Assert
		Assert.That(AppModeHost.GetMarkupFiles(result), Is.Empty);
	}

	[Test]
	public void InaccessibleType_EmitsNothing()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class Outer
			{
				[GenerateMarkupExtensions]
				private class Secret : ContentView
				{
					public int Depth { get; set; }
				}

				[GenerateMarkupExtensions]
				protected class Guarded : ContentView
				{
					public int Depth { get; set; }
				}
			}

			[GenerateMarkupExtensions]
			file class Local : ContentView
			{
				public int Depth { get; set; }
			}
			""");

		// Act & Assert
		AssertNothingIsEmitted(source);
	}

	[Test]
	public void ClassNestedInAGenericType_EmitsNothing()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class Outer<T>
			{
				[GenerateMarkupExtensions]
				public class Inner : ContentView
				{
					public int Depth { get; set; }
				}
			}
			""");

		// Act & Assert
		AssertNothingIsEmitted(source, ("new Outer<int>.Inner().Depth(1)", null));
	}

	// Both forms of the base give one class, whose constraint accepts both without a warning
	[TestCase("")]
	[TestCase("[GenerateMarkupExtensions] public class Invoices : DataGridBase<string> { }")]
	public void ClosedGenericBaseWithNullableArgument_GetsOneClass(string otherControl)
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			public class DataGridBase<TRow> : ContentView
			{
				public TRow? Selected { get; set; }

				public TRow Current { get; set; } = default!;

				public double RowHeight { get; set; }
			}

			{{otherControl}}

			[GenerateMarkupExtensions]
			public class OrderGrid : DataGridBase<string?> { }
			""");
		const string className = "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions";

		// Act
		var files = Generate(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Is.EqualTo(new[] { className + ".g.cs" }));
		AppModeHost.AssertCalls(source,
			("new OrderGrid().RowHeight(1)", className),
			("new OrderGrid().Selected(null)", className),
			("new OrderGrid().Current(null)", className),
			("new DataGridBase<string>().RowHeight(1)", className),
			("new DataGridBase<string?>().Selected(\"a\")", className));
	}

	// The generated class has a method of each of these names, which a cref as written would bind to
	[Test]
	public void SummaryCrefToAMember_StillNamesTheMember()
	{
		// Arrange
		var parseOptions = GeneratorTestHost.ParseOptions.WithDocumentationMode(DocumentationMode.Diagnose);
		var source = AppModeHost.App(
			"""
			public class TaskBase : ContentView
			{
				public int Priority { get; set; }
			}

			[GenerateMarkupExtensions]
			public class TaskCard : TaskBase
			{
				public ICommand? DoneCommand { get; set; }

				/// <summary>Gets or sets the parameter passed to <see cref="DoneCommand"/>, in the <see cref="Style"/> of the card.</summary>
				public object? DoneCommandParameter { get; set; }
			}
			""");

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source, parseOptions: parseOptions), parseOptions);

		// Assert
		var documentation = output.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.Demo_TaskCard_MarkupExtensions")!
			.GetMembers("DoneCommandParameter").Single().GetDocumentationCommentXml()!;
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(documentation, Does.Contain("\"P:Demo.TaskCard.DoneCommand\"").And.Not.Contain("StyleableElement"));
		}
	}

	[Test]
	public void LibraryWithoutInternalsVisibleTo_AppStillGetsTheClass()
	{
		// Arrange
		var vendor = AppModeHost.CompileLibrary("Vendor", AppModeHost.Usings + "namespace Vendor; public class Gauge : ContentView { public double Level { get; set; } }");
		var library = AppModeHost.CompileLibrary("UiLibrary", AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(Vendor.Gauge))]"), vendor);
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(Vendor.Gauge))]");

		// Act & Assert
		AppModeHost.AssertCalls(source, [vendor, library],
			("new Vendor.Gauge().Level(1)", "Vendor_Gauge_MarkupExtensions"));
	}

	// The type tests of the base class's method would otherwise follow the order of the files
	[Test]
	public void HidingControlsInOtherFileOrder_GiveTheSameOutput()
	{
		// Arrange
		SyntaxTree[] files =
		[
			Parse("public class CardBase : ContentView { public int Level { get; set; } }", "CardBase.cs"),
			Parse("[GenerateMarkupExtensions] public class Alpha : CardBase { public new int Level { get; set; } }", "Alpha.cs"),
			Parse("[GenerateMarkupExtensions] public class Zeta : CardBase { public new int Level { get; set; } }", "Zeta.cs")
		];

		// Act
		var generated = Generate(files);
		var generatedInReverseOrder = Generate(files.Reverse());

		// Assert
		Assert.That(generatedInReverseOrder, Is.EqualTo(generated));

		static SyntaxTree Parse(string declaration, string path) => GeneratorTestHost.Parse(AppModeHost.App(declaration), path);
		static string Generate(IEnumerable<SyntaxTree> files) => AppModeHost.Format(AppModeHost.GetMarkupFiles(GeneratorTestHost.Run(GeneratorTestHost.CreateCompilation("App", files)).Result));
	}

	[Test]
	public void PropertyNamedLikeItsControlInLowerCase_GetsAnotherReceiverName()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Card : ContentView { public int card { get; set; } }");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Card().card(card: 1)", "Demo_Card_MarkupExtensions"));
	}

	[Test]
	public void LibraryWithInternalsVisibleTo_ClassIsNotEmittedAgain()
	{
		// Arrange
		var library = AppModeHost.CompileLibrary("UiLibrary", AppModeHost.Usings +
			"""
			[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("App")]
			[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Gauge))]

			namespace UiLibrary;

			public class Gauge : ContentView
			{
				public double Level { get; set; }
			}
			""");
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class SuperGauge : UiLibrary.Gauge
			{
				public int Ticks { get; set; }
			}
			""",
			"[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Gauge))]");

		// Act
		var (_, result) = GeneratorTestHost.Run(AppModeHost.Compile(source, [library]));

		// Assert
		Assert.That(AppModeHost.GetMarkupFiles(result).Select(static file => file.HintName), Is.EqualTo(new[] { "Demo_SuperGauge_MarkupExtensions.g.cs" }));
		AppModeHost.AssertCalls(source, [library],
			("new UiLibrary.Gauge().Level(1)", "UiLibrary_Gauge_MarkupExtensions"),
			("new SuperGauge().Level(1)", "UiLibrary_Gauge_MarkupExtensions"),
			("new SuperGauge().Ticks(1)", "Demo_SuperGauge_MarkupExtensions"),
			("new Label().TextCenter()", "LabelExtensions"));
	}

	[Test]
	public void RepeatedAttributes_EmitOnce()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public partial class Card : ContentView
			{
				public int Depth { get; set; }
			}

			[GenerateMarkupExtensions]
			public partial class Card { }
			""",
			"[assembly: GenerateMarkupExtensions(typeof(Demo.Card))]\n[assembly: GenerateMarkupExtensions(typeof(Demo.Card))]");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Card().Depth(1)", "Demo_Card_MarkupExtensions"));
	}

	// Without a suffix, the second file name would stop the generator
	[Test]
	public void NamesThatDifferOnlyByCase_GetTheirOwnFiles()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Dial : ContentView
			{
				public int Depth { get; set; }
			}

			[GenerateMarkupExtensions]
			public class DIAL : ContentView
			{
				public int Depth { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new DIAL().Depth(1)", "Demo_DIAL_MarkupExtensions"),
			("new Dial().Depth(1)", "Demo_Dial_MarkupExtensions_2"));
	}

	[Test]
	public void LongTypeName_GetsAShorterFileName()
	{
		// Arrange
		var rowName = "Row" + new string('r', 250);
		var className = $"Demo_DataGridBase_x003C_Demo_{rowName}_x003E__MarkupExtensions";
		var source = AppModeHost.App(
			$$"""
			public class {{rowName}} { }

			public class DataGridBase<TRow> : ContentView
			{
				public double RowHeight { get; set; }
			}

			[GenerateMarkupExtensions]
			public class OrderGrid : DataGridBase<{{rowName}}> { }
			""");

		// Act
		var files = Generate(source);

		// Assert
		Assert.That(files, Has.Count.EqualTo(1));
		Assert.That(files[0].HintName, Has.Length.LessThan(220).And.Length.LessThan((className + ".g.cs").Length));
		AppModeHost.AssertCalls(source, ("new OrderGrid().RowHeight(1)", className));
	}

	// Generators don't see each other's output, so the type is unknown to Markup's generator
	[Test]
	public void PropertyTypeFromAnotherGenerator_IsSkipped()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Card : ContentView
			{
				public Status Status { get; set; }

				public Status? Previous { get; set; }

				public List<Status>? History { get; set; }

				public Status[]? Choices { get; set; }

				public int Kept { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source, new StatusGenerator().AsSourceGenerator(),
			("new Card().Status(Status.Ready)", null),
			("new Card().Previous(null)", null),
			("new Card().History(null)", null),
			("new Card().Choices(null)", null),
			("new Card().Kept(1)", "Demo_Card_MarkupExtensions"));
	}

	// The library was built before its dependency made the type an error, which no #pragma in generated code can suppress
	[Test]
	public void PropertyTypeThatBecameAnObsoleteError_IsSkipped()
	{
		// Arrange
		var oldWidgets = AppModeHost.CompileLibrary("Widgets", "namespace Widgets; public class Dial { }");
		var uiLibrary = AppModeHost.CompileLibrary("UiLibrary", AppModeHost.Usings +
			"""
			namespace UiLibrary;

			public class Card : ContentView
			{
				public Widgets.Dial? Dial { get; set; }

				public List<Widgets.Dial>? Dials { get; set; }

				public Widgets.Dial[]? Spares { get; set; }

				public int Depth { get; set; }
			}
			""", oldWidgets);
		var newWidgets = AppModeHost.CompileLibrary("Widgets", "namespace Widgets; [System.Obsolete(\"Gone\", true)] public class Dial { }");
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Card))]");

		// Act & Assert
		AppModeHost.AssertCalls(source, [uiLibrary, newWidgets],
			("new UiLibrary.Card().Dial(null)", null),
			("new UiLibrary.Card().Dials(null)", null),
			("new UiLibrary.Card().Spares(null)", null),
			("new UiLibrary.Card().Depth(1)", "UiLibrary_Card_MarkupExtensions"));
	}

	[Test]
	public void ReadOnlyCommandParameter_HasNoPair()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Card : ContentView
			{
				public ICommand? TapCommand { get; set; }

				public object? TapCommandParameter { get; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Card().TapCommand(null)", "Demo_Card_MarkupExtensions"),
			("new Card().TapCommand(null, 1)", null),
			("new Card().TapCommandParameter(1)", null));
	}

	[Test]
	public void CommandThatIsNotAnICommand_HasNoPair()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Card : ContentView
			{
				public string? VoiceCommand { get; set; }

				public object? VoiceCommandParameter { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Card().VoiceCommand(\"a\")", "Demo_Card_MarkupExtensions"),
			("new Card().VoiceCommandParameter(1)", "Demo_Card_MarkupExtensions"),
			("new Card().VoiceCommand(\"a\", 1)", null));
	}

	// Demo.My_Card and Demo.My.Card would both be Demo_My_Card without the doubled underscore
	[Test]
	public void UnderscoreAndDotInTypeNames_DoNotCollide()
	{
		// Arrange
		var source = AppModeHost.Usings +
			"""
			namespace Demo
			{
				[GenerateMarkupExtensions]
				public class My_Card : ContentView
				{
					public int Depth { get; set; }
				}
			}

			namespace Demo.My
			{
				[GenerateMarkupExtensions]
				public class Card : ContentView
				{
					public int Depth { get; set; }
				}
			}
			""";

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Demo.My_Card().Depth(1)", "Demo_My__Card_MarkupExtensions"),
			("new Demo.My.Card().Depth(1)", "Demo_My_Card_MarkupExtensions"));
	}

	// Markup's Bold() and Fill() take no value, and its Font() takes up to four, so none of them sets these properties
	[Test]
	public void MarkupMethodsThatDoNotTakeOneValue_DoNotCoverAProperty()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Card : ContentView
			{
				public bool Bold { get; set; }

				public bool Fill { get; set; }
			}

			[GenerateMarkupExtensions]
			public class Tag : Label
			{
				public string? Font { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Card().Bold(true)", "Demo_Card_MarkupExtensions"),
			("new Card().Fill(false)", "Demo_Card_MarkupExtensions"),
			("new Tag().Font(\"family\")", "Demo_Tag_MarkupExtensions"));
	}

	const string textControlDeclaration =
		"""
		[GenerateMarkupExtensions]
		public class Avatar : ContentView, IText
		{
			public string Text { get; set; } = "";

			public Color TextColor { get; set; } = Colors.Black;

			public Microsoft.Maui.Font Font { get; set; }

			public double CharacterSpacing { get; set; }

			public double FontSize { get; set; }
		}
		""";

	static string TextControl => AppModeHost.App(textControlDeclaration);

	static string AllowNullControls => AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public class Banner : ContentView
		{
			string title = "";

			[System.Diagnostics.CodeAnalysis.AllowNull]
			public string Title { get => title; set => title = value ?? ""; }

			public string Caption { get; set; } = "";
		}
		""",
		"[assembly: GenerateMarkupExtensions(typeof(CommunityToolkit.Maui.Views.RatingView))]");

	static IReadOnlyList<GeneratedSourceResult> Generate(string source)
	{
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));
		AppModeHost.AssertNoErrors(output);

		return AppModeHost.GetMarkupFiles(result);
	}

	static void AssertNothingIsEmitted(string source, params (string Call, string? ClassName)[] calls)
	{
		// Act
		var files = Generate(source);

		// Assert
		Assert.That(files, Is.Empty);
		AppModeHost.AssertCalls(source, calls);
	}

	static void AssertOnlyMethod(string methodName, string declarations, params (string Call, string? ClassName)[] calls)
	{
		// Arrange
		var source = AppModeHost.App(declarations);

		// Act
		var files = Generate(source);

		// Assert
		var methodNames = files.SelectMany(static file => file.SyntaxTree.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>())
			.Select(static method => method.Identifier.Text);
		Assert.That(methodNames, Is.EqualTo(new[] { methodName }));
		AppModeHost.AssertCalls(source, calls);
	}

	sealed class StatusGenerator : IIncrementalGenerator
	{
		public void Initialize(IncrementalGeneratorInitializationContext context) =>
			context.RegisterSourceOutput(context.CompilationProvider, static (output, _) => output.AddSource("Status.g.cs", "namespace Demo; public enum Status { Ready }"));
	}
}