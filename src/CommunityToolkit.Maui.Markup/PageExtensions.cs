namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Page"/>.</summary>
public static partial class PageExtensions
{
	/// <summary>Adds the menus to the end of <see cref="Page.MenuBarItems"/>, in order.</summary>
	/// <remarks>
	/// The menu bar shows on Windows and Mac Catalyst. Calling it again adds to the existing menus; it never replaces them. Inside a <see cref="Page"/> subclass, call it as <c>this.MenuBarItems(...)</c>.
	/// </remarks>
	/// <typeparam name="TPage">The type of the <paramref name="page"/>.</typeparam>
	/// <param name="page">The <see cref="Page"/> that receives the menus.</param>
	/// <param name="menuBarItems">The menus to add, such as File and Edit. For a menu that is only there sometimes, choose between two lists: <c>this.MenuBarItems(isAdmin ? [fileMenu, adminMenu] : [fileMenu])</c>.</param>
	/// <returns>The same <paramref name="page"/>, so calls chain.</returns>
	public static TPage MenuBarItems<TPage>(this TPage page, params ReadOnlySpan<MenuBarItem> menuBarItems)
		where TPage : Page
	{
		foreach (var menuBarItem in menuBarItems)
		{
			page.MenuBarItems.Add(menuBarItem);
		}

		return page;
	}

	/// <summary>Adds the items to the end of <see cref="Page.ToolbarItems"/>, in order.</summary>
	/// <remarks>
	/// Calling it again adds to the existing items; it never replaces them. Inside a <see cref="Page"/> subclass, call it as <c>this.ToolbarItems(...)</c>.
	/// </remarks>
	/// <typeparam name="TPage">The type of the <paramref name="page"/>.</typeparam>
	/// <param name="page">The <see cref="Page"/> that receives the items.</param>
	/// <param name="toolbarItems">The toolbar items to add. For an item that is only there sometimes, choose between two lists: <c>this.ToolbarItems(isAdmin ? [saveItem, deleteItem] : [saveItem])</c>. To add a list, spread it: <c>[.. actions.Select(CreateToolbarItem)]</c>.</param>
	/// <returns>The same <paramref name="page"/>, so calls chain.</returns>
	public static TPage ToolbarItems<TPage>(this TPage page, params ReadOnlySpan<ToolbarItem> toolbarItems)
		where TPage : Page
	{
		foreach (var toolbarItem in toolbarItems)
		{
			page.ToolbarItems.Add(toolbarItem);
		}

		return page;
	}
}