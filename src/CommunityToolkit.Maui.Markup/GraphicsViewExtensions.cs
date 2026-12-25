using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="GraphicsView"/>.</summary>
public static partial class GraphicsViewExtensions
{
	/// <summary>Draws the content of the graphics view with a method or lambda, instead of a class that implements <see cref="IDrawable"/>. Sets <see cref="GraphicsView.Drawable"/>.</summary>
	/// <remarks><paramref name="draw"/> runs every time the view is drawn, and reads the current values of the variables it uses. A change to one of them doesn't draw the view again: call <see cref="GraphicsView.Invalidate"/> after the change.</remarks>
	/// <typeparam name="TGraphicsView">The type of the <paramref name="graphicsView"/>.</typeparam>
	/// <param name="graphicsView">The graphics view to change.</param>
	/// <param name="draw">Draws on the canvas. The rectangle is the area to draw, in device-independent units: <c>.Drawable((canvas, dirtyRect) => canvas.DrawEllipse(dirtyRect))</c>.</param>
	/// <returns>The same <paramref name="graphicsView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="draw"/> is null.</exception>
	// Drawable(null) keeps meaning the generated setter, which this overload would otherwise make ambiguous
	[OverloadResolutionPriority(-1)]
	public static TGraphicsView Drawable<TGraphicsView>(this TGraphicsView graphicsView, Action<ICanvas, RectF> draw) where TGraphicsView : GraphicsView
	{
		ArgumentNullException.ThrowIfNull(draw);

		graphicsView.Drawable = new DelegateDrawable(draw);
		return graphicsView;
	}

	sealed class DelegateDrawable(Action<ICanvas, RectF> draw) : IDrawable
	{
		public void Draw(ICanvas canvas, RectF dirtyRect) => draw(canvas, dirtyRect);
	}
}