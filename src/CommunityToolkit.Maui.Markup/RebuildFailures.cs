using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

static class RebuildFailures
{
	/// <summary>An edit that throws must not close the app: the next edit can fix it</summary>
	public static void RunAndLog(Type type, Action rebuildOrNotify)
	{
		try
		{
			rebuildOrNotify();
		}
		catch (Exception exception)
		{
			var message = $"{type} threw an exception after a Hot Reload: {exception}";
			Trace.TraceError(message);
			// Without a debugger, dotnet watch shows the app's console output but not its Trace output
			Console.Error.WriteLine(message);
		}
	}
}