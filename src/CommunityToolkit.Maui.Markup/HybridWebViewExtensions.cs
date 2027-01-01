namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="HybridWebView"/>.</summary>
public static partial class HybridWebViewExtensions
{
	// .NET MAUI's property is nullable, but null crashes the app when the page loads
	/// <summary>Sets <see cref="HybridWebView.DefaultFile"/>: the page to load first, a file in the folder that <see cref="HybridWebView.HybridRoot"/> names. .NET MAUI's default is <c>index.html</c>.</summary>
	/// <typeparam name="THybridWebView">The type of the <paramref name="hybridWebView"/>.</typeparam>
	/// <param name="hybridWebView">The <see cref="HybridWebView"/> to change.</param>
	/// <param name="defaultFile">The value for <see cref="HybridWebView.DefaultFile"/>, such as <c>app.html</c>.</param>
	/// <returns>The same <paramref name="hybridWebView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="defaultFile"/> is <see langword="null"/>.</exception>
	/// <remarks>Set it before the <see cref="HybridWebView"/> is shown: .NET MAUI reads it when the page loads. A binding to <see cref="HybridWebView.DefaultFile"/> must not give <see langword="null"/> either: the app crashes when the page loads.</remarks>
	public static THybridWebView DefaultFile<THybridWebView>(this THybridWebView hybridWebView, string defaultFile) where THybridWebView : HybridWebView
	{
		ArgumentNullException.ThrowIfNull(defaultFile);

		hybridWebView.DefaultFile = defaultFile;
		return hybridWebView;
	}

	// .NET MAUI's property is nullable, but null crashes the app when the page loads
	/// <summary>Sets <see cref="HybridWebView.HybridRoot"/>: the folder in the app's Resources/Raw folder that has the web files. .NET MAUI's default is <c>wwwroot</c>.</summary>
	/// <typeparam name="THybridWebView">The type of the <paramref name="hybridWebView"/>.</typeparam>
	/// <param name="hybridWebView">The <see cref="HybridWebView"/> to change.</param>
	/// <param name="hybridRoot">The value for <see cref="HybridWebView.HybridRoot"/>, such as <c>web</c> for <c>Resources/Raw/web</c>.</param>
	/// <returns>The same <paramref name="hybridWebView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="hybridRoot"/> is <see langword="null"/>.</exception>
	/// <remarks>Set it before the <see cref="HybridWebView"/> is shown: .NET MAUI reads it when the page loads. A binding to <see cref="HybridWebView.HybridRoot"/> must not give <see langword="null"/> either: the app crashes when the page loads.</remarks>
	public static THybridWebView HybridRoot<THybridWebView>(this THybridWebView hybridWebView, string hybridRoot) where THybridWebView : HybridWebView
	{
		ArgumentNullException.ThrowIfNull(hybridRoot);

		hybridWebView.HybridRoot = hybridRoot;
		return hybridWebView;
	}
}