using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="RoundRectangle"/>.</summary>
public static partial class RoundRectangleExtensions
{
	/// <summary>Sets <see cref="RoundRectangle.CornerRadius"/> with a radius for each corner.</summary>
	/// <remarks>The order is .NET MAUI's: both top corners first, then both bottom corners.</remarks>
	/// <param name="roundRectangle">The round rectangle to change.</param>
	/// <param name="topLeft">The radius of the top left corner.</param>
	/// <param name="topRight">The radius of the top right corner.</param>
	/// <param name="bottomLeft">The radius of the bottom left corner.</param>
	/// <param name="bottomRight">The radius of the bottom right corner.</param>
	/// <returns>The same <paramref name="roundRectangle"/>, so calls chain.</returns>
	public static RoundRectangle CornerRadius(this RoundRectangle roundRectangle, double topLeft, double topRight, double bottomLeft, double bottomRight)
	{
		roundRectangle.CornerRadius = new CornerRadius(topLeft, topRight, bottomLeft, bottomRight);
		return roundRectangle;
	}
}