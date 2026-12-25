using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class PathExtensionsTests : BaseMarkupTestFixture<Path>
{
	[Test]
	public void DataFromMarkup_PathMarkup_SetsData()
	{
		// Arrange
		// Act
		var actual = Bindable.DataFromMarkup("M1,2 L3,4 L5,6");

		// Assert
		var figure = (Bindable.Data as PathGeometry)?.Figures.Single();
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(figure?.StartPoint, Is.EqualTo(new Point(1, 2)));
			Assert.That(figure?.Segments.Cast<LineSegment>().Select(static segment => segment.Point), Is.EqualTo(new[] { new Point(3, 4), new Point(5, 6) }));
		}
	}

	[Test]
	public void DataFromMarkup_Null_ThrowsArgumentNullException()
	{
		// Arrange
		var data = new RectangleGeometry();
		Bindable.Data = data;

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.DataFromMarkup(null!));
		Assert.That(Bindable.Data, Is.SameAs(data));
	}

	[Test]
	public void DataFromMarkup_InvalidText_ThrowsFormatException()
	{
		// Arrange
		var data = new RectangleGeometry();
		Bindable.Data = data;

		// Act & Assert
		Assert.Throws<FormatException>(() => Bindable.DataFromMarkup("not path markup"));
		Assert.That(Bindable.Data, Is.SameAs(data));
	}
}
