using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class MenuBarItemExtensionsTests : BaseMarkupTestFixture<MenuBarItem>
{
	[Test]
	public void Text_SetsTheText()
	{
		// Act & Assert
		TestPropertiesSet(menuBarItem => menuBarItem.Text("File"), (MenuBarItem.TextProperty, "File"));
	}

	[Test]
	public void Text_Null_ThrowsArgumentNullException()
	{
		// Arrange
		string? text = null;

		// Act & Assert
#nullable disable
		Assert.That(() => Bindable.Text(text), Throws.ArgumentNullException);
#nullable restore
	}

	[Test]
	public void Text_TurkishCulture_KeepsEveryI()
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");

		// Act
		Bindable.Text("File iIıİ");

		// Assert
		Assert.That(Bindable.Text, Is.EqualTo("File iIıİ"));
	}

	[Test]
	public void SupportDerivedFromMenuBarItem()
	{
		// Arrange
		var menu = new DerivedMenuBarItem();

		// Act
		DerivedMenuBarItem actual = menu.Text("File").IsEnabled(false).Priority(1);

		// Assert
		Assert.That(actual, Is.SameAs(menu));
	}

	sealed class DerivedMenuBarItem : MenuBarItem;
}