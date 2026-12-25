namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="CarouselView"/>.</summary>
public static partial class CarouselViewExtensions
{
	/// <summary>Sets <see cref="CarouselView.ItemsLayout"/>: the layout that arranges the items.</summary>
	/// <typeparam name="TCarouselView">The type of the <paramref name="carouselView"/>.</typeparam>
	/// <param name="carouselView">The <see cref="CarouselView"/> to change.</param>
	/// <param name="itemsLayout">The new layout. To stop at one item at a time, use <c>HorizontalList</c> or <c>VerticalList</c> instead, or set its <see cref="Microsoft.Maui.Controls.ItemsLayout.SnapPointsType"/> to <see cref="SnapPointsType.MandatorySingle"/>.</param>
	/// <returns>The same <paramref name="carouselView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="itemsLayout"/> is <see langword="null"/>.</exception>
	public static TCarouselView ItemsLayout<TCarouselView>(this TCarouselView carouselView, LinearItemsLayout itemsLayout) where TCarouselView : CarouselView
	{
		// A list without a layout crashes .NET MAUI on iOS and Windows
		ArgumentNullException.ThrowIfNull(itemsLayout);
		carouselView.ItemsLayout = itemsLayout;
		return carouselView;
	}

	/// <summary>Sets <see cref="CarouselView.ItemsLayout"/> to a new vertical <see cref="LinearItemsLayout"/> that stops at one item at a time, like <c>ItemsLayout="VerticalList"</c> in XAML.</summary>
	/// <typeparam name="TCarouselView">The type of the <paramref name="carouselView"/>.</typeparam>
	/// <param name="carouselView">The <see cref="CarouselView"/> to change.</param>
	/// <param name="itemSpacing">The space between two items. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="carouselView"/>, so calls chain.</returns>
	public static TCarouselView VerticalList<TCarouselView>(this TCarouselView carouselView, double itemSpacing = 0) where TCarouselView : CarouselView =>
		carouselView.ItemsLayout(CreatePagedLayout(ItemsLayoutOrientation.Vertical, itemSpacing));

	/// <summary>Sets <see cref="CarouselView.ItemsLayout"/> to a new horizontal <see cref="LinearItemsLayout"/> that stops at one item at a time, like <c>ItemsLayout="HorizontalList"</c> in XAML.</summary>
	/// <typeparam name="TCarouselView">The type of the <paramref name="carouselView"/>.</typeparam>
	/// <param name="carouselView">The <see cref="CarouselView"/> to change.</param>
	/// <param name="itemSpacing">The space between two items. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="carouselView"/>, so calls chain.</returns>
	public static TCarouselView HorizontalList<TCarouselView>(this TCarouselView carouselView, double itemSpacing = 0) where TCarouselView : CarouselView =>
		carouselView.ItemsLayout(CreatePagedLayout(ItemsLayoutOrientation.Horizontal, itemSpacing));

	/// <summary>Links <paramref name="indicatorView"/> to the carousel, like <see cref="CarouselView.IndicatorView"/>: it shows the carousel's items and position, and a tap on an indicator moves the carousel. The carousel doesn't show the indicators itself: add <paramref name="indicatorView"/> to your layout too.</summary>
	/// <typeparam name="TCarouselView">The type of the <paramref name="carouselView"/>.</typeparam>
	/// <param name="carouselView">The <see cref="CarouselView"/> that the indicators follow.</param>
	/// <param name="indicatorView">The <see cref="Microsoft.Maui.Controls.IndicatorView"/> to link.</param>
	/// <returns>The same <paramref name="carouselView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="indicatorView"/> is <see langword="null"/>.</exception>
	public static TCarouselView IndicatorView<TCarouselView>(this TCarouselView carouselView, IndicatorView indicatorView) where TCarouselView : CarouselView
	{
		// .NET MAUI ignores null without unlinking anything
		ArgumentNullException.ThrowIfNull(indicatorView);
		carouselView.IndicatorView = indicatorView;
		return carouselView;
	}

	// The snap settings of a carousel's default layout; a plain LinearItemsLayout doesn't stop at each item
	static LinearItemsLayout CreatePagedLayout(ItemsLayoutOrientation orientation, double itemSpacing) => new(orientation)
	{
		ItemSpacing = itemSpacing,
		SnapPointsType = SnapPointsType.MandatorySingle,
		SnapPointsAlignment = SnapPointsAlignment.Center
	};
}