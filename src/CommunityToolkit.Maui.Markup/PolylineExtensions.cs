using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Polyline"/>.</summary>
public static partial class PolylineExtensions
{
	/// <summary>Sets <see cref="Polyline.Points"/>, the corners of the polyline. Replaces the points it already has.</summary>
	/// <param name="polyline">The polyline to change.</param>
	/// <param name="points">The points, in the order they are connected. The last point isn't connected to the first one. To pass a list, spread it: <c>[.. points]</c>. Without points, nothing is drawn.</param>
	/// <returns>The same <paramref name="polyline"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="points"/> is null.</exception>
	public static Polyline Points(this Polyline polyline, params Point[] points)
	{
		ArgumentNullException.ThrowIfNull(points);

		polyline.Points = new PointCollection(points);
		return polyline;
	}
}