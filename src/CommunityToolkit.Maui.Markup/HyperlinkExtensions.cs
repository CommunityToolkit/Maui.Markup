using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods that turn text into a link.</summary>
public static class HyperlinkExtensions
{
	internal static ILauncher Launcher
	{
		get => field ??= Microsoft.Maui.ApplicationModel.Launcher.Default;
		set;
	}

	/// <summary>Underlines the text and opens <paramref name="url"/> in the device's default app for it when the text is tapped.</summary>
	/// <remarks>
	/// The text color stays as it is. On a <see cref="Label"/> the whole label is the link; use a <see cref="Span"/> to link part of a sentence.
	/// If the URL can't be opened, the tap does nothing and <see cref="System.Diagnostics.Trace"/> gets a message.
	/// Some URL schemes need platform setup, such as <c>queries</c> in the Android manifest or <c>LSApplicationQueriesSchemes</c> on iOS: see <see cref="Microsoft.Maui.ApplicationModel.Launcher"/>.
	/// </remarks>
	/// <typeparam name="TDecorableText">The type of the <paramref name="element"/>.</typeparam>
	/// <param name="element">The <see cref="Label"/> or <see cref="Span"/> to change.</param>
	/// <param name="url">The URL to open.</param>
	/// <returns>The same <paramref name="element"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="url"/> is <see langword="null"/>.</exception>
	public static TDecorableText Hyperlink<TDecorableText>(this TDecorableText element, Uri url)
		where TDecorableText : BindableObject, IGestureRecognizers, IDecorableTextElement
	{
		ArgumentNullException.ThrowIfNull(url);

		Func<Task> openUrl = () => OpenUrl(url);
		var tapGestureRecognizer = new TapGestureRecognizer();
		tapGestureRecognizer.Tapped += openUrl.Run;

		element.TextDecorations |= TextDecorations.Underline;
		element.GestureRecognizers.Add(tapGestureRecognizer);

		return element;
	}

	// A link that can't be opened must not crash the app, and a tap has no caller to report it to
	static async Task OpenUrl(Uri url)
	{
		try
		{
			if (!await Launcher.OpenAsync(url))
			{
				Trace.TraceWarning($"Hyperlink: no app opened {url}");
			}
		}
		catch (Exception exception)
		{
			Trace.TraceError($"Hyperlink: opening {url} failed. {exception}");
		}
	}
}