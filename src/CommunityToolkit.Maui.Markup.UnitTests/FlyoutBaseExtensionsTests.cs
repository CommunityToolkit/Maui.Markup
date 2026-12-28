using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class FlyoutBaseExtensionsTests : BaseMarkupTestFixture<Label>
{
	[Test]
	public void ContextFlyout_Menu_SetsTheMenu()
	{
		// Arrange
		var menu = new MenuFlyout();

		// Act
		Bindable.ContextFlyout(menu);

		// Assert
		Assert.That(FlyoutBase.GetContextFlyout(Bindable), Is.SameAs(menu));
	}

	[Test]
	public void ContextFlyout_SecondMenu_ReplacesTheFirst()
	{
		// Arrange
		var menu = new MenuFlyout();
		Bindable.ContextFlyout(new MenuFlyout());

		// Act
		Bindable.ContextFlyout(menu);

		// Assert
		Assert.That(FlyoutBase.GetContextFlyout(Bindable), Is.SameAs(menu));
	}

	[Test]
	public void ContextFlyout_Null_RemovesTheMenu()
	{
		// Arrange
		Bindable.ContextFlyout(new MenuFlyout());

		// Act
		Bindable.ContextFlyout(null);

		// Assert
		Assert.That(FlyoutBase.GetContextFlyout(Bindable), Is.Null);
	}

	[Test]
	public void SupportDerivedFromVisualElement()
	{
		// Arrange
		var button = new Button();

		// Act
		Button actual = button.ContextFlyout(new MenuFlyout()).ContextFlyout(null);

		// Assert
		Assert.That(actual, Is.SameAs(button));
	}
}