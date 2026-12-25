namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="GradientBrush"/>.</summary>
public static partial class GradientBrushExtensions
{
	/// <summary>Sets <see cref="GradientBrush.GradientStops"/>, the colors of the gradient and their positions. Replaces the gradient stops it already has.</summary>
	/// <typeparam name="TGradientBrush">The type of the <paramref name="gradientBrush"/>.</typeparam>
	/// <param name="gradientBrush">The brush to change.</param>
	/// <param name="gradientStops">The gradient stops. To pass a list or a <see cref="GradientStopCollection"/>, spread it: <c>[.. gradientStops]</c>. Use at least two: Android throws when it draws a gradient with only one.</param>
	/// <returns>The same <paramref name="gradientBrush"/>, so calls chain.</returns>
	public static TGradientBrush GradientStops<TGradientBrush>(this TGradientBrush gradientBrush, params ReadOnlySpan<GradientStop> gradientStops) where TGradientBrush : GradientBrush
	{
		gradientBrush.GradientStops = [.. gradientStops];
		return gradientBrush;
	}

	/// <summary>Adds a color to the gradient. Keeps the gradient stops it already has.</summary>
	/// <remarks>Add at least two colors: Android throws when it draws a gradient with only one.</remarks>
	/// <typeparam name="TGradientBrush">The type of the <paramref name="gradientBrush"/>.</typeparam>
	/// <param name="gradientBrush">The brush to change.</param>
	/// <param name="color">The color.</param>
	/// <param name="offset">The position of the color: 0 is the start of the gradient and 1 is its end.</param>
	/// <returns>The same <paramref name="gradientBrush"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="color"/> is null.</exception>
	public static TGradientBrush GradientStop<TGradientBrush>(this TGradientBrush gradientBrush, Color color, double offset) where TGradientBrush : GradientBrush
	{
		gradientBrush.GradientStops.Add(new GradientStop().Color(color).Offset(offset));
		return gradientBrush;
	}
}