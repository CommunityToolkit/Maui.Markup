using System.Diagnostics;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup;
[assembly: MetadataUpdateHandler(typeof(CommunityToolkitMetadataUpdateHandler))]
namespace CommunityToolkit.Maui.Markup;

// .NET finds this class through the attribute above. No other code may use it, so that trimming removes it from Release apps, where Hot Reload is off.
static class CommunityToolkitMetadataUpdateHandler
{
	static readonly ConditionalWeakTable<IRebuildOnHotReload, StrongBox<int>> buildVersions = [];

	static int currentVersion;

	static void UpdateApplication(Type[]? types)
	{
		if (Application.Current is Application application)
		{
			// .NET calls this method on another thread
			application.Dispatcher.Dispatch(() => Rebuild(application, types ?? []));
		}
	}

	static void Rebuild(Application application, IReadOnlyList<Type> types)
	{
		var previousVersion = currentVersion++;

		application.DescendantAdded -= OnDescendantAdded;
		application.DescendantAdded += OnDescendantAdded;

		var elements = GetElementsToRebuild(application);
		// Before any Build() runs: a child that its parent's Build() removes and adds back could otherwise look new
		foreach (var element in elements)
		{
			buildVersions.TryAdd(element, new(previousVersion));
		}

		foreach (var element in elements)
		{
			// The Build() of a parent can remove or replace its children
			if (GetElementsToRebuild(application).Contains(element))
			{
				BuildIfOutdated(element);
			}
		}

		RunAndLogFailure(typeof(ICommunityToolkitHotReloadHandler), () => IPlatformApplication.Current?.Services.GetService<ICommunityToolkitHotReloadHandler>()?.OnHotReload(types));
	}

	static List<IRebuildOnHotReload> GetElementsToRebuild(Application application) =>
		[.. application.GetVisualTreeDescendants().OfType<IRebuildOnHotReload>()];

	// A page or view that wasn't in any window during the last Hot Reload, such as a singleton page that was closed
	static void OnDescendantAdded(object? sender, ElementEventArgs e)
	{
		if (e.Element is IRebuildOnHotReload element)
		{
			// Without a version it is new, so its constructor already ran the edited code. One that has a size was on screen before, so it still shows the old UI
			buildVersions.TryAdd(element, new(element is VisualElement { Width: >= 0 } ? currentVersion - 1 : currentVersion));
			BuildIfOutdated(element);
		}
	}

	static void BuildIfOutdated(IRebuildOnHotReload element)
	{
		if (buildVersions.TryGetValue(element, out var version) && version.Value < currentVersion)
		{
			version.Value = currentVersion;
			RunAndLogFailure(element.GetType(), element.Build);
		}
	}

	// An edit that throws must not close the app: the next edit can fix it
	static void RunAndLogFailure(Type type, Action rebuildOrNotify)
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