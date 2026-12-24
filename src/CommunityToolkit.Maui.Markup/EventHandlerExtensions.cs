using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

// A generated method subscribes with `button.Clicked += handleClicked.Run;`, so that hundreds of methods share these six and need no closures
static class EventHandlerExtensions
{
	static readonly ConditionalWeakTable<object, List<object>> handlersByOwner = [];

	public static void Run(this Action handle, object? sender, object? args) => handle();

	public static void Run<TArgs>(this Action<TArgs> handle, object? sender, TArgs args) => handle(args);

	public static void Run<TSender, TArgs>(this Action<TSender, TArgs> handle, object? sender, TArgs args) => handle((TSender)sender!, args);

	// async void, so that an exception surfaces as it does in an app's own async event handler
	public static async void Run(this Func<Task> handleAsync, object? sender, object? args) => await handleAsync();

	public static async void Run<TArgs>(this Func<TArgs, Task> handleAsync, object? sender, TArgs args) => await handleAsync(args);

	public static async void Run<TSender, TArgs>(this Func<TSender, TArgs, Task> handleAsync, object? sender, TArgs args) => await handleAsync((TSender)sender!, args);

	// MAUI keeps a handler of Application.RequestedThemeChanged only while the object that it belongs to is in memory.
	// Markup's own handler must live as long as that object, or the app's handler would stop running at the next garbage collection.
	public static EventHandler<TArgs> KeepAlive<TArgs>(object owner, EventHandler<TArgs> run)
	{
		// MAUI calls this event's handlers through reflection, which fails for a delegate of an extension method
		EventHandler<TArgs> handler = (sender, args) => run(sender, args);
		handlersByOwner.GetOrCreateValue(owner).Add(handler);

		return handler;
	}
}