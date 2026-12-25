namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension Methods for Label
/// </summary>
public static partial class LabelExtensions
{
	/// <summary>
	/// Sets Formatted Text
	/// </summary>
	/// <typeparam name="TLabel"></typeparam>
	/// <param name="label"></param>
	/// <param name="spans"></param>
	/// <returns>Label with added FormattedText</returns>
	public static TLabel FormattedText<TLabel>(this TLabel label, params ReadOnlySpan<Span> spans) where TLabel : Label
	{
		label.FormattedText = new FormattedString();

		foreach (var span in spans)
		{
			label.FormattedText.Spans.Add(span);
		}

		return label;
	}

	/// <summary>Adds <paramref name="spans"/> after the spans that <see cref="Label.FormattedText"/> already has, and creates it when it is <see langword="null"/>. <see langword="null"/> spans are skipped.</summary>
	/// <remarks>Setting <see cref="Label.FormattedText"/> clears <see cref="Label.Text"/>.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <param name="spans">The spans to add.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel AddSpans<TLabel>(this TLabel label, params ReadOnlySpan<Span?> spans) where TLabel : Label
	{
		label.FormattedText ??= new FormattedString();
		label.FormattedText.Spans(spans);

		return label;
	}

	/// <summary>Adds <see cref="Microsoft.Maui.TextDecorations.Underline"/> to <see cref="Label.TextDecorations"/>, and keeps the strikethrough that is set.</summary>
	/// <remarks>On iOS and Mac Catalyst, a label with spans ignores it, so call <see cref="SpanExtensions.Underline{TSpan}(TSpan)"/> on each span.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Underline<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextDecorations |= Microsoft.Maui.TextDecorations.Underline;
		return label;
	}

	/// <summary>Adds <see cref="Microsoft.Maui.TextDecorations.Strikethrough"/> to <see cref="Label.TextDecorations"/>, and keeps the underline that is set.</summary>
	/// <remarks>On iOS and Mac Catalyst, a label with spans ignores it, so call <see cref="SpanExtensions.Strikethrough{TSpan}(TSpan)"/> on each span.</remarks>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Strikethrough<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextDecorations |= Microsoft.Maui.TextDecorations.Strikethrough;
		return label;
	}

	/// <summary>Sets <see cref="Label.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Uppercase<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return label;
	}

	/// <summary>Sets <see cref="Label.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <typeparam name="TLabel">The type of the <paramref name="label"/>.</typeparam>
	/// <param name="label">The <see cref="Label"/> to change.</param>
	/// <returns>The same <paramref name="label"/>, so calls chain.</returns>
	public static TLabel Lowercase<TLabel>(this TLabel label) where TLabel : Label
	{
		label.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return label;
	}
}