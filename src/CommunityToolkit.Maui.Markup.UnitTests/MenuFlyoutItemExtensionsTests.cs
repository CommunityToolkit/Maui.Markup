using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class MenuFlyoutItemExtensionsTests : BaseMarkupTestFixture<MenuFlyoutItem>
{
	[Test]
	public void KeyboardAccelerator_CalledTwice_AddsBothShortcuts()
	{
		// Act
		Bindable.KeyboardAccelerator(KeyboardAcceleratorModifiers.Ctrl, "N").KeyboardAccelerator("F5");

		// Assert
		Assert.That(GetShortcuts(), Is.EqualTo(new[] { (KeyboardAcceleratorModifiers.Ctrl, "N"), (KeyboardAcceleratorModifiers.None, "F5") }));
	}

	[Test]
	public void KeyboardAccelerator_CombinedModifiers_KeepsThemAll()
	{
		// Act
		Bindable.KeyboardAccelerator(KeyboardAcceleratorModifiers.Ctrl | KeyboardAcceleratorModifiers.Shift, "N");

		// Assert
		Assert.That(GetShortcuts(), Is.EqualTo(new[] { (KeyboardAcceleratorModifiers.Ctrl | KeyboardAcceleratorModifiers.Shift, "N") }));
	}

	[TestCase("tr-TR", "i")]
	[TestCase("tr-TR", "I")]
	[TestCase("az-Latn-AZ", "i")]
	[TestCase("az-Latn-AZ", "I")]
	public void KeyboardAccelerator_TurkicCulture_KeepsTheKey(string culture, string key)
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);

		// Act
		Bindable.KeyboardAccelerator(KeyboardAcceleratorModifiers.Ctrl, key).KeyboardAccelerator(key);

		// Assert
		Assert.That(Bindable.KeyboardAccelerators.Select(static accelerator => accelerator.Key), Is.EqualTo(new[] { key, key }));
	}

	[Test]
	public void KeyboardAccelerators_CalledTwice_AppendsInOrderAndSkipsNull()
	{
		// Arrange
		var first = new KeyboardAccelerator { Key = "A" };
		var second = new KeyboardAccelerator { Key = "B" };
		var third = new KeyboardAccelerator { Key = "C" };

		// Act
		Bindable.KeyboardAccelerators(first, null, second).KeyboardAccelerators(third);

		// Assert
		Assert.That(Bindable.KeyboardAccelerators, Is.EqualTo(new[] { first, second, third }));
	}

	[Test]
	public void SupportDerivedFromMenuFlyoutItem()
	{
		// Arrange
		var item = new MenuFlyoutSubItem();

		// Act
		MenuFlyoutSubItem actual = item.KeyboardAccelerator(KeyboardAcceleratorModifiers.Ctrl, "N").KeyboardAccelerator("F5").KeyboardAccelerators(new KeyboardAccelerator());

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(item));
			Assert.That(actual.KeyboardAccelerators, Has.Count.EqualTo(3));
		}
	}

	IEnumerable<(KeyboardAcceleratorModifiers, string?)> GetShortcuts()
		=> Bindable.KeyboardAccelerators.Select(static accelerator => (accelerator.Modifiers, accelerator.Key));
}