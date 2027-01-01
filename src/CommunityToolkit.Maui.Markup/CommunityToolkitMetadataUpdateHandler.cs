using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup;
[assembly: MetadataUpdateHandler(typeof(CommunityToolkitMetadataUpdateHandler))]
namespace CommunityToolkit.Maui.Markup;

// .NET finds this class through the attribute above. No other code may use it, so that trimming removes it from Release apps, where Hot Reload is off.
static class CommunityToolkitMetadataUpdateHandler
{
	static readonly ConditionalWeakTable<__IRebuildOnHotReload, StrongBox<int>> buildVersions = [];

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
		application.PageAppearing -= OnPageAppearing;
		application.PageAppearing += OnPageAppearing;

		var elements = GetElementsToRebuild(application);
		// Before the first rebuild: a child that the rebuild of its parent removes and adds back could otherwise look new
		foreach (var element in elements)
		{
			buildVersions.TryAdd(element, new(previousVersion));
		}

		foreach (var element in elements)
		{
			// The rebuild of a parent can remove or replace its children
			if (IsInApplication((Element)element))
			{
				RebuildIfOutdated(element, element is Page page && IsOnScreen(application, page));
			}
		}

		RebuildFailures.RunAndLog(typeof(ICommunityToolkitHotReloadHandler), () => IPlatformApplication.Current?.Services.GetService<ICommunityToolkitHotReloadHandler>()?.OnHotReload(types));
	}

	static List<__IRebuildOnHotReload> GetElementsToRebuild(Application application) =>
		[.. application.GetVisualTreeDescendants().OfType<__IRebuildOnHotReload>().Where(HasAttribute)];

	static bool IsInApplication(Element element)
	{
		var root = element;
		while (root.Parent is Element parent)
		{
			root = parent;
		}

		return root is Application;
	}

	// A derived class inherits the interface, but Markup rebuilds it only when it has the attribute itself
	static bool HasAttribute(__IRebuildOnHotReload element) => element.GetType().IsDefined(typeof(RebuildOnHotReloadAttribute), false);

	// .NET MAUI has no public property for this, and IsLoaded can be true for a tab that isn't selected
	static bool IsOnScreen(Application application, Page page) =>
		application.Windows.SelectMany(static window => GetPagesOnScreen(window.Navigation.ModalStack.LastOrDefault() ?? window.Page)).Contains(page);

	// The pages that .NET MAUI's SendAppearing reaches. For a FlyoutPage that is also the flyout while it is closed
	static IEnumerable<Page> GetPagesOnScreen(Page? page) => page switch
	{
		null => [],
		FlyoutPage flyoutPage => [page, .. GetPagesOnScreen(flyoutPage.Flyout), .. GetPagesOnScreen(flyoutPage.Detail)],
		IPageContainer<Page> container => [page, .. GetPagesOnScreen(container.CurrentPage)],
		_ => [page]
	};

	// .NET MAUI runs OnAppearing next, which fills the new views
	static void OnDescendantAdded(object? sender, ElementEventArgs e) => RebuildReturningElement(e.Element, isOnScreen: false);

	// In a Shell, OnAppearing already ran before DescendantAdded, so it filled the old views
	static void OnPageAppearing(object? sender, Page page) => RebuildReturningElement(page, isOnScreen: true);

	// A page or view that wasn't in any window during the last Hot Reload, such as a singleton page that was closed
	static void RebuildReturningElement(Element returningElement, bool isOnScreen)
	{
		if (returningElement is __IRebuildOnHotReload element && HasAttribute(element))
		{
			// Without a version it is new, so its constructor already ran the edited code. One that has a size was on screen before, so it still shows the old UI
			buildVersions.TryAdd(element, new(element is VisualElement { Width: >= 0 } ? currentVersion - 1 : currentVersion));
			RebuildIfOutdated(element, isOnScreen);
		}
	}

	static void RebuildIfOutdated(__IRebuildOnHotReload element, bool isOnScreen)
	{
		if (buildVersions.TryGetValue(element, out var version) && version.Value < currentVersion)
		{
			version.Value = currentVersion;
			RebuildFailures.RunAndLog(element.GetType(), () => Rebuild(element, isOnScreen));
		}
	}

	static void Rebuild(__IRebuildOnHotReload element, bool isOnScreen)
	{
		var attribute = element.GetType().GetCustomAttribute<RebuildOnHotReloadAttribute>(false);

		RemovedViewBindings.PauseDuring(
			(Element)element,
			() => element.__RebuildContent(isOnScreen && attribute is { ShouldRunOnDisappearing: true }, isOnScreen && attribute is { ShouldRunOnAppearing: true }));
	}
}