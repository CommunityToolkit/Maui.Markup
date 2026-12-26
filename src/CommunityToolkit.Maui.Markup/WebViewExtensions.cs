namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="WebView"/>.</summary>
public static partial class WebViewExtensions
{
	/// <summary>Sets <see cref="WebView.Source"/> to a page that is made from HTML text.</summary>
	/// <typeparam name="TWebView">The type of the <paramref name="webView"/>.</typeparam>
	/// <param name="webView">The <see cref="WebView"/> to change.</param>
	/// <param name="html">The HTML to show.</param>
	/// <param name="baseUrl">The address that relative links, images and scripts in <paramref name="html"/> start from, such as <c>https://example.com/</c>. With <see langword="null"/>, they start from the app's own files.</param>
	/// <returns>The same <paramref name="webView"/>, so calls chain.</returns>
	/// <remarks>To bind the HTML, set <see cref="WebView.Source"/> to an <see cref="HtmlWebViewSource"/> and bind its <see cref="HtmlWebViewSource.Html"/>.</remarks>
	public static TWebView SourceFromHtml<TWebView>(this TWebView webView, string? html, string? baseUrl = null) where TWebView : WebView
	{
		webView.Source = new HtmlWebViewSource { Html = html, BaseUrl = baseUrl };
		return webView;
	}
}