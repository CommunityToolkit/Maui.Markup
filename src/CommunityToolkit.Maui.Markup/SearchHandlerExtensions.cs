namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="SearchHandler"/>.</summary>
public static partial class SearchHandlerExtensions
{
	/// <summary>Adds a handler that runs when the text in the search box changes.</summary>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> whose <see cref="SearchHandler.Query"/> changes.</param>
	/// <param name="handleQueryChanged">The handler to run.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	/// <remarks>It also runs when the app sets <see cref="SearchHandler.Query"/>. A binding has already written the new text to the view model.</remarks>
	public static TSearchHandler OnQueryChanged<TSearchHandler>(this TSearchHandler searchHandler, Action handleQueryChanged)
		where TSearchHandler : SearchHandler
	{
		ArgumentNullException.ThrowIfNull(handleQueryChanged);

		return RunWhenQueryChanges(searchHandler, handleQueryChanged.Run);
	}

	/// <summary>Adds an async handler that runs when the text in the search box changes.</summary>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> whose <see cref="SearchHandler.Query"/> changes.</param>
	/// <param name="handleQueryChangedAsync">The async handler to run. An exception that it throws surfaces as in an <c>async void</c> event handler.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	/// <remarks><inheritdoc cref="OnQueryChanged{TSearchHandler}(TSearchHandler, Action)" path="/remarks/node()"/> The next change doesn't wait for the handler.</remarks>
	public static TSearchHandler OnQueryChanged<TSearchHandler>(this TSearchHandler searchHandler, Func<Task> handleQueryChangedAsync)
		where TSearchHandler : SearchHandler
	{
		ArgumentNullException.ThrowIfNull(handleQueryChangedAsync);

		return RunWhenQueryChanges(searchHandler, handleQueryChangedAsync.Run);
	}

	/// <summary>Adds a handler that runs when the text in the search box changes.</summary>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> whose <see cref="SearchHandler.Query"/> changes.</param>
	/// <param name="handleQueryChanged">The handler to run, which gets the new text.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	/// <remarks><inheritdoc cref="OnQueryChanged{TSearchHandler}(TSearchHandler, Action)" path="/remarks/node()"/></remarks>
	public static TSearchHandler OnQueryChanged<TSearchHandler>(this TSearchHandler searchHandler, Action<string?> handleQueryChanged)
		where TSearchHandler : SearchHandler
	{
		ArgumentNullException.ThrowIfNull(handleQueryChanged);

		return RunWhenQueryChanges(searchHandler, handleQueryChanged.Run);
	}

	/// <summary>Adds an async handler that runs when the text in the search box changes.</summary>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> whose <see cref="SearchHandler.Query"/> changes.</param>
	/// <param name="handleQueryChangedAsync">The async handler to run, which gets the new text. An exception that it throws surfaces as in an <c>async void</c> event handler.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	/// <remarks><inheritdoc cref="OnQueryChanged{TSearchHandler}(TSearchHandler, Func{Task})" path="/remarks/node()"/></remarks>
	public static TSearchHandler OnQueryChanged<TSearchHandler>(this TSearchHandler searchHandler, Func<string?, Task> handleQueryChangedAsync)
		where TSearchHandler : SearchHandler
	{
		ArgumentNullException.ThrowIfNull(handleQueryChangedAsync);

		return RunWhenQueryChanges(searchHandler, handleQueryChangedAsync.Run);
	}

	/// <summary>Adds a handler that runs when the text in the search box changes.</summary>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> whose <see cref="SearchHandler.Query"/> changes.</param>
	/// <param name="handleQueryChanged">The handler to run, which gets the <paramref name="searchHandler"/> and the new text.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	/// <remarks><inheritdoc cref="OnQueryChanged{TSearchHandler}(TSearchHandler, Action)" path="/remarks/node()"/></remarks>
	public static TSearchHandler OnQueryChanged<TSearchHandler>(this TSearchHandler searchHandler, Action<TSearchHandler, string?> handleQueryChanged)
		where TSearchHandler : SearchHandler
	{
		ArgumentNullException.ThrowIfNull(handleQueryChanged);

		return RunWhenQueryChanges(searchHandler, handleQueryChanged.Run);
	}

	/// <summary>Adds an async handler that runs when the text in the search box changes.</summary>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> whose <see cref="SearchHandler.Query"/> changes.</param>
	/// <param name="handleQueryChangedAsync">The async handler to run, which gets the <paramref name="searchHandler"/> and the new text. An exception that it throws surfaces as in an <c>async void</c> event handler.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	/// <remarks><inheritdoc cref="OnQueryChanged{TSearchHandler}(TSearchHandler, Func{Task})" path="/remarks/node()"/></remarks>
	public static TSearchHandler OnQueryChanged<TSearchHandler>(this TSearchHandler searchHandler, Func<TSearchHandler, string?, Task> handleQueryChangedAsync)
		where TSearchHandler : SearchHandler
	{
		ArgumentNullException.ThrowIfNull(handleQueryChangedAsync);

		return RunWhenQueryChanges(searchHandler, handleQueryChangedAsync.Run);
	}

	/// <summary>Sets <see cref="SearchHandler.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <remarks>
	/// <para>In .NET MAUI 11 this can also change some letters of <see cref="SearchHandler.Query"/>, so ignore case when you search with it.</para>
	/// <para>In .NET MAUI 11, casing ignores the app's language, so a Turkish i becomes I, not İ.</para>
	/// </remarks>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	public static TSearchHandler Uppercase<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
	{
		searchHandler.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return searchHandler;
	}

	/// <summary>Sets <see cref="SearchHandler.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <remarks>
	/// <para>In .NET MAUI 11 this can also change some letters of <see cref="SearchHandler.Query"/>, so ignore case when you search with it.</para>
	/// <para>In .NET MAUI 11, casing ignores the app's language, so a Turkish I becomes i, not ı.</para>
	/// </remarks>
	/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
	/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
	/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
	public static TSearchHandler Lowercase<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
	{
		searchHandler.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return searchHandler;
	}

	// SearchHandler has no event for the query, only a protected method for subclasses to override
	static TSearchHandler RunWhenQueryChanges<TSearchHandler>(TSearchHandler searchHandler, EventHandler<string?> handleQueryChanged)
		where TSearchHandler : SearchHandler
	{
		searchHandler.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == SearchHandler.QueryProperty.PropertyName)
			{
				handleQueryChanged(searchHandler, searchHandler.Query);
			}
		};

		return searchHandler;
	}
}