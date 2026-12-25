using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods that turn text into a link.</summary>
public static class HyperlinkExtensions
{
	static readonly Command<Uri> openUrlCommand = new(static url => EventHandlerExtensions.Run<Uri>(OpenUrl, null, url));

	internal static ILauncher Launcher
	{
		get => field ??= Microsoft.Maui.ApplicationModel.Launcher.Default;
		set;
	}

	// The .NET MAUI limits in the remarks: dotnet/maui#42423 (underline) and dotnet/maui#42422 (padding)
	/// <summary>Underlines the text and opens <paramref name="url"/> in the device's default app for it when the text is tapped.</summary>
	/// <remarks>
	/// <para>The text color stays as it is. On a <see cref="Label"/> the whole label is the link; use a <see cref="Span"/> to link part of a sentence. In .NET MAUI 11, a screen reader doesn't get a linked span as a link of its own, so put an important link in its own <see cref="Label"/>.</para>
	/// <para>Calling it again changes the URL. The URL is fixed, so for a URL from a binding (in a <see cref="DataTemplate"/>, for example), or to react when a link can't open, use <c>Underline()</c> with <c>BindTapGesture(...)</c> or <c>TapGesture(...)</c>.</para>
	/// <para>If the URL can't be opened, the tap does nothing and <see cref="System.Diagnostics.Trace"/> gets a message.</para>
	/// <para>In .NET MAUI 11 on iOS and Mac Catalyst, a label with spans doesn't show its own underline, so link its spans instead. There, <see cref="Label.Padding"/> also moves the tap area of a linked span away from its text, so give the label a <see cref="View.Margin"/> instead.</para>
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

		element.TextDecorations |= TextDecorations.Underline;
		GetOrAddLink(element).CommandParameter = url;

		return element;
	}

	// A reused list row can call Hyperlink again, and a second gesture would open both URLs
	static TapGestureRecognizer GetOrAddLink(IGestureRecognizers element)
	{
		if (element.GestureRecognizers.OfType<TapGestureRecognizer>().FirstOrDefault(static recognizer => recognizer.Command == openUrlCommand) is TapGestureRecognizer existingLink)
		{
			return existingLink;
		}

		var link = new TapGestureRecognizer { Command = openUrlCommand };
		element.GestureRecognizers.Add(link);

		return link;
	}

	// A link that can't be opened must not crash the app, and a tap has no caller to report it to
	static async Task OpenUrl(Uri url)
	{
		try
		{
			if (!await Launcher.OpenAsync(url))
			{
				Trace.TraceWarning($"Hyperlink: no app opened {GetLoggableUrl(url)}");
			}
		}
		catch (Exception exception)
		{
			Trace.TraceError($"Hyperlink: opening {GetLoggableUrl(url)} failed. {exception}");
		}
	}

	// A query or fragment can hold a token, and Trace also writes to the device's log in a Release build
	static string GetLoggableUrl(Uri url) => url.OriginalString.Split('?', '#')[0];
}