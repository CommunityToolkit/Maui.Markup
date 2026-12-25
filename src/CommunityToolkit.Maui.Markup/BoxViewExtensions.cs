namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="BoxView"/>.</summary>
public static partial class BoxViewExtensions
{
	/// <summary>Sets <see cref="BoxView.CornerRadius"/> with a radius for each corner.</summary>
	/// <remarks>The order is .NET MAUI's: both top corners first, then both bottom corners.</remarks>
	/// <typeparam name="TBoxView">The type of the <paramref name="boxView"/>.</typeparam>
	/// <param name="boxView">The box view to change.</param>
	/// <param name="topLeft">The radius of the top left corner.</param>
	/// <param name="topRight">The radius of the top right corner.</param>
	/// <param name="bottomLeft">The radius of the bottom left corner.</param>
	/// <param name="bottomRight">The radius of the bottom right corner.</param>
	/// <returns>The same <paramref name="boxView"/>, so calls chain.</returns>
	public static TBoxView CornerRadius<TBoxView>(this TBoxView boxView, double topLeft, double topRight, double bottomLeft, double bottomRight) where TBoxView : BoxView
	{
		boxView.CornerRadius = new CornerRadius(topLeft, topRight, bottomLeft, bottomRight);
		return boxView;
	}
}