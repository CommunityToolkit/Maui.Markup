using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ShellItemExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void Items_TabsContentsAndPages_AreAddedInOrder()
	{
		// Arrange
		var tabBar = new TabBar().Items(CreateContent("first"));
		string[] titles = ["fourth", "fifth"];

		// Act
		tabBar.Items(new Tab().Title("second"), new ContentPage { Title = "third" }).Items([.. titles.Select(CreateContent)]);

		// Assert
		Assert.That(tabBar.Items.Select(static section => section.Title), Is.EqualTo(new[] { "first", "second", "third", "fourth", "fifth" }));
	}

	[Test]
	public void CurrentItem_AfterItems_ShowsTheTab()
	{
		// Arrange
		var second = new Tab().Items(CreateContent("second"));
		var tabBar = new TabBar().Items(CreateContent("first"), second);
		var shell = new Shell().Items(tabBar);

		// Act
		tabBar.CurrentItem(second);

		// Assert
		Assert.That(shell.CurrentPage.Title, Is.EqualTo("second page"));
	}

	[Test]
	public void CurrentItem_Null_ThrowsArgumentNullException()
	{
		// Act & Assert
		var exception = Assert.Throws<ArgumentNullException>(static () => new TabBar().CurrentItem(null!));
		Assert.That(exception.ParamName, Is.EqualTo("currentItem"));
	}

	[Test]
	public void Items_DerivedTabBar_KeepsItsType()
	{
		// Arrange
		var tab = new Tab();

		// Act
		var tabBar = new DerivedTabBar().Items(tab).CurrentItem(tab);

		// Assert
		Assert.That(tabBar, Is.InstanceOf<DerivedTabBar>());
	}

	static ShellContent CreateContent(string title) => new ShellContent().Title(title).Content(new ContentPage { Title = $"{title} page" });

	sealed class DerivedTabBar : TabBar;
}