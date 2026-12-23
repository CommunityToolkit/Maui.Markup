namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Border"/>.</summary>
public static partial class BorderExtensions
{
	/// <summary>Sets <see cref="Border.Content"/>, the single view shown inside the border.</summary>
	/// <typeparam name="TBorder">The type of the <paramref name="border"/>.</typeparam>
	/// <param name="border">The border to change.</param>
	/// <param name="content">The view to show, or <see langword="null"/> to remove the current content.</param>
	/// <returns>The same <paramref name="border"/>.</returns>
	public static TBorder Content<TBorder>(this TBorder border, View? content)
		where TBorder : Border
	{
		border.Content = content;
		return border;
	}
}