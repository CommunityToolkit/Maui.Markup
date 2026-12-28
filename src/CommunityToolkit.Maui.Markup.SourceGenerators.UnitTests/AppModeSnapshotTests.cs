using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class AppModeSnapshotTests
{
	[Test]
	public void SettablePropertiesOfAControlInSource_GetAMethodEach()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Badge : View
			{
				public static readonly BindableProperty CountProperty = BindableProperty.Create(nameof(Count), typeof(int), typeof(Badge), 0);

				public int Count
				{
					get => (int)GetValue(CountProperty);
					set => SetValue(CountProperty, value);
				}

				public bool IsRound { get; set; }

				public Color? Accent { get; set; }

				public string Caption { get; set; } = "";
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyBadge : Badge { }",
			("new Badge().Count(1)", "Demo_Badge_MarkupExtensions"),
			("new Badge().IsRound(true)", "Demo_Badge_MarkupExtensions"),
			("new Badge().Accent(Colors.Red)", "Demo_Badge_MarkupExtensions"),
			("new Badge().Caption(\"a\")", "Demo_Badge_MarkupExtensions"),
			("new MyBadge().Count(1)", "Demo_Badge_MarkupExtensions"),
			("new MyBadge().IsRound(true)", "Demo_Badge_MarkupExtensions"),
			("new MyBadge().Accent(Colors.Red)", "Demo_Badge_MarkupExtensions"),
			("new MyBadge().Caption(\"a\")", "Demo_Badge_MarkupExtensions"));
	}

	[Test]
	public void InheritedPropertiesOfANonMauiBase_GetMethodsForTheBase()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class ChipBase : ContentView
			{
				public string Caption { get; set; } = "";
			}

			[GenerateMarkupExtensions]
			public class Chip : ChipBase
			{
				public double Elevation { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyChip : Chip { }",
			("new Chip().Caption(\"a\")", "Demo_ChipBase_MarkupExtensions"),
			("new MyChip().Caption(\"a\")", "Demo_ChipBase_MarkupExtensions"),
			("new Chip().Elevation(1)", "Demo_Chip_MarkupExtensions"),
			("new MyChip().Elevation(1)", "Demo_Chip_MarkupExtensions"));
	}

	[Test]
	public void ClosedGenericBase_GetsMethodsForTheClosedType()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class DataGridBase<TRow> : View
			{
				public TRow? SelectedRow { get; set; }

				public IList<TRow> Rows { get; set; } = [];

				public double RowSpacing { get; set; }
			}

			[GenerateMarkupExtensions]
			public class OrderGrid : DataGridBase<string>
			{
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyOrderGrid : OrderGrid { }",
			("new OrderGrid().SelectedRow(\"a\")", "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions"),
			("new OrderGrid().Rows(new List<string>())", "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions"),
			("new OrderGrid().RowSpacing(1)", "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions"),
			("new MyOrderGrid().SelectedRow(\"a\")", "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions"),
			("new MyOrderGrid().Rows(new List<string>())", "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions"),
			("new MyOrderGrid().RowSpacing(1)", "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions"));
	}

	[Test]
	public void SealedControl_IsNotGeneric()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public sealed class Dot : View
			{
				public double Radius { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source,
			("new Dot().Radius(1)", "Demo_Dot_MarkupExtensions"));
	}

	[Test]
	public void KeywordNames_AreEscaped()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Lock : View
			{
				public string? Default { get; set; }

				public string? Event { get; set; }

				public string? Class { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyLock : Lock { }",
			("new Lock().Default(\"a\")", "Demo_Lock_MarkupExtensions"),
			("new Lock().Event(\"a\")", "Demo_Lock_MarkupExtensions"),
			("new Lock().Class(@class: \"a\")", "Demo_Lock_MarkupExtensions"),
			("new MyLock().Default(\"a\")", "Demo_Lock_MarkupExtensions"),
			("new MyLock().Event(\"a\")", "Demo_Lock_MarkupExtensions"),
			("new MyLock().Class(@class: \"a\")", "Demo_Lock_MarkupExtensions"));
	}

	[Test]
	public void CommandPair_HasThreeMethods()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class SearchView : View
			{
				public ICommand? Command { get; set; }

				public object? CommandParameter { get; set; }

				public ICommand? ClearCommand { get; set; }

				public bool ClearCommandParameter { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MySearchView : SearchView { }",
			("new SearchView().Command(null)", "Demo_SearchView_MarkupExtensions"),
			("new SearchView().Command(null, 1)", "Demo_SearchView_MarkupExtensions"),
			("new SearchView().CommandParameter(1)", "Demo_SearchView_MarkupExtensions"),
			("new SearchView().ClearCommand(null)", "Demo_SearchView_MarkupExtensions"),
			("new SearchView().ClearCommand(null, false)", "Demo_SearchView_MarkupExtensions"),
			("new SearchView().ClearCommandParameter(true)", "Demo_SearchView_MarkupExtensions"),
			("new MySearchView().Command(null)", "Demo_SearchView_MarkupExtensions"),
			("new MySearchView().Command(null, 1)", "Demo_SearchView_MarkupExtensions"),
			("new MySearchView().CommandParameter(1)", "Demo_SearchView_MarkupExtensions"),
			("new MySearchView().ClearCommand(null)", "Demo_SearchView_MarkupExtensions"),
			("new MySearchView().ClearCommand(null, false)", "Demo_SearchView_MarkupExtensions"),
			("new MySearchView().ClearCommandParameter(true)", "Demo_SearchView_MarkupExtensions"));
	}

	[Test]
	public void BindablePropertyAttributeOnAPartialProperty_GetsAMethod()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public partial class Ribbon : View
			{
				[CommunityToolkit.Maui.BindableProperty]
				public partial string Title { get; set; }
			}

			// Stands for the implementation that CommunityToolkit.Maui's generator writes
			public partial class Ribbon
			{
				public partial string Title { get => ""; set { } }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyRibbon : Ribbon { }",
			("new Ribbon().Title(\"a\")", "Demo_Ribbon_MarkupExtensions"),
			("new MyRibbon().Title(\"a\")", "Demo_Ribbon_MarkupExtensions"));
	}

	[Test]
	public void NestedControl_GetsAClassNamedAfterItsFullName()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public static class Controls
			{
				[GenerateMarkupExtensions]
				internal class Inner : View
				{
					public int Depth { get; set; }
				}
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "internal class MyInner : Controls.Inner { }",
			("new Controls.Inner().Depth(1)", "Demo_Controls_Inner_MarkupExtensions"),
			("new MyInner().Depth(1)", "Demo_Controls_Inner_MarkupExtensions"));
	}

	[Test]
	public void FloatProperty_TakesADouble()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Sketch : View
			{
				public float LineWidth { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MySketch : Sketch { }",
			("new Sketch().LineWidth(2.5)", "Demo_Sketch_MarkupExtensions"),
			("new MySketch().LineWidth(2.5)", "Demo_Sketch_MarkupExtensions"));
	}

	[Test]
	public void ObliviousReferenceType_BecomesNullable()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			#nullable disable
			[GenerateMarkupExtensions]
			public class Legacy : View
			{
				public string Caption { get; set; }

				public IList<string> Items { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyLegacy : Legacy { }",
			("new Legacy().Caption(null)", "Demo_Legacy_MarkupExtensions"),
			("new Legacy().Items(null)", "Demo_Legacy_MarkupExtensions"),
			("new MyLegacy().Caption(null)", "Demo_Legacy_MarkupExtensions"),
			("new MyLegacy().Items(null)", "Demo_Legacy_MarkupExtensions"));
	}

	[Test]
	public void SupportedOSPlatform_IsCopied()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
			public class Haptics : View
			{
				[System.Runtime.Versioning.SupportedOSPlatform("ios17.0")]
				[System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
				public double Sharpness { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyHaptics : Haptics { }",
			("new Haptics().Sharpness(1)", "Demo_Haptics_MarkupExtensions"),
			("new MyHaptics().Sharpness(1)", "Demo_Haptics_MarkupExtensions"));
	}

	// DocumentationMode.None is how an app without GenerateDocumentationFile is compiled
	[TestCase(DocumentationMode.None)]
	[TestCase(DocumentationMode.Diagnose)]
	public void DocComment_OfTheProperty_IsUsed(DocumentationMode documentationMode)
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Documented : View
			{
				/// <summary>Gets or sets the caption. This is a bindable property.</summary>
				public string? Caption { get; set; }

				/// <summary>
				/// Gets or set the radius
				/// of each <see cref="Documented"/>.
				/// </summary>
				public double Radius { get; set; }

				/// <summary>Specifies the sides &amp; corners.</summary>
				[System.ComponentModel.Category("Layout")]
				public int Sides { get; set; }

				/// <summary>Not <closed></summary>
				public int Broken { get; set; }

				// Not a documentation comment
				public int Plain { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source, documentationMode);
		AppModeHost.AssertCalls(source + "public class MyDocumented : Documented { }",
			("new Documented().Caption(\"a\")", "Demo_Documented_MarkupExtensions"),
			("new Documented().Radius(1)", "Demo_Documented_MarkupExtensions"),
			("new Documented().Sides(1)", "Demo_Documented_MarkupExtensions"),
			("new Documented().Broken(1)", "Demo_Documented_MarkupExtensions"),
			("new Documented().Plain(1)", "Demo_Documented_MarkupExtensions"),
			("new MyDocumented().Caption(\"a\")", "Demo_Documented_MarkupExtensions"),
			("new MyDocumented().Radius(1)", "Demo_Documented_MarkupExtensions"),
			("new MyDocumented().Sides(1)", "Demo_Documented_MarkupExtensions"),
			("new MyDocumented().Broken(1)", "Demo_Documented_MarkupExtensions"),
			("new MyDocumented().Plain(1)", "Demo_Documented_MarkupExtensions"));
	}

	[TestCase(DocumentationMode.None)]
	[TestCase(DocumentationMode.Diagnose)]
	public void DocComment_OfAnotherDeclaration_IsNotUsed(DocumentationMode documentationMode)
	{
		// Arrange
		var parseOptions = GeneratorTestHost.ParseOptions.WithDocumentationMode(documentationMode);
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Card : View
			{
			#if WINDOWS
				/// <summary>The tint.</summary>
				public Color? Tint { get; set; }
			#endif
				/// <summary>The corner radius.</summary>
				public int Corner { get; set; }

			#if WINDOWS
				/// <summary>The glow.</summary>
				public Color? Glow { get; set; }
			#endif
				public int Elevation { get; set; }

				/// <summary>The old size.</summary>
				// public int Size { get; set; }

				/// <summary>The depth.</summary>
				public int Depth { get; set; }
			}
			""");

		// Act
		var generated = AppModeHost.Generate(source, parseOptions: parseOptions);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Does.Contain("<summary>Sets <see cref=\"global::Demo.Card.Corner\"/>. The corner radius.</summary>"));
			Assert.That(generated, Does.Contain("<summary>Sets <see cref=\"global::Demo.Card.Elevation\"/>.</summary>"));
			Assert.That(generated, Does.Contain("<summary>Sets <see cref=\"global::Demo.Card.Depth\"/>. The depth.</summary>"));
		}
	}

	[Test]
	public void AssemblyAttributeForCommunityToolkitExpander_GetsItsMethods()
	{
		// Arrange
		var source = AppModeHost.App(
			"",
			"[assembly: GenerateMarkupExtensions(typeof(CommunityToolkit.Maui.Views.Expander))]");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source + "public class MyExpander : CommunityToolkit.Maui.Views.Expander { }",
			("new CommunityToolkit.Maui.Views.Expander().Command(null)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().Command(null, 1)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().CommandParameter(1)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().Direction(default(CommunityToolkit.Maui.Core.ExpandDirection))", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().ExpansionController(null)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().Header(new Label())", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().IsExpanded(true)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new MyExpander().Command(null)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new MyExpander().Command(null, 1)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new MyExpander().CommandParameter(1)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new MyExpander().Direction(default(CommunityToolkit.Maui.Core.ExpandDirection))", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new MyExpander().ExpansionController(null)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new MyExpander().Header(new Label())", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new MyExpander().IsExpanded(true)", "CommunityToolkit_Maui_Views_Expander_MarkupExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().IsExpanded()", null),
			("new CommunityToolkit.Maui.Views.Expander().Content(new Label())", "ContentViewExtensions"),
			("new CommunityToolkit.Maui.Views.Expander().HandleHeaderTapped(default(Action<TappedEventArgs>))", null));
	}

	[Test]
	public void TemplateProperty_AlsoTakesALambda()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class CardList : ContentView
			{
				public DataTemplate? CardTemplate { get; set; }
			}

			[GenerateMarkupExtensions]
			public class FancyCardList : CardList
			{
				public new DataTemplate? CardTemplate { get; set; }
			}
			""");

		// Act & Assert
		AssertSnapshot(source);
		AppModeHost.AssertCalls(source,
			("new CardList().CardTemplate(() => new Label())", "Demo_CardList_MarkupExtensions"),
			("new CardList().CardTemplate(new DataTemplate(typeof(Label)))", "Demo_CardList_MarkupExtensions"),
			("new CardList().CardTemplate(null)", "Demo_CardList_MarkupExtensions"),
			("new FancyCardList().CardTemplate(() => new Label())", "Demo_CardList_MarkupExtensions"),
			("new FancyCardList().CardTemplate(null)", "Demo_CardList_MarkupExtensions"));
	}

	// Markup's ItemTemplateSelector takes a function, so it doesn't set an app's own selector property
	[Test]
	public void SelectorProperty_NextToMarkupsMethodOfTheSameName_GetsItsSetter()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class CardList : CollectionView
			{
				public DataTemplateSelector? ItemTemplateSelector { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new CardList().ItemTemplateSelector((DataTemplateSelector?)null)", "Demo_CardList_MarkupExtensions"),
			("new CardList().ItemTemplateSelector((string text) => new DataTemplate(typeof(Label)))", "ItemsViewExtensions"));
	}

	static void AssertSnapshot(string source, DocumentationMode documentationMode = DocumentationMode.Parse, [System.Runtime.CompilerServices.CallerMemberName] string testName = "") =>
		Snapshot.AssertMatches($"AppMode/{testName}.txt", AppModeHost.Generate(source, parseOptions: GeneratorTestHost.ParseOptions.WithDocumentationMode(documentationMode)));
}