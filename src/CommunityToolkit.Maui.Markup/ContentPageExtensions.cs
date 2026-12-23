namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ContentPage"/>.</summary>
public static partial class ContentPageExtensions
{
	/// <summary>Sets <see cref="ContentPage.Content"/>, the single view shown inside the page.</summary>
	/// <remarks>Inside a <see cref="ContentPage"/> subclass, call it as <c>this.Content(...)</c>.</remarks>
	/// <typeparam name="TContentPage">The type of the <paramref name="contentPage"/>.</typeparam>
	/// <param name="contentPage">The page to change.</param>
	/// <param name="content">The view to show, or <see langword="null"/> to remove the current content.</param>
	/// <returns>The same <paramref name="contentPage"/>.</returns>
	public static TContentPage Content<TContentPage>(this TContentPage contentPage, View? content)
		where TContentPage : ContentPage
	{
		contentPage.Content = content;
		return contentPage;
	}
}