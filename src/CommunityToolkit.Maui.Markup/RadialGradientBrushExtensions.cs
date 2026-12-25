namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="RadialGradientBrush"/>.</summary>
public static partial class RadialGradientBrushExtensions
{
	/// <summary>Sets <see cref="RadialGradientBrush.Center"/>, the position from which the gradient runs outward.</summary>
	/// <typeparam name="TRadialGradientBrush">The type of the <paramref name="radialGradientBrush"/>.</typeparam>
	/// <param name="radialGradientBrush">The brush to change.</param>
	/// <param name="x">The horizontal position: 0 is the left edge of the area and 1 is its right edge.</param>
	/// <param name="y">The vertical position: 0 is the top edge of the area and 1 is its bottom edge.</param>
	/// <returns>The same <paramref name="radialGradientBrush"/>, so calls chain.</returns>
	public static TRadialGradientBrush Center<TRadialGradientBrush>(this TRadialGradientBrush radialGradientBrush, double x, double y) where TRadialGradientBrush : RadialGradientBrush
	{
		radialGradientBrush.Center = new Point(x, y);
		return radialGradientBrush;
	}
}