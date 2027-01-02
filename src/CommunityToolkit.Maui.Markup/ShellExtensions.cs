using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension Methods for <see cref="Shell"/>
/// </summary>
public static partial class ShellExtensions
{
	/// <summary>Adds an async handler that runs when <see cref="Shell.Navigating"/> is raised. The navigation waits until the handler has finished.</summary>
	/// <typeparam name="TShell">The type of the <paramref name="shell"/>.</typeparam>
	/// <param name="shell">The <see cref="Shell"/> that raises the event.</param>
	/// <param name="handleNavigatingAsync">The async handler to run. An exception that it throws surfaces as in an <c>async void</c> event handler, and the navigation goes on.</param>
	/// <returns>The same <paramref name="shell"/>, so calls chain.</returns>
	/// <remarks>The navigation doesn't wait, and <see cref="ShellNavigatingEventArgs.Cancel"/> does nothing, when <see cref="ShellNavigatingEventArgs.CanCancel"/> is <see langword="false"/>, for example when the app sets <see cref="Shell.CurrentItem"/>. Nor does it wait when the user presses the Android back button on the first page of a tab. Override <see cref="Page.OnBackButtonPressed"/> on that page instead.</remarks>
	public static TShell OnNavigating<TShell>(this TShell shell, Func<Task> handleNavigatingAsync)
		where TShell : Shell
	{
		ArgumentNullException.ThrowIfNull(handleNavigatingAsync);

		return shell.OnNavigating((_, _) => handleNavigatingAsync());
	}

	/// <summary>Adds an async handler that runs when <see cref="Shell.Navigating"/> is raised. The navigation waits until the handler has finished, so the handler can call <see cref="ShellNavigatingEventArgs.Cancel"/> after an <see langword="await"/>.</summary>
	/// <typeparam name="TShell">The type of the <paramref name="shell"/>.</typeparam>
	/// <param name="shell">The <see cref="Shell"/> that raises the event.</param>
	/// <param name="handleNavigatingAsync">The async handler to run, which gets the event args. An exception that it throws surfaces as in an <c>async void</c> event handler, and the navigation goes on.</param>
	/// <returns>The same <paramref name="shell"/>, so calls chain.</returns>
	/// <remarks>To open another page instead, call <see cref="ShellNavigatingEventArgs.Cancel"/> first, then <see cref="Shell.GoToAsync(ShellNavigationState)"/>. The navigation doesn't wait, and <see cref="ShellNavigatingEventArgs.Cancel"/> does nothing, when <see cref="ShellNavigatingEventArgs.CanCancel"/> is <see langword="false"/>, for example when the app sets <see cref="Shell.CurrentItem"/>. Nor does it wait when the user presses the Android back button on the first page of a tab. Override <see cref="Page.OnBackButtonPressed"/> on that page instead.</remarks>
	public static TShell OnNavigating<TShell>(this TShell shell, Func<ShellNavigatingEventArgs, Task> handleNavigatingAsync)
		where TShell : Shell
	{
		ArgumentNullException.ThrowIfNull(handleNavigatingAsync);

		return shell.OnNavigating((_, e) => handleNavigatingAsync(e));
	}

	/// <summary>Adds an async handler that runs when <see cref="Shell.Navigating"/> is raised. The navigation waits until the handler has finished, so the handler can call <see cref="ShellNavigatingEventArgs.Cancel"/> after an <see langword="await"/>.</summary>
	/// <typeparam name="TShell">The type of the <paramref name="shell"/>.</typeparam>
	/// <param name="shell">The <see cref="Shell"/> that raises the event.</param>
	/// <param name="handleNavigatingAsync">The async handler to run, which gets the <paramref name="shell"/> and the event args. An exception that it throws surfaces as in an <c>async void</c> event handler, and the navigation goes on.</param>
	/// <returns>The same <paramref name="shell"/>, so calls chain.</returns>
	/// <remarks>To open another page instead, call <see cref="ShellNavigatingEventArgs.Cancel"/> first, then <see cref="Shell.GoToAsync(ShellNavigationState)"/>. The navigation doesn't wait, and <see cref="ShellNavigatingEventArgs.Cancel"/> does nothing, when <see cref="ShellNavigatingEventArgs.CanCancel"/> is <see langword="false"/>, for example when the app sets <see cref="Shell.CurrentItem"/>. Nor does it wait when the user presses the Android back button on the first page of a tab. Override <see cref="Page.OnBackButtonPressed"/> on that page instead.</remarks>
	public static TShell OnNavigating<TShell>(this TShell shell, Func<TShell, ShellNavigatingEventArgs, Task> handleNavigatingAsync)
		where TShell : Shell
	{
		ArgumentNullException.ThrowIfNull(handleNavigatingAsync);

		shell.Navigating += async (_, e) => await DeferNavigationUntilHandled(e, handleNavigatingAsync(shell, e));

		return shell;
	}

