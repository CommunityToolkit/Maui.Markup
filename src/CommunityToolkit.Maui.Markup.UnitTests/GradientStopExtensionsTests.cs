using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(GradientStop))]
[TestFixture(typeof(DerivedColorStop))]
class GradientStopExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : GradientStop, new()
{
	[Test]
	public void Color_Value_SetsIt()
	{
		// Arrange
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Color(Colors.Red), (GradientStop.ColorProperty, Colors.Red));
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

class GradientStopExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromGradientStop()
	{
		// Arrange
		var control = new DerivedColorStop();

		// Act
		DerivedColorStop actual = control.Color(Colors.Red);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.Color, Is.EqualTo(Colors.Red));
		}
	}
}

class DerivedColorStop : GradientStop;
