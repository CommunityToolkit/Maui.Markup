using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ObjectInitializerVerifier;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>MCTM007 and its fix on windows, title bars, toolbar items and menus.</summary>
[TestFixture]
public class ObjectInitializerWindowTests
{
	[Test]
	public async Task Fix_Window_KeepsTheOrder()
	{
		// Arrange
		const string before = """
			class V
			{
				Window A(Page page) => [|new Window|](page) { Title = "Notes", Width = 1100, Height = 720, MinimumWidth = 600, MinimumHeight = 400, MaximumWidth = 2000, MaximumHeight = 1500, X = 10, Y = 20 };
				Window B(Page page) => [|new Window|](page)
				{
					Title = "Notes",
					Width = 1100,
					MinimumWidth = 600,
					TitleBar = [|new TitleBar|]
					{
						Icon = "app.png",
						Title = "Notes",
						Subtitle = null!,
						Content = [|new SearchBar|] { Placeholder = "Search" },
						TrailingContent = [|new Label|] { Text = "x" },
						PassthroughElements = { new Label(), new Label() }
					}
				};
				Window C(Page page) => [|new Window|] { Page = page, FlowDirection = FlowDirection.RightToLeft, IsMaximizable = false };
			}
			""";
		const string after = """
			class V
			{
				Window A(Page page) => new Window(page).Title("Notes").Width(1100).Height(720).MinWidth(600).MinHeight(400).MaxWidth(2000).MaxHeight(1500).X(10).Y(20);
				Window B(Page page) => new Window(page)
					.Title("Notes")
					.Width(1100)
					.MinWidth(600)
					.TitleBar(new TitleBar()
						.Icon("app.png")
						.Title("Notes")
						.Subtitle(null!)
						.Content(new SearchBar().Placeholder("Search"))
						.TrailingContent(new Label().Text("x"))
						.PassthroughElements(new Label(), new Label()));
				Window C(Page page) => new Window().Page(page).FlowDirection(FlowDirection.RightToLeft).IsMaximizable(false);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_MenusAndToolbarItems_KeepsTheOrder()
	{
		// Arrange
		const string before = """
			class V
			{
				ToolbarItem A(System.Windows.Input.ICommand save) => [|new ToolbarItem|] { Text = "Save", Order = ToolbarItemOrder.Primary, Priority = 1, IconImageSource = "save.png", Command = save, CommandParameter = "draft", IsEnabled = false, BadgeText = "3", BadgeColor = Colors.Red };
				MenuFlyoutItem B() => [|new MenuFlyoutItem|] { Text = "New", KeyboardAccelerators = { [|new KeyboardAccelerator|] { Modifiers = KeyboardAcceleratorModifiers.Ctrl, Key = "N" } } };
				ContentPage C() => [|new ContentPage|] { ToolbarItems = { new ToolbarItem(), new ToolbarItem() }, MenuBarItems = { [|new MenuBarItem|] { Text = "File", IsEnabled = false, Priority = 2 } } };
				MenuFlyout D() => new MenuFlyout { [|new MenuFlyoutItem|] { Text = "Copy" }, new MenuFlyoutSeparator() };
				MenuBarItem E() => new MenuBarItem { [|new MenuFlyoutItem|] { Text = "Copy" } };
				MenuItem F() => new MenuItem { Text = "Delete", IsDestructive = true };
				ContentPage G() => new ContentPage { Visual = VisualMarker.Default, ToolbarItems = { new ToolbarItem() } };
				ContentPage H() => [|new ContentPage|] { Visual = VisualMarker.Default, ToolbarItems = { new ToolbarItem() }, Content = new Label() };
				SwipeItem I() => new SwipeItem { Text = "Delete", BackgroundColor = Colors.Red, IconImageSource = "x.png" };
			}
			""";
		const string after = """
			class V
			{
				ToolbarItem A(System.Windows.Input.ICommand save) => new ToolbarItem().Text("Save").Order(ToolbarItemOrder.Primary).Priority(1).IconImageSource("save.png").Command(save).CommandParameter("draft").IsEnabled(false).BadgeText("3").BadgeColor(Colors.Red);
				MenuFlyoutItem B() => new MenuFlyoutItem().Text("New").KeyboardAccelerators(new KeyboardAccelerator().Modifiers(KeyboardAcceleratorModifiers.Ctrl).Key("N"));
				ContentPage C() => new ContentPage().ToolbarItems(new ToolbarItem(), new ToolbarItem()).MenuBarItems(new MenuBarItem().Text("File").IsEnabled(false).Priority(2));
				MenuFlyout D() => new MenuFlyout { new MenuFlyoutItem().Text("Copy"), new MenuFlyoutSeparator() };
				MenuBarItem E() => new MenuBarItem { new MenuFlyoutItem().Text("Copy") };
				MenuItem F() => new MenuItem { Text = "Delete", IsDestructive = true };
				ContentPage G() => new ContentPage { Visual = VisualMarker.Default, ToolbarItems = { new ToolbarItem() } };
				ContentPage H() => new ContentPage { Visual = VisualMarker.Default }.ToolbarItems(new ToolbarItem()).Content(new Label());
				SwipeItem I() => new SwipeItem { Text = "Delete", BackgroundColor = Colors.Red, IconImageSource = "x.png" };
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Analyze_AppControlWithItsOwnMinimumWidth_ReportsNothing()
	{
		// Arrange
		const string members = """

			class Chart : ContentView { public double MinimumWidth { get; set; } }
			class Resizable : ContentView { public double MinimumWidth { get; set; } }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Chart_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0.0.0")]
					public static TChart MinimumWidth<TChart>(this TChart chart, double minimumWidth) where TChart : Chart { chart.MinimumWidth = minimumWidth; return chart; }
				}
			}
			""";
		const string code = """
			class V
			{
				Chart A() => new Chart { MinimumWidth = 5 };
				Resizable B() => new Resizable { MinimumWidth = 5 };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code + members);
	}
}