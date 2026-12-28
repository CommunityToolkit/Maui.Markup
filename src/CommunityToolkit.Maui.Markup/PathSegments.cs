using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates segments for <see cref="Geometries.Figure"/>.</summary>
public static class PathSegments
{
	/// <summary>Creates an elliptical arc to a point.</summary>
	/// <param name="point">The point where the arc ends.</param>
	/// <param name="size">The horizontal and vertical radius of the ellipse that the arc is a part of.</param>
	/// <param name="sweepDirection">The direction in which the arc is drawn.</param>
	/// <param name="isLargeArc">Whether to draw the arc that is longer than half of the ellipse, instead of the shorter one.</param>
	/// <param name="rotationAngle">The rotation of the ellipse, in degrees.</param>
	/// <returns>A new segment.</returns>
	public static ArcSegment Arc(Point point, Size size, SweepDirection sweepDirection = SweepDirection.CounterClockwise, bool isLargeArc = false, double rotationAngle = 0) =>
		new(point, size, rotationAngle, sweepDirection, isLargeArc);
}