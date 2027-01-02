using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ObjectInitializerVerifier;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Which calls build a Shell. The items of a Shell can be pages, which .NET MAUI converts to the item that its list takes.</summary>
[TestFixture]
public class ObjectInitializerShellTests
{
	const string pages = """

		class NewsPage : ContentPage;
		class SettingsPage : ContentPage;
		class AppShell : Shell { public string Tag { get; set; } = ""; }
		class AccountTab : Tab { public new string Route { get; set; } = ""; }
		""";

	[Test]
	public async Task Fix_ItemsOfShell_PassesPagesAndItemsAsTheyAre()
	{
		// Arrange
		const string before = """
			class V
			{
				Shell A(ShellContent news, ShellContent settings) => new Shell().Items([|new TabBar|] { Title = "Main", Items = { news, settings } });
				TabBar B() => [|new TabBar|] { Items = { new NewsPage(), new SettingsPage() } };
				Tab C() => [|new Tab|] { Title = "Home", Icon = "home.png", Items = { [|new ShellContent|] { Title = "News" }, new SettingsPage() } };
				FlyoutItem D(Tab tab) => [|new FlyoutItem|]
				{
					Title = "Main",
					FlyoutDisplayOptions = FlyoutDisplayOptions.AsMultipleItems,
					Items =
					{
						tab,
						new ShellContent().Title("News"),
						new SettingsPage()
					}
				};
				Shell E(TabBar tabBar, MenuItem help) => [|new Shell|] { FlyoutBehavior = FlyoutBehavior.Flyout, Items = { tabBar, new NewsPage(), help } };
			}
			""" + pages;
		const string after = """
			class V
			{
				Shell A(ShellContent news, ShellContent settings) => new Shell().Items(new TabBar().Title("Main").Items(news, settings));
				TabBar B() => new TabBar().Items(new NewsPage(), new SettingsPage());
				Tab C() => new Tab().Title("Home").Icon("home.png").Items(new ShellContent().Title("News"), new SettingsPage());
				FlyoutItem D(Tab tab) => new FlyoutItem()
					.Title("Main")
					.FlyoutDisplayOptions(FlyoutDisplayOptions.AsMultipleItems)
					.Items(
						tab,
						new ShellContent().Title("News"),
						new SettingsPage());
				Shell E(TabBar tabBar, MenuItem help) => new Shell().FlyoutBehavior(FlyoutBehavior.Flyout).Items(tabBar, new NewsPage(), help);
			}
			""" + pages;

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ShellContent_UsesRouteAndContentMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				ShellContent A() => [|new ShellContent|] { Title = "News", Icon = "news.png", Route = "news", ContentTemplate = new DataTemplate(typeof(NewsPage)) };
				ShellContent B() => [|new ShellContent|] { Content = new NewsPage() };
				ShellContent C(Page page) => [|new ShellContent|] { Route = "a", Content = page };
				ShellContent D(NewsPage? page) => [|new ShellContent|] { Content = page };
				ShellContent E(bool isAdmin) => [|new ShellContent|] { Content = isAdmin ? new NewsPage() : null };
				Tab F() => [|new Tab|] { Route = "home", Items = { new NewsPage() } };
				ShellContent G() => [|new ShellContent|]
				{
					Route = "article",
					QueryParameters = { [|new ShellContentQueryParameter|] { Name = "id", Value = 5 } },
					MenuItems = { new MenuItem().Text("Help") }
				};
			}
			""" + pages;
		const string after = """
			class V
			{
				ShellContent A() => new ShellContent().Title("News").Icon("news.png").Route("news").ContentTemplate(new DataTemplate(typeof(NewsPage)));
				ShellContent B() => new ShellContent().Content(new NewsPage());
				ShellContent C(Page page) => new ShellContent().Route("a").Content(page);
				ShellContent D(NewsPage? page) => new ShellContent().Content(page);
				ShellContent E(bool isAdmin) => new ShellContent().Content(isAdmin ? new NewsPage() : null);
				Tab F() => new Tab().Route("home").Items(new NewsPage());
				ShellContent G() => new ShellContent()
					.Route("article")
					.QueryParameters(new ShellContentQueryParameter().Name("id").Value(5))
					.MenuItems(new MenuItem().Text("Help"));
			}
			""" + pages;

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ItemsAfterMemberWithoutMethod_MovesOnlyTheItems()
	{
		// Arrange
		const string before = """
			class V
			{
				AppShell A(TabBar tabBar) => [|new AppShell|] { Tag = "main", Items = { tabBar, new NewsPage() } };
				AccountTab B() => [|new AccountTab|] { Route = "account", Items = { new NewsPage() } };
			}
			""" + pages;
		const string after = """
			class V
			{
				AppShell A(TabBar tabBar) => new AppShell { Tag = "main" }.Items(tabBar, new NewsPage());
				AccountTab B() => new AccountTab { Route = "account" }.Items(new NewsPage());
			}
			""" + pages;

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_SearchHandlerAndBackButtonBehavior_UsesTheMethodNamedAfterEachProperty()
	{
		// Arrange
		const string before = """
			class V
			{
				SearchHandler A() => [|new SearchHandler|] { Placeholder = "Search", ShowsResults = true, Query = "a" };
				BackButtonBehavior B(System.Windows.Input.ICommand cancel) => [|new BackButtonBehavior|] { Command = cancel, TextOverride = "Cancel" };
				ContentPage C() => new NewsPage().ShellSearchHandler([|new SearchHandler|] { Placeholder = "Search" });
			}
			""" + pages;
		const string after = """
			class V
			{
				SearchHandler A() => new SearchHandler().Placeholder("Search").ShowsResults(true).Query("a");
				BackButtonBehavior B(System.Windows.Input.ICommand cancel) => new BackButtonBehavior().Command(cancel).TextOverride("Cancel");
				ContentPage C() => new NewsPage().ShellSearchHandler(new SearchHandler().Placeholder("Search"));
			}
			""" + pages;

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	// Content(Page?) can't take these values
	[TestCase("new ShellContent { Content = page }", "object page")]
	[TestCase("new ShellContent { Content = new Label() }", "")]
	[TestCase("new ShellContent { Content = \"text\" }", "")]
	[TestCase("new ShellContent { Content = services.GetService(typeof(NewsPage)) }", "IServiceProvider services")]
	[TestCase("new ShellContent { Content = isAdmin ? new NewsPage() : new SettingsPage() }", "bool isAdmin")]
	[TestCase("new ShellContent { Title = \"News\", Content = page }", "object page")]
	public async Task Analyze_ContentOfShellContentIsNotAPage_ReportsNothing(string creation, string parameters)
	{
		// Arrange
		var code = $"class V {{ ShellContent A({parameters}) => {creation}; }}{pages}";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	// Route() sets a Shell item's BaseShellItem.Route, not a property that the app calls Route too
	[TestCase("new AccountTab { Route = \"account\" }")]
	[TestCase("new Breadcrumb { Route = \"account\" }")]
	[TestCase("new DetailPage { Route = \"account\" }")]
	public async Task Analyze_AppsOwnRouteProperty_ReportsNothing(string creation)
	{
		// Arrange
		var code = $$"""
			class V { object A() => {{creation}}; }
			class DetailPage : ContentPage { public string Route { get; set; } = ""; }
			class Breadcrumb : ContentView
			{
				public static readonly BindableProperty RouteProperty = BindableProperty.Create(nameof(Route), typeof(string), typeof(Breadcrumb));
				public string Route { get => (string)GetValue(RouteProperty); set => SetValue(RouteProperty, value); }
			}
			{{pages}}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}
}