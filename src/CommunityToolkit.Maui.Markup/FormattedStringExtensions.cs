namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="FormattedString"/>.</summary>
public static partial class FormattedStringExtensions
{
	/// <summary>Adds <paramref name="spans"/> to <see cref="FormattedString.Spans"/>. <see langword="null"/> spans are skipped.</summary>
	/// <typeparam name="TFormattedString">The type of the <paramref name="formattedString"/>.</typeparam>
	/// <param name="formattedString">The <see cref="FormattedString"/> to change.</param>
	/// <param name="spans">The spans to add.</param>
	/// <returns>The same <paramref name="formattedString"/>, so calls chain.</returns>
	public static TFormattedString Spans<TFormattedString>(this TFormattedString formattedString, params ReadOnlySpan<Span?> spans) where TFormattedString : FormattedString
	{
		foreach (var span in spans)
		{
			if (span is not null)
			{
				formattedString.Spans.Add(span);
			}
		}

		return formattedString;
	}
}