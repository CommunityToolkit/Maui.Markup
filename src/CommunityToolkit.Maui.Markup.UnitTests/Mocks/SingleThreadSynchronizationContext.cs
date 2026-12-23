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
			var workTask = RunToEndAsync();
			foreach (var (callback, state) in context.queue.GetConsumingEnumerable())
			{
				callback(state);
			}

			workTask.GetAwaiter().GetResult();
		}
		finally
		{
			SetSynchronizationContext(originalContext);
		}

		async Task RunToEndAsync()
		{
			try
			{
				await runAsync();
			}
			finally
			{
				context.queue.CompleteAdding();
			}
		}
	}

	public override void Post(SendOrPostCallback callback, object? state) => queue.Add((callback, state));
}