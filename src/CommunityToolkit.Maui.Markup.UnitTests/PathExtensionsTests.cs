using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class PathExtensionsTests : BaseMarkupTestFixture<Path>
{
	[Test]
	public void Data_Geometry_SetsThatGeometry()
	{
		// Arrange
		var geometry = new RectangleGeometry();

		// Act
		Bindable.Data(geometry);

		// Assert
		Assert.That(Bindable.Data, Is.SameAs(geometry));
	}

	[Test]
	public void Data_NullLiteral_ClearsData()
	{
		// Arrange
		Bindable.Data = new RectangleGeometry();

		// Act
		Bindable.Data(null);

		// Assert
		Assert.That(Bindable.Data, Is.Null);
	}

	[Test]
	public void Data_DefaultLiteral_ClearsData()
	{
		// Arrange
		Bindable.Data = new RectangleGeometry();

		// Act
		Bindable.Data(default);

		// Assert
		Assert.That(Bindable.Data, Is.Null);
	}

	[Test]
	public void Data_PathMarkup_SetsData()
	{
		// Arrange
		// Act
		var actual = Bindable.Data("M1,2 L3,4 L5,6");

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
	public void Data_NullText_ThrowsArgumentNullException()
	{
		// Arrange
		var data = new RectangleGeometry();
		Bindable.Data = data;
		string? pathMarkup = null;

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.Data(pathMarkup!));
		Assert.That(Bindable.Data, Is.SameAs(data));
	}

	[Test]
	public void Data_InvalidText_ThrowsFormatException()
	{
		// Arrange
		var data = new RectangleGeometry();
		Bindable.Data = data;

		// Act & Assert
		Assert.Throws<FormatException>(() => Bindable.Data("not path markup"));
		Assert.That(Bindable.Data, Is.SameAs(data));
	}
}