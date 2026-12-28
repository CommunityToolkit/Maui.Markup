namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="GradientStop"/>.</summary>
public static partial class GradientStopExtensions
{
	/// <summary>Sets <see cref="GradientStop.Color"/>.</summary>
	/// <typeparam name="TGradientStop">The type of the <paramref name="gradientStop"/>.</typeparam>
	/// <param name="gradientStop">The gradient stop to change.</param>
	/// <param name="color">The color.</param>
	/// <returns>The same <paramref name="gradientStop"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="color"/> is null.</exception>
	public static TGradientStop Color<TGradientStop>(this TGradientStop gradientStop, Color color) where TGradientStop : GradientStop
	{
		// Not generated, because the generated method would accept null, and .NET MAUI crashes when it draws a gradient with a null color
		ArgumentNullException.ThrowIfNull(color);

		gradientStop.Color = color;
		return gradientStop;
	}
}