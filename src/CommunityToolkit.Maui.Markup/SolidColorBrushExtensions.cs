namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="SolidColorBrush"/>.</summary>
public static partial class SolidColorBrushExtensions
{
	/// <summary>Sets <see cref="SolidColorBrush.Color"/>.</summary>
	/// <remarks>For no color, use <see cref="Colors.Transparent"/>. The brushes of <see cref="Brush"/>, such as <see cref="Brush.Red"/>, can't change: this method does nothing for them.</remarks>
	/// <typeparam name="TSolidColorBrush">The type of the <paramref name="solidColorBrush"/>.</typeparam>
	/// <param name="solidColorBrush">The brush to change.</param>
	/// <param name="color">The color.</param>
	/// <returns>The same <paramref name="solidColorBrush"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="color"/> is null.</exception>
	public static TSolidColorBrush Color<TSolidColorBrush>(this TSolidColorBrush solidColorBrush, Color color) where TSolidColorBrush : SolidColorBrush
	{
		// Not generated, because the generated method would accept null, and .NET MAUI crashes when it draws a Border on Windows or a shadow on Android with a null color
		ArgumentNullException.ThrowIfNull(color);

		solidColorBrush.Color = color;
		return solidColorBrush;
	}
}