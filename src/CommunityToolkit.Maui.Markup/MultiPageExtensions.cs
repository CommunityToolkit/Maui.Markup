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
}