using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class RoundRectangleExtensionsTests : BaseMarkupTestFixture<RoundRectangle>
{
	[Test]
	public void CornerRadius_OneRadius_SetsEveryCorner()
	{
		// Arrange
		// Act
		var actual = Bindable.CornerRadius(12);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.CornerRadius.TopLeft, Is.EqualTo(12));
			Assert.That(Bindable.CornerRadius.TopRight, Is.EqualTo(12));
			Assert.That(Bindable.CornerRadius.BottomLeft, Is.EqualTo(12));
			Assert.That(Bindable.CornerRadius.BottomRight, Is.EqualTo(12));
		}
	}

	[Test]
	public void CornerRadius_FourRadii_KeepsTheOrder()
	{
		// Arrange
		// Act
		var actual = Bindable.CornerRadius(1, 2, 3, 4);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.CornerRadius.TopLeft, Is.EqualTo(1));
			Assert.That(Bindable.CornerRadius.TopRight, Is.EqualTo(2));
			Assert.That(Bindable.CornerRadius.BottomLeft, Is.EqualTo(3));
			Assert.That(Bindable.CornerRadius.BottomRight, Is.EqualTo(4));
		}
	}
}