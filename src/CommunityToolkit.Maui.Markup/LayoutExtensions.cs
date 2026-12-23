namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Layout"/>.</summary>
public static partial class LayoutExtensions
{
	/// <summary>Adds the children to the end of <see cref="Layout.Children"/>, in order, and skips every <see langword="null"/>.</summary>
	/// <remarks>
	/// Calling it again adds to the existing children; it never replaces them. Inside a <see cref="Layout"/> subclass, call it as <c>this.Children(...)</c>.
	/// </remarks>
	/// <typeparam name="TLayout">The type of the <paramref name="layout"/>.</typeparam>
	/// <param name="layout">The layout that receives the children.</param>
	/// <param name="children">The views to add. A <see langword="null"/> entry is ignored, so a condition can be written inline: <c>isAdmin ? adminButton : null</c>. To add a list, spread it: <c>[.. items.Select(CreateRow)]</c>.</param>
	/// <returns>The same <paramref name="layout"/>.</returns>
	public static TLayout Children<TLayout>(this TLayout layout, params ReadOnlySpan<IView?> children)
		where TLayout : Layout
	{
		foreach (var child in children)
		{
			if (child is not null)
			{
				layout.Children.Add(child);
			}
		}

		return layout;
	}
}