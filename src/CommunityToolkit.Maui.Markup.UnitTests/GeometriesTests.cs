using CommunityToolkit.Maui.Markup.UnitTests.Base;
using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class GeometriesTests : BaseTestFixture
{
	[Test]
	public void Path_PathMarkup_CreatesItsFigures()
	{
		// Arrange
		// Act
		var geometry = Geometries.Path("M0,0 L10,5 Z M20,20 L30,30");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(geometry.Figures.Select(static figure => figure.StartPoint), Is.EqualTo(new[] { new Point(0, 0), new Point(20, 20) }));
			Assert.That(geometry.Figures.Select(static figure => figure.IsClosed), Is.EqualTo(new[] { true, false }));
		}
	}

	[Test]
	public void Path_EmptyText_HasNoFigures()
	{
		// Arrange
		// Act
		var geometry = Geometries.Path("");

		// Assert
		Assert.That(geometry.Figures, Is.Empty);
	}

	[Test]
	public void Path_Null_ThrowsArgumentNullException()
	{
		// Arrange
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Geometries.Path(null!));
	}

	[Test]
	public void Path_InvalidText_ThrowsFormatException()
	{
		// Arrange
		// Act & Assert
		Assert.Throws<FormatException>(() => Geometries.Path("not path markup"));
	}

	[Test]
	public void Path_FillRuleInTheText_IsIgnored()
	{
		// Arrange
		// Act
		var geometry = Geometries.Path("F1 M0,0 L10,5 Z");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(geometry.Figures, Has.Count.EqualTo(1));
			Assert.That(geometry.FillRule, Is.EqualTo(FillRule.EvenOdd));
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	[TestCase("sv-SE")]
	[TestCase("ar-SA")]
	public void Path_AnyCulture_ReadsTheSameNumbers(string cultureName)
	{
		// Arrange
		const string pathMarkup = "M10.5,2.25 L-3.75,1e2 Z";
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);

		// Act
		var geometry = Geometries.Path(pathMarkup);
		var path = new Path().DataFromMarkup(pathMarkup);
		var clipped = new Image().Clip(Geometries.Path(pathMarkup));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			foreach (var actual in new[] { geometry, path.Data, clipped.Clip })
			{
				var figure = (actual as PathGeometry)?.Figures.Single();
				Assert.That(figure?.StartPoint, Is.EqualTo(new Point(10.5, 2.25)));
				Assert.That((figure?.Segments.Single() as LineSegment)?.Point, Is.EqualTo(new Point(-3.75, 100)));
				Assert.That(figure?.IsClosed, Is.True);
			}
		}
	}

	[Test]
	public void Circle_CenterAndRadius_UsesTheRadiusTwice()
	{
		// Arrange
		// Act
		var circle = Geometries.Circle(new Point(3, 4), 5);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(circle.Center, Is.EqualTo(new Point(3, 4)));
			Assert.That(circle.RadiusX, Is.EqualTo(5));
			Assert.That(circle.RadiusY, Is.EqualTo(5));
		}
	}

	[Test]
	public void Group_Geometries_KeepsTheirOrderWithEvenOdd()
	{
		// Arrange
		var first = new RectangleGeometry();
		var second = new EllipseGeometry();

		// Act
		var group = Geometries.Group(first, second);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(group.Children, Is.EqualTo(new Geometry[] { first, second }));
			Assert.That(group.FillRule, Is.EqualTo(FillRule.EvenOdd));
		}
	}

	[Test]
	public void Group_FillRule_SetsIt()
	{
		// Arrange
		var child = new RectangleGeometry();

		// Act
		var group = Geometries.Group(FillRule.Nonzero, child);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(group.FillRule, Is.EqualTo(FillRule.Nonzero));
			Assert.That(group.Children, Is.EqualTo(new Geometry[] { child }));
		}
	}

	[Test]
	public void Figure_StartPointAndSegments_SetsBoth()
	{
		// Arrange
		var line = new LineSegment(new Point(5, 5));
		var arc = new ArcSegment();

		// Act
		var figure = Geometries.Figure(new Point(1, 2), line, arc);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(figure.StartPoint, Is.EqualTo(new Point(1, 2)));
			Assert.That(figure.Segments, Is.EqualTo(new PathSegment[] { line, arc }));
		}
	}
}
