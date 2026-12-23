namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ContentPresenter"/>.</summary>
public static partial class ContentPresenterExtensions
{
	/// <summary>Sets <see cref="ContentPresenter.Content"/>, the single view shown inside the content presenter.</summary>
	/// <typeparam name="TContentPresenter">The type of the <paramref name="contentPresenter"/>.</typeparam>
	/// <param name="contentPresenter">The content presenter to change.</param>
	/// <param name="content">The view to show, or <see langword="null"/> to remove the current content.</param>
	/// <returns>The same <paramref name="contentPresenter"/>.</returns>
	public static TContentPresenter Content<TContentPresenter>(this TContentPresenter contentPresenter, View? content)
		where TContentPresenter : ContentPresenter
	{
		contentPresenter.Content = content;
		return contentPresenter;
	}
}