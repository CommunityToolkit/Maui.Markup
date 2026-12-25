namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="FormattedString"/>.</summary>
public static partial class FormattedStringExtensions
{
	/// <summary>Adds <paramref name="spans"/> to <see cref="FormattedString.Spans"/>, after the ones that are there.</summary>
	/// <typeparam name="TFormattedString">The type of the <paramref name="formattedString"/>.</typeparam>
	/// <param name="formattedString">The <see cref="FormattedString"/> to change.</param>
	/// <param name="spans">The spans to add. To add one only sometimes, pass a list: <c>isAdmin ? [name, badge] : [name]</c>.</param>
	/// <returns>The same <paramref name="formattedString"/>, so calls chain.</returns>
	public static TFormattedString Spans<TFormattedString>(this TFormattedString formattedString, params ReadOnlySpan<Span> spans) where TFormattedString : FormattedString
	{
		foreach (var span in spans)
		{
			formattedString.Spans.Add(span);
		}

		return formattedString;
	}
}