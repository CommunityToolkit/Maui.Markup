using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(GraphicsView))]
[TestFixture(typeof(DerivedDrawingView))]
class GraphicsViewExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : GraphicsView, new()
{
	[Test]
	public void Drawable_Lambda_RunsWithTheCanvasAndTheRectangle()
	{
		// Arrange
		using var canvas = new PictureCanvas(0, 0, 10, 10);
		var rectangle = new RectF(1, 2, 3, 4);
		var draws = new List<(ICanvas Canvas, RectF Rectangle)>();
		var actual = Bindable.Drawable((drawnCanvas, drawnRectangle) => draws.Add((drawnCanvas, drawnRectangle)));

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
	public void Drawable_NullDelegate_ThrowsArgumentNullException()
	{
		// Arrange
		var drawable = Bindable.Drawable;
		Action<ICanvas, RectF>? draw = null;

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.Drawable(draw!));
		Assert.That(Bindable.Drawable, Is.SameAs(drawable));
	}

	[Test]
	public void Drawable_MethodGroup_RunsTheMethod()
	{
		// Arrange
		using var canvas = new PictureCanvas(0, 0, 10, 10);
		var source = new CountingDrawable();

		// Act
		Bindable.Drawable(source.Draw);
		Bindable.Drawable.Draw(canvas, new RectF(1, 2, 3, 4));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Drawable, Is.Not.SameAs(source));
			Assert.That(source.DrawCount, Is.EqualTo(1));
		}
	}

	[Test]
	public void Drawable_Drawable_SetsThatDrawable()
	{
		// Arrange
		var drawable = new CountingDrawable();

		// Act
		Bindable.Drawable(drawable);

		// Assert
		Assert.That(Bindable.Drawable, Is.SameAs(drawable));
	}

	[Test]
	public void Drawable_NullLiteral_ClearsDrawable()
	{
		// Arrange
		Bindable.Drawable = new CountingDrawable();

		// Act
		Bindable.Drawable(null);

		// Assert
		Assert.That(Bindable.Drawable, Is.Null);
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
		DerivedDrawingView actual = control.Drawable(static (canvas, rectangle) => canvas.DrawRectangle(rectangle));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.Drawable, Is.Not.Null);
		}
	}
}

class DerivedDrawingView : GraphicsView;

sealed class CountingDrawable : IDrawable
{
	public int DrawCount { get; private set; }

	public void Draw(ICanvas canvas, RectF dirtyRect) => DrawCount++;
}