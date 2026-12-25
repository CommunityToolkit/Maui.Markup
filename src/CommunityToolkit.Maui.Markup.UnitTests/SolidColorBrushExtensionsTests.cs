using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(SolidColorBrush))]
[TestFixture(typeof(DerivedColorBrush))]
class SolidColorBrushExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : SolidColorBrush, new()
{
	[Test]
	public void Color_Value_SetsIt()
	{
		// Arrange
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Color(Colors.Red), (SolidColorBrush.ColorProperty, Colors.Red));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void Color_Null_ThrowsArgumentNullException()
	{
		// Arrange
		Bindable.Color = Colors.Red;

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.Color(null!));
		Assert.That(Bindable.Color, Is.EqualTo(Colors.Red));
	}
}

class SolidColorBrushExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromSolidColorBrush()
	{
		// Arrange
		var control = new DerivedColorBrush();

		// Act
		DerivedColorBrush actual = control.Color(Colors.Red);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.Color, Is.EqualTo(Colors.Red));
		}
	}
}

class DerivedColorBrush : SolidColorBrush;
