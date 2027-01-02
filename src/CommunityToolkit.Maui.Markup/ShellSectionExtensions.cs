namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ShellSection"/>, such as <see cref="Tab"/>.</summary>
public static partial class ShellSectionExtensions
{
	/// <summary>Adds the contents to the end of <see cref="ShellSection.Items"/>, in order. With more than one, the user switches between them inside the tab.</summary>
	/// <remarks>Calling it again adds to the existing contents; it never replaces them.</remarks>
	/// <typeparam name="TShellSection">The type of the <paramref name="shellSection"/>.</typeparam>
	/// <param name="shellSection">The <see cref="ShellSection"/> that receives the contents.</param>
	/// <param name="items">The contents to add: a <see cref="ShellContent"/> or a <see cref="ContentPage"/>. To add one only for some users, choose between two lists: <c>isAdmin ? [home, admin] : [home]</c>. For one that comes and goes while the app runs, always add it, and call <c>.IsVisible(isAdmin)</c> on it. To add a list, spread it: <c>[.. items.Select(CreateContent)]</c>.</param>
	/// <returns>The same <paramref name="shellSection"/>.</returns>
	public static TShellSection Items<TShellSection>(this TShellSection shellSection, params ReadOnlySpan<ShellContent> items) where TShellSection : ShellSection
	{
		foreach (var item in items)
		{
			shellSection.Items.Add(item);
		}

		return shellSection;
	}

	/// <summary>Sets <see cref="ShellSection.CurrentItem"/>: the content that is shown.</summary>
	/// <typeparam name="TShellSection">The type of the <paramref name="shellSection"/>.</typeparam>
	/// <param name="shellSection">The <see cref="ShellSection"/> to change.</param>
	/// <param name="currentItem">The content to show. Add it with <c>Items</c> too: <see cref="Shell"/> can't show a content that isn't in <see cref="ShellSection.Items"/>.</param>
	/// <returns>The same <paramref name="shellSection"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="currentItem"/> is <see langword="null"/>.</exception>
	public static TShellSection CurrentItem<TShellSection>(this TShellSection shellSection, ShellContent currentItem) where TShellSection : ShellSection
	{
		// With null, .NET MAUI shows no page
		ArgumentNullException.ThrowIfNull(currentItem);
		shellSection.CurrentItem = currentItem;
		return shellSection;
	}
}