namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="IndicatorView"/>.</summary>
public static partial class IndicatorViewExtensions
{
	/// <summary>Links the indicators to <paramref name="carouselView"/>: they show its items and its position, and a tap on an indicator moves the carousel. Does the same as setting <see cref="CarouselView.IndicatorView"/>, for code that creates the carousel first.</summary>
	/// <typeparam name="TIndicatorView">The type of the <paramref name="indicatorView"/>.</typeparam>
	/// <param name="indicatorView">The <see cref="IndicatorView"/> to link.</param>
	/// <param name="carouselView">The <see cref="CarouselView"/> that the indicators follow.</param>
	/// <returns>The same <paramref name="indicatorView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="carouselView"/> is <see langword="null"/>.</exception>
	public static TIndicatorView LinkTo<TIndicatorView>(this TIndicatorView indicatorView, CarouselView carouselView) where TIndicatorView : IndicatorView
	{
		ArgumentNullException.ThrowIfNull(carouselView);
		carouselView.IndicatorView = indicatorView;
		return indicatorView;
	}
}