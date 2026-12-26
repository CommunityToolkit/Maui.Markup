namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for the menus that hold other menu items: <see cref="MenuBarItem"/>, <see cref="MenuFlyoutSubItem"/> and <see cref="MenuFlyout"/>.</summary>
public static partial class MenuElementExtensions
{
	/// <summary>Adds the items to the end of the menu, in order.</summary>
	/// <remarks>
	/// Calling it again adds to the existing items; it never replaces them.
	/// A menu can't show a <see cref="MenuItem"/>, <see cref="ToolbarItem"/> or <see cref="SwipeItem"/>: the app throws an exception when it builds the menu (MCTM023). An item class of your own can derive from <see cref="MenuFlyoutItem"/>. Any other <see cref="IMenuElement"/> of your own has to derive from <see cref="Element"/> and needs its own handler.
	/// On Mac Catalyst, every item except a <see cref="MenuFlyoutSeparator"/> needs a <see cref="MenuItem.Text"/>, or the app throws an exception when it builds the menu: a <see cref="MenuFlyoutItem"/> needs one that isn't <see langword="null"/>, and a <see cref="MenuFlyoutSubItem"/> one that isn't blank.
	/// </remarks>
	/// <typeparam name="TMenu">The type of the <paramref name="menu"/>.</typeparam>
	/// <param name="menu">The <see cref="MenuBarItem"/>, <see cref="MenuFlyoutSubItem"/> or <see cref="MenuFlyout"/> that receives the items.</param>
	/// <param name="items">The items to add: <see cref="MenuFlyoutItem"/>, <see cref="MenuFlyoutSubItem"/> for a submenu, or <see cref="MenuFlyoutSeparator"/> for a line. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [openItem, deleteItem] : [openItem]</c>. To add a list, spread it: <c>[.. recentFiles.Select(CreateItem)]</c>.</param>
	/// <returns>The same <paramref name="menu"/>, so calls chain.</returns>
	public static TMenu Items<TMenu>(this TMenu menu, params ReadOnlySpan<IMenuElement> items)
		where TMenu : Element, IList<IMenuElement>
	{
		foreach (var item in items)
		{
			menu.Add(item);
		}

		return menu;
	}
}