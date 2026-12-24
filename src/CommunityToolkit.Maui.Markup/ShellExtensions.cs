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