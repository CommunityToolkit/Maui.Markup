using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TransformsTests : BaseTestFixture
{
	[Test]
	public void Group_ScaleThenMove_AppliesThemInOrder()
	{
		// Arrange
		var scale = new ScaleTransform(2, 2);
		var move = new TranslateTransform(10, 0);

		// Act
		var group = Transforms.Group(scale, move);

		// Assert
		Assert.That(group.Value.Transform(new Point(1, 1)), Is.EqualTo(new Point(12, 2)));
	}

	[Test]
	public void Matrix_SixNumbers_SetsTheMatrix()
	{
		// Arrange
		// Act
		var transform = Transforms.Matrix(1, 2, 3, 4, 5, 6);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(transform.Matrix.M11, Is.EqualTo(1));
			Assert.That(transform.Matrix.M12, Is.EqualTo(2));
			Assert.That(transform.Matrix.M21, Is.EqualTo(3));
			Assert.That(transform.Matrix.M22, Is.EqualTo(4));
			Assert.That(transform.Matrix.OffsetX, Is.EqualTo(5));
			Assert.That(transform.Matrix.OffsetY, Is.EqualTo(6));
		}
	}

	[Test]
	public void Matrix_Value_SetsTheMatrix()
	{
		// Arrange
		var matrix = new Matrix(6, 5, 4, 3, 2, 1);

		// Act
		var transform = Transforms.Matrix(matrix);

		// Assert
		Assert.That(transform.Matrix, Is.EqualTo(matrix));
	}
}
