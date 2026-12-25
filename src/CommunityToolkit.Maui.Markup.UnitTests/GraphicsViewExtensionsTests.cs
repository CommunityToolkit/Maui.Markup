using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(GraphicsView))]
[TestFixture(typeof(DerivedDrawingView))]
class GraphicsViewExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : GraphicsView, new()
{
	[Test]
	public void Draw_Lambda_RunsWithTheCanvasAndTheRectangle()
	{
		// Arrange
		using var canvas = new PictureCanvas(0, 0, 10, 10);
		var rectangle = new RectF(1, 2, 3, 4);
		var draws = new List<(ICanvas Canvas, RectF Rectangle)>();
		var actual = Bindable.Draw((drawnCanvas, drawnRectangle) => draws.Add((drawnCanvas, drawnRectangle)));

		// Act
		Bindable.Drawable.Draw(canvas, rectangle);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(draws, Is.EqualTo(new[] { ((ICanvas)canvas, rectangle) }));
		}
	}

	[Test]
	public void Draw_Null_ThrowsArgumentNullException()
	{
		// Arrange
		var drawable = Bindable.Drawable;

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.Draw(null!));
		Assert.That(Bindable.Drawable, Is.SameAs(drawable));
	}
}

class GraphicsViewExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromGraphicsView()
	{
		// Arrange
		var control = new DerivedDrawingView();

		// Act
		DerivedDrawingView actual = control.Draw(static (canvas, rectangle) => canvas.DrawRectangle(rectangle));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.Drawable, Is.Not.Null);
		}
	}
}

class DerivedDrawingView : GraphicsView;
