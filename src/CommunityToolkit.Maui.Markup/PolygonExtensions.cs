using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Polygon"/>.</summary>
public static partial class PolygonExtensions
{
	/// <summary>Sets <see cref="Polygon.Points"/>, the corners of the polygon. Replaces the points it already has.</summary>
	/// <param name="polygon">The polygon to change.</param>
	/// <param name="points">The points, in the order they are connected. The last point is connected to the first one. To pass a list, spread it: <c>[.. points]</c>. Without points, nothing is drawn.</param>
	/// <returns>The same <paramref name="polygon"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="points"/> is null.</exception>
	public static Polygon Points(this Polygon polygon, params Point[] points)
	{
		ArgumentNullException.ThrowIfNull(points);

		polygon.Points = new PointCollection(points);
		return polygon;
	}
}