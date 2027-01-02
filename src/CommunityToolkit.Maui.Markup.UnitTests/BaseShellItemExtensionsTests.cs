using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class BaseShellItemExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void IsVisible_False_HidesTheTab()
	{
		// Act
		var tabBar = new TabBar().Items(CreateContent("news"), CreateContent("admin").IsVisible(false));

		// Assert
		Assert.That(((IShellItemController)tabBar).GetItems().Select(static section => section.Title), Is.EqualTo(new[] { "news" }));
	}

	[Test]
	public async Task FlyoutItemIsVisible_False_HidesTheItemOnlyFromTheFlyout()
	{
		// Arrange
		var (start, hidden) = (CreateContent("start"), CreateContent("hidden").Route("hidden").FlyoutItemIsVisible(false));
		var shell = new Shell().Items(start, hidden);

		// Act
		await shell.GoToAsync("//hidden");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((IShellController)shell).GenerateFlyoutGrouping().SelectMany(static group => group), Is.EqualTo(new[] { start }));
			Assert.That(shell.CurrentPage.Title, Is.EqualTo("hidden page"));
		}
	}

	[Test]
	public void Title_DerivedShellItems_KeepTheirType()
	{
		// Act
		var tabBar = new DerivedTabBar().Title("tabs").FlyoutDisplayOptions(FlyoutDisplayOptions.AsMultipleItems);
		var tab = new DerivedTab().Title("tab").BadgeText("1");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(tabBar, Is.InstanceOf<DerivedTabBar>());
			Assert.That(tab, Is.InstanceOf<DerivedTab>());
			Assert.That((tabBar.Title, tab.Title), Is.EqualTo(("tabs", "tab")));
		}
	}

	[Test]
	public async Task Route_BeforeOrAfterItems_OpensTheItem([Values] bool isRouteSetFirst)
	{
		// Arrange
		var target = CreateContent("target");
		var shell = new Shell().Items(CreateContent("start"));

		// Act
		if (isRouteSetFirst)
		{
			shell.Items(new TabBar().Items(target.Route("target-route")));
		}
		else
		{
			shell.Items(new TabBar().Items(target));
			target.Route("target-route");
		}

		await shell.GoToAsync("//target-route");

		// Assert
		Assert.That(shell.CurrentPage.Title, Is.EqualTo("target page"));
	}

	[Test]
	public async Task Route_TurkishOrAzerbaijaniCulture_IsUnchangedAndOpensTheItem([Values("tr-TR", "az-Latn-AZ")] string cultureName, [Values("ISIK", "iI", "ıİ")] string route)
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		var shell = new Shell().Items(CreateContent("start"), new TabBar().Items(CreateContent("target").Route(route)));

		// Act
		await shell.GoToAsync($"//{route}");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(shell.CurrentItem.CurrentItem.CurrentItem.Route, Is.EqualTo(route));
			Assert.That(shell.CurrentPage.Title, Is.EqualTo("target page"));
		}
	}

	[Test]
	public void Route_Null_ThrowsArgumentNullException()
	{
		// Act & Assert
		var exception = Assert.Throws<ArgumentNullException>(static () => new Tab().Route(null!));
		Assert.That(exception.ParamName, Is.EqualTo("route"));
	}

	[Test]
	public void Route_SecondContentWithTheSameRoute_ThrowsAsInMaui()
	{
		// Arrange
		var second = CreateContent("second");
		_ = new Tab().Items(CreateContent("first").Route("same"), second);

		// Act & Assert
		Assert.Throws<ArgumentException>(() => second.Route("same"));
	}

	[Test]
	public void Route_DerivedShellItems_KeepTheirType()
	{
		// Act
		var content = new DerivedShellContent().Route("content");
		var tab = new DerivedTab().Route("tab");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(content, Is.InstanceOf<DerivedShellContent>());
			Assert.That(tab, Is.InstanceOf<DerivedTab>());
			Assert.That((content.Route, tab.Route), Is.EqualTo(("content", "tab")));
		}
	}

	static ShellContent CreateContent(string title) => new ShellContent().Title(title).Content(new ContentPage { Title = $"{title} page" });

	sealed class DerivedTabBar : TabBar;

	sealed class DerivedShellContent : ShellContent;

	sealed class DerivedTab : Tab;
}