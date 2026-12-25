using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(LinearGradientBrush))]
[TestFixture(typeof(DerivedPointsBrush))]
class LinearGradientBrushExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : LinearGradientBrush, new()
{
	[Test]
	public void StartPoint_XAndY_SetsThePoint()
	{
		// Arrange
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.StartPoint(0.25, 0.5), (LinearGradientBrush.StartPointProperty, new Point(0.25, 0.5)));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void EndPoint_XAndY_SetsThePoint()
	{
		// Arrange
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.EndPoint(0.75, 0.125), (LinearGradientBrush.EndPointProperty, new Point(0.75, 0.125)));
		Assert.That(actual, Is.SameAs(Bindable));
	}
}

class LinearGradientBrushExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromLinearGradientBrush()
	{
		// Arrange
		var control = new DerivedPointsBrush();

		// Act
		DerivedPointsBrush actual = control.StartPoint(0.25, 0.5).EndPoint(0.75, 0.125);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.StartPoint, Is.EqualTo(new Point(0.25, 0.5)));
			Assert.That(actual.EndPoint, Is.EqualTo(new Point(0.75, 0.125)));
		}
	}
}

class DerivedPointsBrush : LinearGradientBrush;
