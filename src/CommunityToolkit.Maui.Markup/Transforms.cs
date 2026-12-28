using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates transforms for <see cref="Microsoft.Maui.Controls.Shapes.Path.RenderTransform"/>.</summary>
public static class Transforms
{
	/// <summary>Combines several transforms into one. They are applied in this order.</summary>
	/// <param name="children">The transforms. To pass a list, spread it: <c>[.. transforms]</c>.</param>
	/// <returns>A new transform.</returns>
	public static TransformGroup Group(params ReadOnlySpan<Transform> children) => new() { Children = [.. children] };

	/// <summary>Creates a transform from the six numbers of a transformation matrix.</summary>
	/// <param name="m11">How much the horizontal position changes with the horizontal position: the horizontal scale.</param>
	/// <param name="m12">How much the vertical position changes with the horizontal position.</param>
	/// <param name="m21">How much the horizontal position changes with the vertical position.</param>
	/// <param name="m22">How much the vertical position changes with the vertical position: the vertical scale.</param>
	/// <param name="offsetX">The distance to move to the right.</param>
	/// <param name="offsetY">The distance to move down.</param>
	/// <returns>A new transform.</returns>
	public static MatrixTransform Matrix(double m11, double m12, double m21, double m22, double offsetX, double offsetY) =>
		Matrix(new Matrix(m11, m12, m21, m22, offsetX, offsetY));

	/// <summary>Creates a transform from a <see cref="Microsoft.Maui.Controls.Shapes.Matrix"/>.</summary>
	/// <param name="matrix">The transformation matrix.</param>
	/// <returns>A new transform.</returns>
	public static MatrixTransform Matrix(Matrix matrix) => new() { Matrix = matrix };
}