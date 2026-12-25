namespace CommunityToolkit.Maui.Markup
{
	// The extensions in these sub-namespaces are designed to be used together with the extensions in the parent namespace.
	// Keep them in a single file for better maintainability
	namespace LeftToRight
	{
		/// <summary>Markup methods that align the text of a <see cref="SearchHandler"/> in a left-to-right layout.</summary>
		public static partial class SearchHandlerTextAlignmentExtensions
		{
			/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.Start"/>.</summary>
			/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
			/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
			/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
			public static TSearchHandler TextLeft<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
			{
				searchHandler.HorizontalTextAlignment = TextAlignment.Start;
				return searchHandler;
			}

			/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.End"/>.</summary>
			/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
			/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
			/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
			public static TSearchHandler TextRight<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
			{
				searchHandler.HorizontalTextAlignment = TextAlignment.End;
				return searchHandler;
			}
		}
	}

	namespace RightToLeft
	{
		/// <summary>Markup methods that align the text of a <see cref="SearchHandler"/> in a right-to-left layout.</summary>
		public static partial class SearchHandlerTextAlignmentExtensions
		{
			/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.End"/>.</summary>
			/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
			/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
			/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
			public static TSearchHandler TextLeft<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
			{
				searchHandler.HorizontalTextAlignment = TextAlignment.End;
				return searchHandler;
			}

			/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.Start"/>.</summary>
			/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
			/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
			/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
			public static TSearchHandler TextRight<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
			{
				searchHandler.HorizontalTextAlignment = TextAlignment.Start;
				return searchHandler;
			}
		}
	}

	/// <summary>Markup methods for <see cref="SearchHandler"/>.</summary>
	public static partial class SearchHandlerExtensions
	{
		/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.Start"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextStart<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.HorizontalTextAlignment = TextAlignment.Start;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.Center"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextCenterHorizontal<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.HorizontalTextAlignment = TextAlignment.Center;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.End"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextEnd<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.HorizontalTextAlignment = TextAlignment.End;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> to <see cref="TextAlignment.Justify"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextJustify<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.HorizontalTextAlignment = TextAlignment.Justify;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.VerticalTextAlignment"/> to <see cref="TextAlignment.Start"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextTop<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.VerticalTextAlignment = TextAlignment.Start;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.VerticalTextAlignment"/> to <see cref="TextAlignment.Center"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextCenterVertical<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.VerticalTextAlignment = TextAlignment.Center;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.VerticalTextAlignment"/> to <see cref="TextAlignment.End"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextBottom<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.VerticalTextAlignment = TextAlignment.End;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.HorizontalTextAlignment"/> and <see cref="SearchHandler.VerticalTextAlignment"/> to <see cref="TextAlignment.Center"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler TextCenter<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.HorizontalTextAlignment = TextAlignment.Center;
			searchHandler.VerticalTextAlignment = TextAlignment.Center;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler Uppercase<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
			return searchHandler;
		}

		/// <summary>Sets <see cref="SearchHandler.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
		/// <typeparam name="TSearchHandler">The type of the <paramref name="searchHandler"/>.</typeparam>
		/// <param name="searchHandler">The <see cref="SearchHandler"/> to change.</param>
		/// <returns>The same <paramref name="searchHandler"/>, so calls chain.</returns>
		public static TSearchHandler Lowercase<TSearchHandler>(this TSearchHandler searchHandler) where TSearchHandler : SearchHandler
		{
			searchHandler.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
			return searchHandler;
		}
	}
}