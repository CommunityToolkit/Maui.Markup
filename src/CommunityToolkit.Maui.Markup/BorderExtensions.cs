using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Border"/>.</summary>
public static partial class BorderExtensions
{
	/// <summary>Rounds the corners of the border: sets <see cref="Border.StrokeShape"/> to a new <see cref="Microsoft.Maui.Controls.Shapes.RoundRectangle"/> with these corner radii.</summary>
	/// <remarks>To change the radius later, call it again. A radius larger than half of the border's width or height is drawn as that half.</remarks>
	/// <typeparam name="TBorder">The type of the <paramref name="border"/>.</typeparam>
	/// <param name="border">The border to change.</param>
	/// <param name="cornerRadius">One radius for all corners, such as <c>12</c>, or a <see cref="Microsoft.Maui.CornerRadius"/>. To give each corner its own radius, use <see cref="RoundRectangle{TBorder}(TBorder, double, double, double, double)"/>.</param>
	/// <returns>The same <paramref name="border"/>, so calls chain.</returns>
	public static TBorder RoundRectangle<TBorder>(this TBorder border, CornerRadius cornerRadius) where TBorder : Border
	{
		border.StrokeShape = new RoundRectangle { CornerRadius = cornerRadius };
		return border;
	}

	/// <summary>Rounds the corners of the border with a radius for each corner: sets <see cref="Border.StrokeShape"/> to a new <see cref="Microsoft.Maui.Controls.Shapes.RoundRectangle"/>.</summary>
	/// <remarks>The order is .NET MAUI's: both top corners first, then both bottom corners. A radius larger than half of the border's width or height is drawn as that half.</remarks>
	/// <typeparam name="TBorder">The type of the <paramref name="border"/>.</typeparam>
	/// <param name="border">The border to change.</param>
	/// <param name="topLeft">The radius of the top left corner.</param>
	/// <param name="topRight">The radius of the top right corner.</param>
	/// <param name="bottomLeft">The radius of the bottom left corner.</param>
	/// <param name="bottomRight">The radius of the bottom right corner.</param>
	/// <returns>The same <paramref name="border"/>, so calls chain.</returns>
	public static TBorder RoundRectangle<TBorder>(this TBorder border, double topLeft, double topRight, double bottomLeft, double bottomRight) where TBorder : Border =>
		border.RoundRectangle(new CornerRadius(topLeft, topRight, bottomLeft, bottomRight));

	/// <summary>Sets <see cref="Border.StrokeDashArray"/> from the lengths of the dashes and the gaps between them. Replaces the pattern it already has.</summary>
	/// <typeparam name="TBorder">The type of the <paramref name="border"/>.</typeparam>
	/// <param name="border">The border to change.</param>
	/// <param name="strokeDashArray">The lengths of a dash, a gap, a dash and so on, in multiples of <see cref="Border.StrokeThickness"/>: <c>.StrokeDashArray(4, 2)</c>. An odd number of lengths is used twice, so <c>4</c> means <c>4, 4</c>. To pass a list, spread it: <c>[.. lengths]</c>. Without lengths, the stroke is solid.</param>
	/// <returns>The same <paramref name="border"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="strokeDashArray"/> is null.</exception>
	public static TBorder StrokeDashArray<TBorder>(this TBorder border, params double[] strokeDashArray) where TBorder : Border
	{
		border.StrokeDashArray = StrokeDashHelpers.CreateDashArray(strokeDashArray);
		return border;
	}
}