	/// <summary>Adds the items to the end of <see cref="Shell.Items"/>, in order.</summary>
	/// <remarks>
	/// Calling it again adds to the existing items; it never replaces them. Inside a <see cref="Shell"/> subclass, call it as <c>this.Items(...)</c>.
	/// Tabs that stand next to each other share one tab bar.
	/// </remarks>
	/// <typeparam name="TShell">The type of the <paramref name="shell"/>.</typeparam>
	/// <param name="shell">The <see cref="Shell"/> that receives the items.</param>
	/// <param name="items">The items to add: a <see cref="FlyoutItem"/>, a <see cref="TabBar"/>, a <see cref="Tab"/>, a <see cref="ShellContent"/>, a <see cref="MenuItem"/> or a <see cref="ContentPage"/>. To add one only for some users, choose between two lists: <c>isAdmin ? [home, admin] : [home]</c>. For one that comes and goes while the app runs, always add it, and call <c>.IsVisible(isAdmin)</c> on it, or <c>.ShellFlyoutItemIsVisible(isAdmin)</c> on a <see cref="MenuItem"/>. To add a list, spread it: <c>[.. items.Select(CreateItem)]</c>.</param>
	/// <returns>The same <paramref name="shell"/>.</returns>
	public static TShell Items<TShell>(this TShell shell, params ReadOnlySpan<ShellItem> items) where TShell : Shell
	{
		foreach (var item in items)
		{
			shell.Items.Add(item);
		}

		return shell;
	}

	/// <summary>Sets <see cref="Shell.CurrentItem"/>: the item that is shown. Call it after <c>Items</c>.</summary>
	/// <typeparam name="TShell">The type of the <paramref name="shell"/>.</typeparam>
	/// <param name="shell">The <see cref="Shell"/> to change.</param>
	/// <param name="currentItem">The item to show. For a tab inside a <see cref="TabBar"/>, pass the <see cref="Tab"/> or its <see cref="ShellContent"/>.</param>
	/// <returns>The same <paramref name="shell"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="currentItem"/> is <see langword="null"/>.</exception>
	/// <exception cref="NullReferenceException"><paramref name="currentItem"/> is a <see cref="TabBar"/>, <see cref="FlyoutItem"/> or <see cref="Tab"/> without a visible item, a hidden <see cref="Tab"/> or <see cref="ShellContent"/> that stands directly in the <see cref="Shell"/>, or a <see cref="MenuItem"/>.</exception>
	public static TShell CurrentItem<TShell>(this TShell shell, ShellItem currentItem) where TShell : Shell
	{
		// .NET MAUI throws NullReferenceException for null once an item is current
		ArgumentNullException.ThrowIfNull(currentItem);
		shell.CurrentItem = currentItem;
		return shell;
	}

	/// <summary>Registers a page that <see cref="Shell.GoToAsync(ShellNavigationState)"/> can open by its route, with <see cref="Routing.RegisterRoute(string, Type)"/>.</summary>
	/// <remarks>
	/// Routes are registered for the whole app, not for this <see cref="Shell"/> only. Registering the same page for the same route again changes nothing.
	/// The app's services create the page, so its constructor can take registered services.
	/// It returns a <see cref="Shell"/>, so call the methods of your own subclass before it.
	/// </remarks>
	/// <typeparam name="TPage">The type of the page that the route opens.</typeparam>
	/// <param name="shell">The <see cref="Shell"/> to return.</param>
	/// <param name="route">The route, for example <c>"details"</c>.</param>
	/// <returns>The same <paramref name="shell"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="route"/> is <see langword="null"/> or empty.</exception>
	/// <exception cref="ArgumentException"><paramref name="route"/> already opens another page.</exception>
	public static Shell RegisterRoute<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage>(this Shell shell, string route) where TPage : Page
	{
		Routing.RegisterRoute(route, typeof(TPage));
		return shell;
	}

	static async Task DeferNavigationUntilHandled(ShellNavigatingEventArgs e, Task handleNavigatingTask)
	{
		// GetDeferral throws when another handler's deferral has already completed, so a handler that is done must not take one.
		// It returns null when the navigation can't be canceled.
		var deferral = handleNavigatingTask.IsCompleted ? null : e.GetDeferral();

		try
		{
			// Never complete the deferral while .NET MAUI still raises the event: the next handler couldn't take one
			await handleNavigatingTask.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | (deferral is null ? ConfigureAwaitOptions.None : ConfigureAwaitOptions.ForceYielding));
		}
		finally
		{
			deferral?.Complete();
		}
	}
}