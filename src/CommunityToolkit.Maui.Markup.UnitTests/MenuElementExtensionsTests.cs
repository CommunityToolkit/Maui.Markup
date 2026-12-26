using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(MenuBarItem))]
[TestFixture(typeof(MenuFlyoutSubItem))]
[TestFixture(typeof(MenuFlyout))]
class MenuElementExtensionsTests<TMenu> : BaseTestFixture where TMenu : Element, IList<IMenuElement>, new()
{
	[Test]
	public void Items_CalledTwice_AppendsInOrder()
	{
		// Arrange
		var menu = new TMenu();
		var first = new MenuFlyoutItem();
		var separator = new MenuFlyoutSeparator();
		var subItem = new MenuFlyoutSubItem();
		var last = new MenuFlyoutItem();

		// Act
		var actual = menu.Items(first, separator).Items(subItem, last);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(menu));
			Assert.That(menu.ToList(), Is.EqualTo(new IMenuElement[] { first, separator, subItem, last }));
		}
	}

	[TestCase(true, 2)]
	[TestCase(false, 1)]
	public void Items_ConditionBetweenTwoLists_AddsTheChosenList(bool isAdmin, int expectedCount)
	{
		// Arrange
		var menu = new TMenu();
		var openItem = new MenuFlyoutItem();
		var deleteItem = new MenuFlyoutItem();

		// Act
		menu.Items(isAdmin ? [openItem, deleteItem] : [openItem]);

		// Assert
		Assert.That(menu, Has.Count.EqualTo(expectedCount));
	}
}

class MenuElementExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void Items_DerivedMenuBarItem_ReturnsTheDerivedType()
	{
		// Arrange
		var menu = new DerivedMenuBarItem();

		// Act
		DerivedMenuBarItem actual = menu.Items(new MenuFlyoutItem()).Items(new MenuFlyoutItem());

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(menu));
			Assert.That(actual, Has.Count.EqualTo(2));
		}
	}

	[Test]
	public void Items_ItemInASubmenu_InheritsTheBindingContext()
	{
		// Arrange
		var viewModel = new object();
		var item = new MenuFlyoutItem();

		// Act
		new MenuBarItem { BindingContext = viewModel }.Items(new MenuFlyoutSubItem().Items(item));

		// Assert
		Assert.That(item.BindingContext, Is.SameAs(viewModel));
	}

	sealed class DerivedMenuBarItem : MenuBarItem;
}