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

		application.DescendantAdded -= RebuildReturningElement;
		application.DescendantAdded += RebuildReturningElement;

		var elements = GetElementsToRebuild(application);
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

		if (IPlatformApplication.Current?.Services.GetService<ICommunityToolkitHotReloadHandler>() is ICommunityToolkitHotReloadHandler handler)
		{
			RunAndLogFailure(handler, () => handler.OnHotReload(types));
		}
	}

	// Parents come before their children
	static List<IRebuildOnHotReload> GetElementsToRebuild(Application application) =>
		[.. application.GetVisualTreeDescendants().OfType<IRebuildOnHotReload>()];

	// A page or view that wasn't in any window during the last Hot Reload, such as a singleton page that was closed
	static void RebuildReturningElement(object? sender, ElementEventArgs e)
	{
		if (e.Element is IRebuildOnHotReload element)
		{
			// Without a version it is new, so its constructor already ran the edited code
			buildVersions.TryAdd(element, new(currentVersion));
			BuildIfOutdated(element);
		}
	}

	static void BuildIfOutdated(IRebuildOnHotReload element)
	{
		if (buildVersions.TryGetValue(element, out var version) && version.Value < currentVersion)
		{
			version.Value = currentVersion;
			RunAndLogFailure(element, element.Build);
		}
	}

	// An edit that throws must not close the app: the next edit can fix it
	static void RunAndLogFailure(object target, Action action)
	{
		try
		{
			action();
		}
		catch (Exception exception)
		{
			Trace.TraceError($"{target.GetType()} threw an exception after a Hot Reload: {exception}");
		}
	}
}
