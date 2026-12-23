namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ContentView"/>.</summary>
public static partial class ContentViewExtensions
{
	/// <summary>Sets <see cref="ContentView.Content"/>, the single view shown inside the content view.</summary>
	/// <remarks>
	/// Also covers controls that derive from <see cref="ContentView"/>, such as <see cref="RefreshView"/>, <see cref="SwipeView"/> and <see cref="SwipeItemView"/>.
	/// Inside a <see cref="ContentView"/> subclass, call it as <c>this.Content(...)</c>.
	/// </remarks>
	/// <typeparam name="TContentView">The type of the <paramref name="contentView"/>.</typeparam>
	/// <param name="contentView">The content view to change.</param>
	/// <param name="content">The view to show, or <see langword="null"/> to remove the current content.</param>
	/// <returns>The same <paramref name="contentView"/>.</returns>
	public static TContentView Content<TContentView>(this TContentView contentView, View? content)
		where TContentView : ContentView
	{
		contentView.Content = content;
		return contentView;
	}
}