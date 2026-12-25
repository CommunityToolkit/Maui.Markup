namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="SearchHandler"/>.</summary>
public static partial class SearchHandlerExtensions
{
	/// <summary>Sets <see cref="SearchHandler.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish i becomes I, not İ.</remarks>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	public static TSearchHandler Uppercase<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
	{
		searchHandler.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return searchHandler;
	}

	/// <summary>Sets <see cref="SearchHandler.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish I becomes i, not ı.</remarks>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	public static TSearchHandler Lowercase<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
	{
		searchHandler.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return searchHandler;
	}
}