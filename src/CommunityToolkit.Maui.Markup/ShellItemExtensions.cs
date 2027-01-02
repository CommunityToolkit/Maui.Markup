namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ShellItem"/>, such as <see cref="FlyoutItem"/> and <see cref="TabBar"/>.</summary>
public static partial class ShellItemExtensions
{
	/// <summary>Adds the tabs to the end of <see cref="ShellItem.Items"/>, in order.</summary>
	/// <remarks>
	/// Calling it again adds to the existing tabs; it never replaces them.
	/// A <see cref="ShellContent"/> gives its tab its title, icon and badge. A <see cref="Tab"/> has its own.
	/// </remarks>
	/// <typeparam name="TShellItem">The type of the <paramref name="shellItem"/>.</typeparam>
	/// <param name="shellItem">The <see cref="ShellItem"/> that receives the tabs.</param>
	/// <param name="items">The tabs to add: a <see cref="Tab"/>, a <see cref="ShellContent"/> or a <see cref="ContentPage"/>. To add one only for some users, choose between two lists: <c>isAdmin ? [home, admin] : [home]</c>. For one that comes and goes while the app runs, always add it, and call <c>.IsVisible(isAdmin)</c> on it. To add a list, spread it: <c>[.. items.Select(CreateTab)]</c>.</param>
	/// <returns>The same <paramref name="shellItem"/>.</returns>
	public static TShellItem Items<TShellItem>(this TShellItem shellItem, params ReadOnlySpan<ShellSection> items) where TShellItem : ShellItem
	{
		foreach (var item in items)
		{
			shellItem.Items.Add(item);
		}

		return shellItem;
	}

	/// <summary>Sets <see cref="ShellItem.CurrentItem"/>: the tab that is shown.</summary>
	/// <typeparam name="TShellItem">The type of the <paramref name="shellItem"/>.</typeparam>
	/// <param name="shellItem">The <see cref="ShellItem"/> to change.</param>
	/// <param name="currentItem">The tab to show. Add it with <c>Items</c> too: <see cref="Shell"/> can't show a tab that isn't in <see cref="ShellItem.Items"/>.</param>
	/// <returns>The same <paramref name="shellItem"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="currentItem"/> is <see langword="null"/>.</exception>
	public static TShellItem CurrentItem<TShellItem>(this TShellItem shellItem, ShellSection currentItem) where TShellItem : ShellItem
	{
		// With null, .NET MAUI shows no page, and iOS throws InvalidOperationException
		ArgumentNullException.ThrowIfNull(currentItem);
		shellItem.CurrentItem = currentItem;
		return shellItem;
	}
}