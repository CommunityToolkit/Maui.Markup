using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="MultiPage{T}"/>, such as <see cref="TabbedPage"/>.</summary>
public static partial class MultiPageExtensions
{
	/// <summary>Adds the pages to the end of <see cref="MultiPage{T}.Children"/>, in order.</summary>
	/// <remarks>
	/// Calling it again adds to the existing pages; it never replaces them. Inside a <see cref="TabbedPage"/> subclass, call it as <c>this.Children(...)</c>.
	/// </remarks>
	/// <typeparam name="TMultiPage">The type of the <paramref name="multiPage"/>.</typeparam>
	/// <param name="multiPage">The page that receives the pages.</param>
	/// <param name="children">The pages to add, none of them <see langword="null"/>. To add a page only sometimes, choose between two lists: <c>isAdmin ? [homePage, adminPage] : [homePage]</c>. To add a list of items, spread it: <c>[.. items.Select(CreatePage)]</c>.</param>
	/// <returns>The same <paramref name="multiPage"/>.</returns>
	/// <exception cref="ArgumentNullException">A page is <see langword="null"/>.</exception>
	/// <exception cref="NotSupportedException"><see cref="MultiPage{T}.ItemsSource"/> is set, so it creates the pages.</exception>
	public static TMultiPage Children<TMultiPage>(this TMultiPage multiPage, params ReadOnlySpan<Page> children)
#nullable disable annotations
		where TMultiPage : MultiPage<Page>
#nullable enable annotations
	{
		foreach (var child in children)
		{
			multiPage.Children.Add(child);
		}

		return multiPage;
	}

	// .NET MAUI accepts null and creates the pages without a template, and the app crashes when it shows one of them
	/// <summary>Sets <see cref="MultiPage{T}.ItemTemplate"/>: the template that creates the page for each item of <see cref="MultiPage{T}.ItemsSource"/>. The template must create a <see cref="ContentPage"/> or another page that .NET MAUI can show.</summary>
	/// <typeparam name="TMultiPage">The type of the <paramref name="multiPage"/>.</typeparam>
	/// <param name="multiPage">The <see cref="MultiPage{T}"/> to change.</param>
	/// <param name="template">The value for <see cref="MultiPage{T}.ItemTemplate"/>.</param>
	/// <returns>The same <paramref name="multiPage"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="template"/> is <see langword="null"/>.</exception>
	public static TMultiPage ItemTemplate<TMultiPage>(this TMultiPage multiPage, DataTemplate template)
#nullable disable annotations
		where TMultiPage : MultiPage<Page>
#nullable enable annotations
	{
		ArgumentNullException.ThrowIfNull(template);

		multiPage.ItemTemplate = template;
		return multiPage;
	}

	/// <summary>Sets <see cref="MultiPage{T}.ItemTemplate"/>: the template that creates the page for each item of <see cref="MultiPage{T}.ItemsSource"/>. The template must create a <see cref="ContentPage"/> or another page that .NET MAUI can show.</summary>
	/// <typeparam name="TMultiPage">The type of the <paramref name="multiPage"/>.</typeparam>
	/// <param name="multiPage">The <see cref="MultiPage{T}"/> to change.</param>
	/// <param name="loadTemplate">Creates the content of the template. .NET MAUI runs it each time it needs new content, so return a new object each time.</param>
	/// <returns>The same <paramref name="multiPage"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="loadTemplate"/> is <see langword="null"/>.</exception>
	[OverloadResolutionPriority(-1)]
	public static TMultiPage ItemTemplate<TMultiPage>(this TMultiPage multiPage, Func<object> loadTemplate)
#nullable disable annotations
		where TMultiPage : MultiPage<Page>
#nullable enable annotations
		=> multiPage.ItemTemplate(new DataTemplate(loadTemplate));
}