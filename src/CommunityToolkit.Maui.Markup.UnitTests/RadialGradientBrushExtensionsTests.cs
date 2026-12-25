using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(RadialGradientBrush))]
[TestFixture(typeof(DerivedCenterBrush))]
class RadialGradientBrushExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : RadialGradientBrush, new()
{
	[Test]
	public void Center_XAndY_SetsThePoint()
	{
		// Arrange
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Center(0.25, 0.75), (RadialGradientBrush.CenterProperty, new Point(0.25, 0.75)));
		Assert.That(actual, Is.SameAs(Bindable));
	}
}

class RadialGradientBrushExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromRadialGradientBrush()
	{
		// Arrange
		var control = new DerivedCenterBrush();

		// Act
		DerivedCenterBrush actual = control.Center(0.25, 0.75);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.Center, Is.EqualTo(new Point(0.25, 0.75)));
		}
	}
}

class DerivedCenterBrush : RadialGradientBrush;
