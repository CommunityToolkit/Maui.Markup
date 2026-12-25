using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class PolylineExtensionsTests : BaseMarkupTestFixture<Polyline>
{
	[Test]
	public void Points_Points_ReplacesTheOldOnes()
	{
		// Arrange
		Bindable.Points = new PointCollection([new Point(9, 9)]);

		// Act
		var actual = Bindable.Points(new Point(1, 2), new Point(3, 4));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.Points, Is.EqualTo(new[] { new Point(1, 2), new Point(3, 4) }));
		}
	}

	[Test]
	public void Points_NoPoints_SetsAnEmptyCollection()
	{
		// Arrange
		Bindable.Points = new PointCollection([new Point(9, 9)]);

		// Act
		Bindable.Points();

		// Assert
		Assert.That(Bindable.Points, Is.Not.Null.And.Empty);
	}

	[Test]
	public void Points_NullArray_ThrowsArgumentNullException()
	{
		// Arrange
		Bindable.Points(new Point(1, 2));

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.Points((Point[])null!));
		Assert.That(Bindable.Points, Is.EqualTo(new[] { new Point(1, 2) }));
	}

	[Test]
	public void Points_NullCollection_ClearsThePoints()
	{
		// Arrange
		Bindable.Points(new Point(1, 2));

		// Act
		Bindable.Points((PointCollection?)null);

		// Assert
		Assert.That(Bindable.Points, Is.Null);
	}
}
