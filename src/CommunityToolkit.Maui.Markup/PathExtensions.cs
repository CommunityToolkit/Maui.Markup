using System.Runtime.CompilerServices;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Path"/>.</summary>
public static partial class PathExtensions
{
	/// <summary>Sets <see cref="Path.Data"/> from path markup, the text that XAML's <c>Data</c> and an SVG icon's <c>d</c> attribute use, such as <c>"M0,0 L10,5 L0,10 Z"</c>.</summary>
	/// <remarks><inheritdoc cref="Geometries.Path(string)" path="/remarks/node()"/></remarks>
	/// <param name="path">The path to change.</param>
	/// <param name="pathMarkup">The path markup. An empty text draws nothing.</param>
	/// <returns>The same <paramref name="path"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="pathMarkup"/> is null.</exception>
	/// <exception cref="FormatException"><paramref name="pathMarkup"/> isn't valid path markup.</exception>
	// Data(null) keeps meaning the generated setter, which this overload would otherwise make ambiguous
	[OverloadResolutionPriority(-1)]
	public static Path Data(this Path path, string pathMarkup)
	{
		path.Data = Geometries.Path(pathMarkup);
		return path;
	}
}