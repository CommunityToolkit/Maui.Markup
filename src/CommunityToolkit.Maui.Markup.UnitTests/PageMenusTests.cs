using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class PageMenusTests : BaseMarkupTestFixture<ContentPage>
{
	[Test]
	public void MenuBarItems_CalledTwice_AppendsInOrder()
	{
		// Arrange
		var first = new MenuBarItem { Text = "File" };
		var second = new MenuBarItem { Text = "Edit" };
		var third = new MenuBarItem { Text = "View" };

		// Act
		Bindable.MenuBarItems(first, second).MenuBarItems(third);

		// Assert
		// Titles, because NUnit compares menus as collections, so that two empty ones are equal
		Assert.That(Bindable.MenuBarItems.Select(static menuBarItem => menuBarItem.Text), Is.EqualTo(new[] { "File", "Edit", "View" }));
	}

	[Test]
	public void ToolbarItems_CalledTwice_AppendsInOrder()
	{
		// Arrange
		var first = new ToolbarItem();
		var second = new ToolbarItem();
		var third = new ToolbarItem();

		// Act
		Bindable.ToolbarItems(first, second).ToolbarItems(third);

		// Assert
		Assert.That(Bindable.ToolbarItems, Is.EqualTo(new[] { first, second, third }));
	}

	[TestCase(true, 2)]
	[TestCase(false, 1)]
	public void ToolbarItems_ConditionBetweenTwoLists_AddsTheChosenList(bool isAdmin, int expectedCount)
	{
		// Arrange
		var saveItem = new ToolbarItem();
		var deleteItem = new ToolbarItem();

		// Act
		Bindable.ToolbarItems(isAdmin ? [saveItem, deleteItem] : [saveItem]);

		// Assert
		Assert.That(Bindable.ToolbarItems, Has.Count.EqualTo(expectedCount));
	}

	[Test]
	public void ToolbarItems_ItemWithABoundText_ReadsThePagesViewModel()
	{
		// Arrange
		var toolbarItem = new ToolbarItem().Bind(MenuItem.TextProperty, static (ViewModel viewModel) => viewModel.SaveText);
		Bindable.BindingContext = new ViewModel("Save");

		// Act
		Bindable.ToolbarItems(toolbarItem);

		// Assert
		Assert.That(toolbarItem.Text, Is.EqualTo("Save"));
	}

	[Test]
	public void SupportDerivedFromPage()
	{
		// Arrange
		var page = new DerivedContentPage();

		// Act
		DerivedContentPage actual = page.MenuBarItems(new MenuBarItem()).ToolbarItems(new ToolbarItem());

		// Assert
		Assert.That(actual, Is.SameAs(page));
	}

	sealed record ViewModel(string SaveText);
}