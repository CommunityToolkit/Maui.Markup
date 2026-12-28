using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class MenuItemExtensionsTests : BaseMarkupTestFixture<ToolbarItem>
{
	[Test]
	public void Command_WithAParameter_CanExecuteNeverSeesNull()
	{
		// Arrange
		var parameters = new List<object?>();
		var command = new Command<object?>(static _ => { }, parameter =>
		{
			parameters.Add(parameter);
			return true;
		});

		// Act
		Bindable.Command(command, "draft");

		// Assert
		Assert.That(parameters, Is.Not.Empty.And.All.EqualTo("draft"));
	}

	[Test]
	public void Source_ToolbarItem_SetsTheIcon()
	{
		// Act
		Bindable.Source("add.png");

		// Assert
		Assert.That((Bindable.IconImageSource as FileImageSource)?.File, Is.EqualTo("add.png"));
	}

	[Test]
	public void IconImageSource_Null_ClearsTheIcon()
	{
		// Arrange
		Bindable.IconImageSource("add.png");
		Assume.That(Bindable.IconImageSource, Is.Not.Null);

		// Act
		Bindable.IconImageSource(null);

		// Assert
		Assert.That(Bindable.IconImageSource, Is.Null);
	}

	[Test]
	public void BadgeText_TurkishCulture_KeepsEveryI()
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");

		// Act
		Bindable.BadgeText("iIıİ");

		// Assert
		Assert.That(Bindable.BadgeText, Is.EqualTo("iIıİ"));
	}
}