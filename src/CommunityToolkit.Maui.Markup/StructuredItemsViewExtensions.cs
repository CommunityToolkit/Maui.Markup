namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="StructuredItemsView"/>.</summary>
public static partial class StructuredItemsViewExtensions
{
	/// <summary>Sets <see cref="StructuredItemsView.ItemsLayout"/>: the layout that arranges the items.</summary>
	/// <typeparam name="TStructuredItemsView">The type of the <paramref name="structuredItemsView"/>.</typeparam>
	/// <param name="structuredItemsView">The <see cref="StructuredItemsView"/> to change.</param>
	/// <param name="itemsLayout">The new layout.</param>
	/// <returns>The same <paramref name="structuredItemsView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="itemsLayout"/> is <see langword="null"/>.</exception>
	public static TStructuredItemsView ItemsLayout<TStructuredItemsView>(this TStructuredItemsView structuredItemsView, IItemsLayout itemsLayout) where TStructuredItemsView : StructuredItemsView
	{
		// A list without a layout crashes .NET MAUI on Windows
		ArgumentNullException.ThrowIfNull(itemsLayout);
		structuredItemsView.ItemsLayout = itemsLayout;
		return structuredItemsView;
	}

	/// <summary>Sets <see cref="StructuredItemsView.ItemsLayout"/> to a new vertical <see cref="LinearItemsLayout"/>, like <c>ItemsLayout="VerticalList"</c> in XAML.</summary>
	/// <typeparam name="TStructuredItemsView">The type of the <paramref name="structuredItemsView"/>.</typeparam>
	/// <param name="structuredItemsView">The <see cref="StructuredItemsView"/> to change.</param>
	/// <param name="itemSpacing">The space between two items. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="structuredItemsView"/>, so calls chain.</returns>
	public static TStructuredItemsView VerticalList<TStructuredItemsView>(this TStructuredItemsView structuredItemsView, double itemSpacing = 0) where TStructuredItemsView : StructuredItemsView =>
		structuredItemsView.ItemsLayout(new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = itemSpacing });

	/// <summary>Sets <see cref="StructuredItemsView.ItemsLayout"/> to a new horizontal <see cref="LinearItemsLayout"/>, like <c>ItemsLayout="HorizontalList"</c> in XAML.</summary>
	/// <typeparam name="TStructuredItemsView">The type of the <paramref name="structuredItemsView"/>.</typeparam>
	/// <param name="structuredItemsView">The <see cref="StructuredItemsView"/> to change.</param>
	/// <param name="itemSpacing">The space between two items. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="structuredItemsView"/>, so calls chain.</returns>
	public static TStructuredItemsView HorizontalList<TStructuredItemsView>(this TStructuredItemsView structuredItemsView, double itemSpacing = 0) where TStructuredItemsView : StructuredItemsView =>
		structuredItemsView.ItemsLayout(new LinearItemsLayout(ItemsLayoutOrientation.Horizontal) { ItemSpacing = itemSpacing });

	/// <summary>Sets <see cref="StructuredItemsView.ItemsLayout"/> to a new <see cref="GridItemsLayout"/> that scrolls vertically, with the same space between rows and between columns, like <c>ItemsLayout="VerticalGrid, 2"</c> in XAML.</summary>
	/// <typeparam name="TStructuredItemsView">The type of the <paramref name="structuredItemsView"/>.</typeparam>
	/// <param name="structuredItemsView">The <see cref="StructuredItemsView"/> to change.</param>
	/// <param name="span">The number of columns. .NET MAUI ignores a value below 1.</param>
	/// <param name="itemSpacing">The space between two rows and between two columns. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="structuredItemsView"/>, so calls chain.</returns>
	public static TStructuredItemsView VerticalGrid<TStructuredItemsView>(this TStructuredItemsView structuredItemsView, int span, double itemSpacing = 0) where TStructuredItemsView : StructuredItemsView =>
		structuredItemsView.VerticalGrid(span, itemSpacing, itemSpacing);

	/// <summary>Sets <see cref="StructuredItemsView.ItemsLayout"/> to a new <see cref="GridItemsLayout"/> that scrolls vertically, with one space between rows and another between columns.</summary>
	/// <typeparam name="TStructuredItemsView">The type of the <paramref name="structuredItemsView"/>.</typeparam>
	/// <param name="structuredItemsView">The <see cref="StructuredItemsView"/> to change.</param>
	/// <param name="span">The number of columns. .NET MAUI ignores a value below 1.</param>
	/// <param name="verticalItemSpacing">The space between two rows. .NET MAUI ignores a negative value.</param>
	/// <param name="horizontalItemSpacing">The space between two columns. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="structuredItemsView"/>, so calls chain.</returns>
	public static TStructuredItemsView VerticalGrid<TStructuredItemsView>(this TStructuredItemsView structuredItemsView, int span, double verticalItemSpacing, double horizontalItemSpacing) where TStructuredItemsView : StructuredItemsView =>
		structuredItemsView.ItemsLayout(new GridItemsLayout(span, ItemsLayoutOrientation.Vertical) { VerticalItemSpacing = verticalItemSpacing, HorizontalItemSpacing = horizontalItemSpacing });

	/// <summary>Sets <see cref="StructuredItemsView.ItemsLayout"/> to a new <see cref="GridItemsLayout"/> that scrolls horizontally, with the same space between rows and between columns, like <c>ItemsLayout="HorizontalGrid, 2"</c> in XAML.</summary>
	/// <typeparam name="TStructuredItemsView">The type of the <paramref name="structuredItemsView"/>.</typeparam>
	/// <param name="structuredItemsView">The <see cref="StructuredItemsView"/> to change.</param>
	/// <param name="span">The number of rows. .NET MAUI ignores a value below 1.</param>
	/// <param name="itemSpacing">The space between two rows and between two columns. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="structuredItemsView"/>, so calls chain.</returns>
	public static TStructuredItemsView HorizontalGrid<TStructuredItemsView>(this TStructuredItemsView structuredItemsView, int span, double itemSpacing = 0) where TStructuredItemsView : StructuredItemsView =>
		structuredItemsView.HorizontalGrid(span, itemSpacing, itemSpacing);

	/// <summary>Sets <see cref="StructuredItemsView.ItemsLayout"/> to a new <see cref="GridItemsLayout"/> that scrolls horizontally, with one space between rows and another between columns.</summary>
	/// <typeparam name="TStructuredItemsView">The type of the <paramref name="structuredItemsView"/>.</typeparam>
	/// <param name="structuredItemsView">The <see cref="StructuredItemsView"/> to change.</param>
	/// <param name="span">The number of rows. .NET MAUI ignores a value below 1.</param>
	/// <param name="verticalItemSpacing">The space between two rows. .NET MAUI ignores a negative value.</param>
	/// <param name="horizontalItemSpacing">The space between two columns. .NET MAUI ignores a negative value.</param>
	/// <returns>The same <paramref name="structuredItemsView"/>, so calls chain.</returns>
	public static TStructuredItemsView HorizontalGrid<TStructuredItemsView>(this TStructuredItemsView structuredItemsView, int span, double verticalItemSpacing, double horizontalItemSpacing) where TStructuredItemsView : StructuredItemsView =>
		structuredItemsView.ItemsLayout(new GridItemsLayout(span, ItemsLayoutOrientation.Horizontal) { VerticalItemSpacing = verticalItemSpacing, HorizontalItemSpacing = horizontalItemSpacing });
}