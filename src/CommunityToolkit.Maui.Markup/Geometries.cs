using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates geometries for <see cref="Microsoft.Maui.Controls.Shapes.Path.Data"/> and <see cref="VisualElement.Clip"/>.</summary>
public static class Geometries
{
	/// <summary>Creates a <see cref="PathGeometry"/> from path markup, the text that XAML's <c>Data</c> and an SVG icon's <c>d</c> attribute use, such as <c>"M0,0 L10,5 L0,10 Z"</c>.</summary>
	/// <remarks>A number in the text always has a decimal point, in every culture. Don't build the text from numbers: <c>$"L{x},{y}"</c> writes a decimal comma in some cultures. .NET MAUI reads the fill rule at the start of the text (<c>F0</c> or <c>F1</c>) and ignores it: set <see cref="PathGeometry.FillRule"/> instead.</remarks>
	/// <param name="pathMarkup">The path markup. An empty text creates a geometry without figures, which draws nothing.</param>
	/// <returns>A new geometry.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="pathMarkup"/> is null.</exception>
	/// <exception cref="FormatException"><paramref name="pathMarkup"/> isn't valid path markup.</exception>
	public static PathGeometry Path(string pathMarkup)
	{
		ArgumentNullException.ThrowIfNull(pathMarkup);

		var geometry = new PathGeometry();
		PathFigureCollectionConverter.ParseStringToPathFigureCollection(geometry.Figures, pathMarkup);
		return geometry;
	}

	/// <summary>Creates a circle.</summary>
	/// <remarks>For an ellipse, use <c>new EllipseGeometry(center, radiusX, radiusY)</c>. To clip a view to a circle that follows its size, use <see cref="VisualElementClipExtensions.ClipToEllipse"/>.</remarks>
	/// <param name="center">The center of the circle.</param>
	/// <param name="radius">The radius of the circle.</param>
	/// <returns>A new geometry.</returns>
	public static EllipseGeometry Circle(Point center, double radius) => new(center, radius, radius);

	/// <summary>Combines several geometries into one.</summary>
	/// <remarks>Where an even number of them overlap, a <see cref="Microsoft.Maui.Controls.Shapes.Path"/> isn't filled. To fill the overlaps too, use <see cref="Group(FillRule, ReadOnlySpan{Geometry})"/> with <see cref="FillRule.Nonzero"/>.</remarks>
	/// <param name="children">The geometries. To pass a list, spread it: <c>[.. geometries]</c>.</param>
	/// <returns>A new geometry.</returns>
	public static GeometryGroup Group(params ReadOnlySpan<Geometry> children) => Group(FillRule.EvenOdd, children);

	/// <summary>Combines several geometries into one, and sets how a <see cref="Microsoft.Maui.Controls.Shapes.Path"/> fills the areas where they overlap.</summary>
	/// <param name="fillRule">With <see cref="FillRule.EvenOdd"/>, an area that an even number of the geometries cover isn't filled. With <see cref="FillRule.Nonzero"/>, it is filled when the geometries run in the same direction.</param>
	/// <param name="children">The geometries. To pass a list, spread it: <c>[.. geometries]</c>.</param>
	/// <returns>A new geometry.</returns>
	public static GeometryGroup Group(FillRule fillRule, params ReadOnlySpan<Geometry> children) => new() { FillRule = fillRule, Children = [.. children] };

	/// <summary>Creates a figure for a <see cref="PathGeometry"/>: a line that starts at a point and runs through each segment.</summary>
	/// <remarks>To connect the end to the start, add <c>.IsClosed(true)</c>.</remarks>
	/// <param name="startPoint">The point where the first segment starts.</param>
	/// <param name="segments">The segments, such as <see cref="LineSegment"/> and <see cref="PathSegments.Arc"/>. Each one starts where the one before it ends. To pass a list, spread it: <c>[.. segments]</c>.</param>
	/// <returns>A new figure.</returns>
	public static PathFigure Figure(Point startPoint, params ReadOnlySpan<PathSegment> segments) => new() { StartPoint = startPoint, Segments = [.. segments] };
}