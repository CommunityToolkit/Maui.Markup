namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="Span"/>.</summary>
public static partial class SpanExtensions
{
	/// <summary>Sets <see cref="Span.Text"/> and <see cref="Span.TextColor"/>.</summary>
	/// <typeparam name="TSpan">The type of the <paramref name="span"/>.</typeparam>
	/// <param name="span">The <see cref="Span"/> to change.</param>
	/// <param name="text">The value for <see cref="Span.Text"/>.</param>
	/// <param name="textColor">The value for <see cref="Span.TextColor"/>.</param>
	/// <returns>The same <paramref name="span"/>, so calls chain.</returns>
	public static TSpan Text<TSpan>(this TSpan span, string? text, Color? textColor) where TSpan : Span
		=> span.Text(text).TextColor(textColor);

	/// <summary>Sets <see cref="Span.Style"/> from a typed <see cref="Markup.Style{T}"/>.</summary>
	/// <typeparam name="TSpan">The type of the <paramref name="span"/>.</typeparam>
	/// <param name="span">The <see cref="Span"/> to change.</param>
	/// <param name="style">The <see cref="Markup.Style{T}"/> to apply.</param>
	/// <returns>The same <paramref name="span"/>, so calls chain.</returns>
	public static TSpan Style<TSpan>(this TSpan span, Style<TSpan> style) where TSpan : Span
		=> span.Style(style.MauiStyle);

	/// <summary>Adds <see cref="Microsoft.Maui.TextDecorations.Underline"/> to <see cref="Span.TextDecorations"/>, and keeps the strikethrough that is set on the span.</summary>
	/// <typeparam name="TSpan">The type of the <paramref name="span"/>.</typeparam>
	/// <param name="span">The <see cref="Span"/> to change.</param>
	/// <returns>The same <paramref name="span"/>, so calls chain.</returns>
	public static TSpan Underline<TSpan>(this TSpan span) where TSpan : Span
	{
		span.TextDecorations |= Microsoft.Maui.TextDecorations.Underline;
		return span;
	}

	/// <summary>Adds <see cref="Microsoft.Maui.TextDecorations.Strikethrough"/> to <see cref="Span.TextDecorations"/>, and keeps the underline that is set on the span.</summary>
	/// <typeparam name="TSpan">The type of the <paramref name="span"/>.</typeparam>
	/// <param name="span">The <see cref="Span"/> to change.</param>
	/// <returns>The same <paramref name="span"/>, so calls chain.</returns>
	public static TSpan Strikethrough<TSpan>(this TSpan span) where TSpan : Span
	{
		span.TextDecorations |= Microsoft.Maui.TextDecorations.Strikethrough;
		return span;
	}

	/// <summary>Sets <see cref="Span.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish i becomes I, not İ.</remarks>
	/// <typeparam name="TSpan">The type of the <paramref name="span"/>.</typeparam>
	/// <param name="span">The <see cref="Span"/> to change.</param>
	/// <returns>The same <paramref name="span"/>, so calls chain.</returns>
	public static TSpan Uppercase<TSpan>(this TSpan span) where TSpan : Span
	{
		span.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return span;
	}

	/// <summary>Sets <see cref="Span.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish I becomes i, not ı.</remarks>
	/// <typeparam name="TSpan">The type of the <paramref name="span"/>.</typeparam>
	/// <param name="span">The <see cref="Span"/> to change.</param>
	/// <returns>The same <paramref name="span"/>, so calls chain.</returns>
	public static TSpan Lowercase<TSpan>(this TSpan span) where TSpan : Span
	{
		span.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return span;
	}
}