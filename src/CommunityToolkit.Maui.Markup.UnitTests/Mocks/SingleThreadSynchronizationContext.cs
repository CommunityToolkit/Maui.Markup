using System.Collections.Concurrent;

namespace CommunityToolkit.Maui.Markup.UnitTests.Mocks;

// Runs posted work later and on the same thread, as the UI thread does. An exception of an async void method ends Run.
sealed class SingleThreadSynchronizationContext : SynchronizationContext
{
	readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> queue = [];

	public static void Run(Func<Task> runAsync)
	{
		var originalContext = Current;
		var context = new SingleThreadSynchronizationContext();
		SetSynchronizationContext(context);

		try
		{
			var workTask = runAsync();
			// Ends the loop without closing the queue: a late Post to a closed queue throws on its own thread, which ends the whole test run
			workTask.GetAwaiter().OnCompleted(() => context.Post(static _ => { }, null));
			while (!workTask.IsCompleted || context.queue.Count > 0)
			{
				var (callback, state) = context.queue.Take();
				callback(state);
			}

			workTask.GetAwaiter().GetResult();
		}
		finally
		{
			SetSynchronizationContext(originalContext);
		}
	}

	public override void Post(SendOrPostCallback callback, object? state) => queue.Add((callback, state));
}