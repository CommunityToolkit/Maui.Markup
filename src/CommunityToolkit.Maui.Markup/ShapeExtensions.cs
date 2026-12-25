using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Shape"/>.</summary>
public static partial class ShapeExtensions
{
	/// <summary>Sets <see cref="Shape.StrokeDashArray"/> from the lengths of the dashes and the gaps between them. Replaces the pattern it already has.</summary>
	/// <typeparam name="TShape">The type of the <paramref name="shape"/>.</typeparam>
	/// <param name="shape">The shape to change.</param>
	/// <param name="strokeDashArray">The lengths of a dash, a gap, a dash and so on, in multiples of <see cref="Shape.StrokeThickness"/>: <c>.StrokeDashArray(4, 2)</c>. An odd number of lengths is used twice, so <c>4</c> means <c>4, 4</c>. To pass a list, spread it: <c>[.. lengths]</c>. Without lengths, the stroke is solid.</param>
	/// <returns>The same <paramref name="shape"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="strokeDashArray"/> is null.</exception>
	public static TShape StrokeDashArray<TShape>(this TShape shape, params double[] strokeDashArray) where TShape : Shape
	{
		shape.StrokeDashArray = StrokeDashHelpers.CreateDashArray(strokeDashArray);
		return shape;
	}
}