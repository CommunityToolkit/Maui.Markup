using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Border"/>.</summary>
public static partial class BorderExtensions
{
	/// <summary>Rounds the corners of the border: sets <see cref="Border.StrokeShape"/> to a new <see cref="Microsoft.Maui.Controls.Shapes.RoundRectangle"/> with these corner radii.</summary>
	/// <remarks>To change the radius later, call it again. A radius larger than half of the border's width or height is drawn as that half.</remarks>
	/// <typeparam name="TBorder">The type of the <paramref name="border"/>.</typeparam>
	/// <param name="border">The border to change.</param>
	/// <param name="cornerRadius">One radius for all corners, such as <c>12</c>, or a <see cref="Microsoft.Maui.CornerRadius"/> with a radius for each corner, in the order top left, top right, bottom left, bottom right: <c>new CornerRadius(12, 12, 0, 0)</c>.</param>
	/// <returns>The same <paramref name="border"/>, so calls chain.</returns>
	public static TBorder RoundRectangle<TBorder>(this TBorder border, CornerRadius cornerRadius) where TBorder : Border
	{
		border.StrokeShape = new RoundRectangle { CornerRadius = cornerRadius };
		return border;
	}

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