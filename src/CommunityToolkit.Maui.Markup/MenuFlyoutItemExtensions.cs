namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="MenuFlyoutItem"/>.</summary>
public static partial class MenuFlyoutItemExtensions
{
	/// <summary>Adds a keyboard shortcut to <see cref="MenuFlyoutItem.KeyboardAccelerators"/>, such as Ctrl+N: <c>.KeyboardAccelerator(KeyboardAcceleratorModifiers.Ctrl, "N")</c>.</summary>
	/// <remarks>
	/// Letters work the same on Windows and Mac Catalyst. Special keys have a different name on each: F5 is <c>"F5"</c> on Windows and <c>"UIKeyInputF5"</c> on Mac Catalyst.
	/// <see cref="KeyboardAcceleratorModifiers.Ctrl"/> is the Control key on a Mac, and <see cref="KeyboardAcceleratorModifiers.Cmd"/> is the Command key. For Ctrl+N on Windows and Command+N on a Mac, choose by platform: <c>OperatingSystem.IsWindows() ? KeyboardAcceleratorModifiers.Ctrl : KeyboardAcceleratorModifiers.Cmd</c>.
	/// Don't add both shortcuts: Windows ignores <see cref="KeyboardAcceleratorModifiers.Cmd"/>, so Cmd+N runs there when the user presses N alone.
	/// Windows uses all shortcuts of an item, Mac Catalyst only the first one. Mac Catalyst ignores a shortcut on a <see cref="MenuFlyoutSubItem"/> itself and on the items of a context menu.
	/// </remarks>
	/// <typeparam name="TMenuFlyoutItem">The type of the <paramref name="menuFlyoutItem"/>.</typeparam>
	/// <param name="menuFlyoutItem">The <see cref="MenuFlyoutItem"/> that the shortcut runs.</param>
	/// <param name="modifiers">The keys to hold down. Combine several with <c>|</c>: <c>KeyboardAcceleratorModifiers.Ctrl | KeyboardAcceleratorModifiers.Shift</c>.</param>
	/// <param name="key">The key to press, such as <c>"N"</c>.</param>
	/// <returns>The same <paramref name="menuFlyoutItem"/>, so calls chain.</returns>
	public static TMenuFlyoutItem KeyboardAccelerator<TMenuFlyoutItem>(this TMenuFlyoutItem menuFlyoutItem, KeyboardAcceleratorModifiers modifiers, string key)
		where TMenuFlyoutItem : MenuFlyoutItem
	{
		menuFlyoutItem.KeyboardAccelerators.Add(new global::Microsoft.Maui.Controls.KeyboardAccelerator { Modifiers = modifiers, Key = key });
		return menuFlyoutItem;
	}

	/// <summary>Adds a keyboard shortcut without modifier keys to <see cref="MenuFlyoutItem.KeyboardAccelerators"/>.</summary>
	/// <remarks>
	/// Letters work the same on Windows and Mac Catalyst. Special keys have a different name on each: F5 is <c>"F5"</c> on Windows and <c>"UIKeyInputF5"</c> on Mac Catalyst.
	/// Windows uses all shortcuts of an item, Mac Catalyst only the first one. Mac Catalyst ignores a shortcut on a <see cref="MenuFlyoutSubItem"/> itself and on the items of a context menu.
	/// </remarks>
	/// <typeparam name="TMenuFlyoutItem">The type of the <paramref name="menuFlyoutItem"/>.</typeparam>
	/// <param name="menuFlyoutItem">The <see cref="MenuFlyoutItem"/> that the shortcut runs.</param>
	/// <param name="key">The key to press.</param>
	/// <returns>The same <paramref name="menuFlyoutItem"/>, so calls chain.</returns>
	public static TMenuFlyoutItem KeyboardAccelerator<TMenuFlyoutItem>(this TMenuFlyoutItem menuFlyoutItem, string key)
		where TMenuFlyoutItem : MenuFlyoutItem
		=> menuFlyoutItem.KeyboardAccelerator(KeyboardAcceleratorModifiers.None, key);

	/// <summary>Adds the keyboard shortcuts to the end of <see cref="MenuFlyoutItem.KeyboardAccelerators"/>, and skips every <see langword="null"/>.</summary>
	/// <remarks>
	/// Calling it again adds to the existing shortcuts; it never replaces them.
	/// Windows ignores <see cref="KeyboardAcceleratorModifiers.Cmd"/>, so Cmd+N runs there when the user presses N alone.
	/// Windows uses all shortcuts of an item, Mac Catalyst only the first one. Mac Catalyst ignores a shortcut on a <see cref="MenuFlyoutSubItem"/> itself and on the items of a context menu.
	/// </remarks>
	/// <typeparam name="TMenuFlyoutItem">The type of the <paramref name="menuFlyoutItem"/>.</typeparam>
	/// <param name="menuFlyoutItem">The <see cref="MenuFlyoutItem"/> that the shortcuts run.</param>
	/// <param name="keyboardAccelerators">The shortcuts to add. A <see langword="null"/> entry is ignored.</param>
	/// <returns>The same <paramref name="menuFlyoutItem"/>, so calls chain.</returns>
	public static TMenuFlyoutItem KeyboardAccelerators<TMenuFlyoutItem>(this TMenuFlyoutItem menuFlyoutItem, params ReadOnlySpan<KeyboardAccelerator?> keyboardAccelerators)
		where TMenuFlyoutItem : MenuFlyoutItem
	{
		foreach (var keyboardAccelerator in keyboardAccelerators)
		{
			if (keyboardAccelerator is not null)
			{
				menuFlyoutItem.KeyboardAccelerators.Add(keyboardAccelerator);
			}
		}

		return menuFlyoutItem;
	}
}