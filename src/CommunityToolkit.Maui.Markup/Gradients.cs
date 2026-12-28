namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates gradient brushes with evenly spaced colors.</summary>
/// <remarks>
/// <para>For colors that aren't evenly spaced, use <see cref="GradientBrushExtensions.GradientStop"/>: <c>new LinearGradientBrush().GradientStop(Colors.White, 0).GradientStop(Colors.Blue, 0.8)</c>.</para>
/// <para>One color fills the whole brush. Without colors, the brush has no gradient stops.</para>
/// </remarks>
public static class Gradients
{
	/// <summary>Creates a gradient along the line between two points.</summary>
	/// <param name="startPoint">The position of the first color, where (0, 0) is the top left corner of the area and (1, 1) is its bottom right corner.</param>
	/// <param name="endPoint">The position of the last color, where (0, 0) is the top left corner of the area and (1, 1) is its bottom right corner.</param>
	/// <param name="colors">The colors, evenly spaced from the start to the end. To pass a list, spread it: <c>[.. colors]</c>.</param>
	/// <returns>A new brush.</returns>
	/// <exception cref="ArgumentNullException">One of the colors is null.</exception>
	public static LinearGradientBrush Linear(Point startPoint, Point endPoint, params ReadOnlySpan<Color> colors) => new(CreateGradientStops(colors), startPoint, endPoint);

	/// <summary>Creates a gradient from left to right.</summary>
	/// <param name="colors">The colors, evenly spaced from left to right. To pass a list, spread it: <c>[.. colors]</c>.</param>
	/// <returns>A new brush.</returns>
	/// <exception cref="ArgumentNullException">One of the colors is null.</exception>
	public static LinearGradientBrush Horizontal(params ReadOnlySpan<Color> colors) => Linear(new Point(0, 0), new Point(1, 0), colors);

	/// <summary>Creates a gradient from top to bottom.</summary>
	/// <param name="colors">The colors, evenly spaced from top to bottom. To pass a list, spread it: <c>[.. colors]</c>.</param>
	/// <returns>A new brush.</returns>
	/// <exception cref="ArgumentNullException">One of the colors is null.</exception>
	public static LinearGradientBrush Vertical(params ReadOnlySpan<Color> colors) => Linear(new Point(0, 0), new Point(0, 1), colors);

	/// <summary>Creates a gradient that runs outward from a point.</summary>
	/// <remarks>In an area that isn't square, the platform decides whether the gradient is a circle or an ellipse.</remarks>
	/// <param name="center">The position of the first color, where (0, 0) is the top left corner of the area and (1, 1) is its bottom right corner.</param>
	/// <param name="radius">The distance from the center to the last color, as a fraction of the size of the area: 0.5 reaches from the middle to the edges.</param>
	/// <param name="colors">The colors, evenly spaced from the center outward. To pass a list, spread it: <c>[.. colors]</c>.</param>
	/// <returns>A new brush.</returns>
	/// <exception cref="ArgumentNullException">One of the colors is null.</exception>
	public static RadialGradientBrush Radial(Point center, double radius, params ReadOnlySpan<Color> colors) => new(CreateGradientStops(colors), center, radius);

	/// <summary>Creates a gradient that runs outward from the middle of the area to its edges.</summary>
	/// <remarks>In an area that isn't square, the platform decides whether the gradient is a circle or an ellipse.</remarks>
	/// <param name="colors">The colors, evenly spaced from the middle outward. To pass a list, spread it: <c>[.. colors]</c>.</param>
	/// <returns>A new brush.</returns>
	/// <exception cref="ArgumentNullException">One of the colors is null.</exception>
	public static RadialGradientBrush Radial(params ReadOnlySpan<Color> colors) => new(CreateGradientStops(colors));

	static GradientStopCollection CreateGradientStops(ReadOnlySpan<Color> colors)
	{
		// Android throws when it draws a gradient with a single stop
		if (colors is [var onlyColor])
		{
			return CreateGradientStops([onlyColor, onlyColor]);
		}

		var gradientStops = new GradientStopCollection();

		for (var index = 0; index < colors.Length; index++)
		{
			gradientStops.Add(new GradientStop().Color(colors[index]).Offset((double)index / (colors.Length - 1)));
		}

		return gradientStops;
	}
}