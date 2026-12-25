namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Slider"/>.</summary>
public static partial class SliderExtensions
{
	/// <summary>Sets <see cref="Slider.Minimum"/> and <see cref="Slider.Maximum"/> together.</summary>
	/// <remarks>
	/// It sets both bounds in the order that never leaves them reversed. A value that was set before is kept, or moved to the nearest bound when it is outside the new range.
	/// </remarks>
	/// <typeparam name="TSlider">The type of the <paramref name="slider"/>.</typeparam>
	/// <param name="slider">The slider to change.</param>
	/// <param name="minimum">The lowest value of the slider.</param>
	/// <param name="maximum">The highest value of the slider. It can equal <paramref name="minimum"/>.</param>
	/// <returns>The same <paramref name="slider"/>.</returns>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="minimum"/> is above <paramref name="maximum"/>. The slider stays unchanged.</exception>
	public static TSlider Range<TSlider>(this TSlider slider, double minimum, double maximum)
		where TSlider : Slider
	{
		ArgumentOutOfRangeException.ThrowIfGreaterThan(minimum, maximum);

		// The bounds must not be reversed, not even between the two assignments
		if (maximum >= slider.Minimum)
		{
			slider.Maximum = maximum;
			slider.Minimum = minimum;
		}
		else
		{
			slider.Minimum = minimum;
			slider.Maximum = maximum;
		}

		return slider;
	}
}