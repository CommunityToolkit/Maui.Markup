namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension Methods for Label
/// </summary>
public static partial class LabelExtensions
{
	/// <summary>Replaces the spans of <see cref="Label.FormattedText"/> with <paramref name="spans"/>, and clears <see cref="Label.Text"/>. To keep the spans that are there, call <c>AddSpans</c>.</summary>
	/// <remarks>For a <see cref="FormattedString"/> that you already have, call <c>Set(Label.FormattedTextProperty, formattedString)</c>.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <param name="spans">The new spans of the label.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel FormattedText<TLabel>(this TLabel label, params ReadOnlySpan<Span> spans) where TLabel : Label
	{
		label.FormattedText = new FormattedString();

		foreach (var span in spans)
		{
			label.FormattedText.Spans.Add(span);
		}

		return label;
	}

	/// <summary>Adds <paramref name="spans"/> after the spans that <see cref="Label.FormattedText"/> already has. <see langword="null"/> spans are skipped, and a call with no span to add changes nothing.</summary>
	/// <remarks>When <see cref="Label.FormattedText"/> is <see langword="null"/>, the first span creates it, which clears <see cref="Label.Text"/>.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <param name="spans">The spans to add.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel AddSpans<TLabel>(this TLabel label, params ReadOnlySpan<Span?> spans) where TLabel : Label
	{
		foreach (var span in spans)
		{
			if (span is not null)
			{
				(label.FormattedText ??= new FormattedString()).Spans.Add(span);
			}
		}

		return label;
	}

	// The .NET MAUI limit in the remarks of Underline and Strikethrough: dotnet/maui#42423
	/// <summary>Adds <see cref="Microsoft.Maui.TextDecorations.Underline"/> to <see cref="Label.TextDecorations"/>, and keeps the strikethrough that is set.</summary>
	/// <remarks>In .NET MAUI 11 on iOS and Mac Catalyst, a label with spans ignores it, so call <see cref="SpanExtensions.Underline{TSpan}(TSpan)"/> on each span.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Underline<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextDecorations |= Microsoft.Maui.TextDecorations.Underline;
		return label;
	}

	/// <summary>Adds <see cref="Microsoft.Maui.TextDecorations.Strikethrough"/> to <see cref="Label.TextDecorations"/>, and keeps the underline that is set.</summary>
	/// <remarks>In .NET MAUI 11 on iOS and Mac Catalyst, a label with spans ignores it, so call <see cref="SpanExtensions.Strikethrough{TSpan}(TSpan)"/> on each span.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Strikethrough<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextDecorations |= Microsoft.Maui.TextDecorations.Strikethrough;
		return label;
	}

	/// <summary>Sets <see cref="Label.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish i becomes I, not İ.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Uppercase<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return label;
	}

	/// <summary>Sets <see cref="Label.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish I becomes i, not ı.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Lowercase<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return label;
	}
}