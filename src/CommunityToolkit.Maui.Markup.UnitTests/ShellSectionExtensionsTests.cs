using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ShellSectionExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void Items_ContentsAndPages_AreAddedInOrder()
	{
		// Arrange
		var tab = new Tab().Items(CreateContent("first"));
		string[] titles = ["third", "fourth"];

		// Act
		tab.Items(new ContentPage { Title = "second" }).Items([.. titles.Select(CreateContent)]);

		// Assert
		Assert.That(tab.Items.Select(static content => ((Page)content.Content).Title), Is.EqualTo(new[] { "first page", "second", "third page", "fourth page" }));
	}

	[Test]
	public void CurrentItem_AfterItems_ShowsTheContent()
	{
		// Arrange
		var second = CreateContent("second");
		var tab = new Tab().Items(CreateContent("first"), second);
		var shell = new Shell().Items(new TabBar().Items(tab));

		// Act
		tab.CurrentItem(second);

		// Assert
		Assert.That(shell.CurrentPage.Title, Is.EqualTo("second page"));
	}

	[Test]
	public void CurrentItem_Null_ThrowsArgumentNullException()
	{
		// Act & Assert
		var exception = Assert.Throws<ArgumentNullException>(static () => new Tab().CurrentItem(null!));
		Assert.That(exception.ParamName, Is.EqualTo("currentItem"));
	}

	[Test]
	public void Items_DerivedTab_KeepsItsType()
	{
		// Arrange
		var content = CreateContent("a");

		// Act
		var tab = new DerivedTab().Items(content).CurrentItem(content);

		// Assert
		Assert.That(tab, Is.InstanceOf<DerivedTab>());
	}

	static ShellContent CreateContent(string title) => new ShellContent().Title(title).Content(new ContentPage { Title = $"{title} page" });

	sealed class DerivedTab : Tab;
}