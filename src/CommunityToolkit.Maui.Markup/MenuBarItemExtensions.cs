namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="MenuBarItem"/>.</summary>
public static partial class MenuBarItemExtensions
{
	// Mac Catalyst throws for a menu without a title, so the parameter isn't nullable as .NET MAUI's property is
	/// <summary>Sets <see cref="MenuBarItem.Text"/>: the menu's title. On Mac Catalyst, a menu without a title throws an exception, and a menu named like a system menu, such as File or Edit, adds its items to that menu.</summary>
	/// <typeparam name="TMenuBarItem">The type of the <paramref name="menuBarItem"/>.</typeparam>
	/// <param name="menuBarItem">The <see cref="MenuBarItem"/> to change.</param>
	/// <param name="text">The value for <see cref="MenuBarItem.Text"/>.</param>
	/// <returns>The same <paramref name="menuBarItem"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
	public static TMenuBarItem Text<TMenuBarItem>(this TMenuBarItem menuBarItem, string text)
		where TMenuBarItem : MenuBarItem
	{
		ArgumentNullException.ThrowIfNull(text);

		menuBarItem.Text = text;
		return menuBarItem;
	}
}