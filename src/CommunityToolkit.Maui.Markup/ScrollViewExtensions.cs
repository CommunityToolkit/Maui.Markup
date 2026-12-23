namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ScrollView"/>.</summary>
public static partial class ScrollViewExtensions
{
	/// <summary>Sets <see cref="ScrollView.Content"/>, the single view that the scroll view scrolls.</summary>
	/// <typeparam name="TScrollView">The type of the <paramref name="scrollView"/>.</typeparam>
	/// <param name="scrollView">The scroll view to change.</param>
	/// <param name="content">The view to scroll, or <see langword="null"/> to remove the current content.</param>
	/// <returns>The same <paramref name="scrollView"/>.</returns>
	public static TScrollView Content<TScrollView>(this TScrollView scrollView, View? content)
		where TScrollView : ScrollView
	{
		scrollView.Content = content;
		return scrollView;
	}

	/// <summary>Shows or hides both scroll bars by setting <see cref="ScrollView.HorizontalScrollBarVisibility"/> and <see cref="ScrollView.VerticalScrollBarVisibility"/> to the same value.</summary>
	/// <typeparam name="TScrollView">The type of the <paramref name="scrollView"/>.</typeparam>
	/// <param name="scrollView">The scroll view to change.</param>
	/// <param name="visibility">When the horizontal and vertical scroll bars are visible.</param>
	/// <returns>The same <paramref name="scrollView"/>.</returns>
	public static TScrollView ScrollBarVisibility<TScrollView>(this TScrollView scrollView, ScrollBarVisibility visibility)
		where TScrollView : ScrollView
	{
		return scrollView.HorizontalScrollBarVisibility(visibility).VerticalScrollBarVisibility(visibility);
	}
}