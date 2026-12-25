namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for the menus that hold other menu items: <see cref="MenuBarItem"/>, <see cref="MenuFlyoutSubItem"/> and <see cref="MenuFlyout"/>.</summary>
public static partial class MenuElementExtensions
{
	/// <summary>Adds the items to the end of the menu, in order, and skips every <see langword="null"/>.</summary>
	/// <remarks>
	/// Calling it again adds to the existing items; it never replaces them.
	/// On Mac Catalyst, every item needs a <see cref="MenuItem.Text"/>, or the app throws an exception when it builds the menu: a <see cref="MenuFlyoutItem"/> needs one that isn't <see langword="null"/>, and a <see cref="MenuFlyoutSubItem"/> one that isn't blank.
	/// </remarks>
	/// <typeparam name="TMenu">The type of the <paramref name="menu"/>.</typeparam>
	/// <param name="menu">The <see cref="MenuBarItem"/>, <see cref="MenuFlyoutSubItem"/> or <see cref="MenuFlyout"/> that receives the items.</param>
	/// <param name="items">The items to add: <see cref="MenuFlyoutItem"/>, <see cref="MenuFlyoutSubItem"/> for a submenu, or <see cref="MenuFlyoutSeparator"/> for a line. A <see langword="null"/> entry is ignored, so a condition can be written inline: <c>isAdmin ? adminItem : null</c>. To add a list, spread it: <c>[.. recentFiles.Select(CreateItem)]</c>.</param>
	/// <returns>The same <paramref name="menu"/>, so calls chain.</returns>
	public static TMenu Items<TMenu>(this TMenu menu, params ReadOnlySpan<IMenuElement?> items)
		where TMenu : Element, IList<IMenuElement>
	{
		foreach (var item in items)
		{
			if (item is not null)
			{
				menu.Add(item);
			}
		}

		return menu;
	}
}