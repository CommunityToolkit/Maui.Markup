using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class MultiPageExtensionsTests : BaseTestFixture
{
	[Test]
	public void Children_SecondCall_AppendsInOrder()
	{
		// Arrange
		Page first = new ContentPage(), second = new NavigationPage(new ContentPage()), third = new ContentPage();
		var tabbedPage = new TabbedPage().Children(first, second);

		// Act
		var result = tabbedPage.Children(third);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(tabbedPage));
			Assert.That(tabbedPage.Children, Is.EqualTo(new[] { first, second, third }));
		}
	}

	[Test]
	public void Children_NullEntries_SkipsThem()
	{
		// Arrange
		Page first = new ContentPage(), second = new ContentPage();
		var tabbedPage = new TabbedPage();

		// Act
		tabbedPage.Children(null, first, null, second);

		// Assert
		Assert.That(tabbedPage.Children, Is.EqualTo(new[] { first, second }));
	}

	[Test]
	public void Children_SpreadList_AddsEveryPage()
	{
		// Arrange
		string[] titles = ["Inbox", "Sent"];
		var tabbedPage = new TabbedPage();

		// Act
		tabbedPage.Children([.. titles.Select(static title => new ContentPage().Title(title))]);

		// Assert
		Assert.That(tabbedPage.Children.Select(static page => page.Title), Is.EqualTo(titles));
	}

	[Test]
	public void Children_TabbedPageSubclass_ReturnsTheSubclass()
	{
		// Arrange
		var tabs = new MainTabs();

		// Act
		MainTabs result = tabs.Children(new ContentPage()).BarTextColor(Colors.Red);

		// Assert
		Assert.That(result, Is.SameAs(tabs));
	}

	[Test]
	public void ItemsSource_AfterChildren_ReplacesThePages()
	{
		// Arrange
		var addedPage = new ContentPage();
		var tabbedPage = new TabbedPage().Children(addedPage);

		// Act
		tabbedPage.ItemsSource(new[] { "Inbox", "Sent" });

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(tabbedPage.Children.Select(static page => page.Title), Is.EqualTo(new[] { "Inbox", "Sent" }));
			Assert.That(tabbedPage.Children, Has.No.Member(addedPage));
		}
	}

	[Test]
	public void Children_AfterItemsSource_ThrowsNotSupportedException()
	{
		// Arrange
		var tabbedPage = new TabbedPage().ItemsSource(new[] { "Inbox" });

		// Act & Assert
		Assert.That(() => tabbedPage.Children(new ContentPage()), Throws.TypeOf<NotSupportedException>());
	}

	[Test]
	public void Children_AfterItemsSourceNull_AddsThePages()
	{
		// Arrange
		var tabbedPage = new TabbedPage().ItemsSource(new[] { "Inbox", "Sent" }).ItemsSource(null);
		var page = new ContentPage();

		// Act
		tabbedPage.Children(page);

		// Assert
		Assert.That(tabbedPage.Children, Is.EqualTo(new[] { page }));
	}

	[Test]
	public void CurrentPage_AfterChildren_SelectsThePage()
	{
		// Arrange
		Page first = new ContentPage(), second = new ContentPage();
		var tabbedPage = new TabbedPage();

		// Act
		tabbedPage.Children(first, second).CurrentPage(second);

		// Assert
		Assert.That(tabbedPage.CurrentPage, Is.SameAs(second));
	}

	[Test]
	public void CurrentPage_BeforeChildren_ShowsTheFirstPage()
	{
		// Arrange
		Page first = new ContentPage(), second = new ContentPage();
		var tabbedPage = new TabbedPage();

		// Act
		tabbedPage.CurrentPage(second).Children(first, second);

		// Assert
		Assert.That(tabbedPage.CurrentPage, Is.SameAs(first));
	}

	[Test]
	public void ItemTemplate_ItemsSource_CreatesAPageForEachItem()
	{
		// Arrange
		string[] items = ["Inbox", "Sent", "Drafts"];
		var tabbedPage = new TabbedPage();

		// Act
		tabbedPage.ItemTemplate(new DataTemplate(static () => new ContentPage())).ItemsSource(items);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(tabbedPage.Children, Has.Count.EqualTo(3).And.All.InstanceOf<ContentPage>());
			Assert.That(tabbedPage.Children.Select(static page => page.BindingContext), Is.EqualTo(items));
		}
	}

	[Test]
	public void SelectedItem_Item_ShowsItsPage()
	{
		// Arrange
		string[] items = ["Inbox", "Sent", "Drafts"];
		var tabbedPage = new TabbedPage().ItemTemplate(new DataTemplate(static () => new ContentPage())).ItemsSource(items);

		// Act
		tabbedPage.SelectedItem(items[2]);

		// Assert
		Assert.That(tabbedPage.CurrentPage.BindingContext, Is.EqualTo(items[2]));
	}

	sealed class MainTabs : TabbedPage;
}