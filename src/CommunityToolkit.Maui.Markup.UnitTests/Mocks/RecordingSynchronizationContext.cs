namespace CommunityToolkit.Maui.Markup.UnitTests.Mocks;

// An async void method posts its exception to the context that it started on. The UI thread's context would then crash the app.
sealed class RecordingSynchronizationContext : SynchronizationContext, IDisposable
{
	readonly SynchronizationContext? originalContext = Current;

	public RecordingSynchronizationContext() => SetSynchronizationContext(this);

	public List<Exception> Exceptions { get; } = [];

	public override void Post(SendOrPostCallback callback, object? state)
	{
		try
		{
			callback(state);
		}
		catch (Exception exception)
		{
			Exceptions.Add(exception);
		}
	}

	public void Dispose() => SetSynchronizationContext(originalContext);
}