namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="LinearGradientBrush"/>.</summary>
public static partial class LinearGradientBrushExtensions
{
	/// <summary>Sets <see cref="LinearGradientBrush.StartPoint"/>, the position of the gradient's start.</summary>
	/// <typeparam name="TLinearGradientBrush">The type of the <paramref name="linearGradientBrush"/>.</typeparam>
	/// <param name="linearGradientBrush">The brush to change.</param>
	/// <param name="x">The horizontal position: 0 is the left edge of the area and 1 is its right edge.</param>
	/// <param name="y">The vertical position: 0 is the top edge of the area and 1 is its bottom edge.</param>
	/// <returns>The same <paramref name="linearGradientBrush"/>, so calls chain.</returns>
	public static TLinearGradientBrush StartPoint<TLinearGradientBrush>(this TLinearGradientBrush linearGradientBrush, double x, double y) where TLinearGradientBrush : LinearGradientBrush
	{
		linearGradientBrush.StartPoint = new Point(x, y);
		return linearGradientBrush;
	}

	/// <summary>Sets <see cref="LinearGradientBrush.EndPoint"/>, the position of the gradient's end.</summary>
	/// <typeparam name="TLinearGradientBrush">The type of the <paramref name="linearGradientBrush"/>.</typeparam>
	/// <param name="linearGradientBrush">The brush to change.</param>
	/// <param name="x">The horizontal position: 0 is the left edge of the area and 1 is its right edge.</param>
	/// <param name="y">The vertical position: 0 is the top edge of the area and 1 is its bottom edge.</param>
	/// <returns>The same <paramref name="linearGradientBrush"/>, so calls chain.</returns>
	public static TLinearGradientBrush EndPoint<TLinearGradientBrush>(this TLinearGradientBrush linearGradientBrush, double x, double y) where TLinearGradientBrush : LinearGradientBrush
	{
		linearGradientBrush.EndPoint = new Point(x, y);
		return linearGradientBrush;
	}
}