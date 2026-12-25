using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class PathSegmentsTests : BaseTestFixture
{
	[Test]
	public void Arc_PointAndSize_UsesTheDefaultsOfMaui()
	{
		// Arrange
		var mauiDefaults = new ArcSegment();

		// Act
		var arc = PathSegments.Arc(new Point(1, 2), new Size(3, 4));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(arc.Point, Is.EqualTo(new Point(1, 2)));
			Assert.That(arc.Size, Is.EqualTo(new Size(3, 4)));
			Assert.That(arc.SweepDirection, Is.EqualTo(mauiDefaults.SweepDirection));
			Assert.That(arc.IsLargeArc, Is.EqualTo(mauiDefaults.IsLargeArc));
			Assert.That(arc.RotationAngle, Is.EqualTo(mauiDefaults.RotationAngle));
		}
	}

	[Test]
	public void Arc_EveryValue_SetsEachProperty()
	{
		// Arrange
		var mauiDefaults = new ArcSegment();

		// Act
		var arc = PathSegments.Arc(new Point(1, 2), new Size(3, 4), SweepDirection.Clockwise, true, 45);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(arc.Point, Is.EqualTo(new Point(1, 2)));
			Assert.That(arc.Size, Is.EqualTo(new Size(3, 4)));
			Assert.That(arc.SweepDirection, Is.EqualTo(SweepDirection.Clockwise).And.Not.EqualTo(mauiDefaults.SweepDirection));
			Assert.That(arc.IsLargeArc, Is.True);
			Assert.That(arc.RotationAngle, Is.EqualTo(45));
		}
	}
}
