using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Only generated code uses this class. When the UI code throws an exception after a Hot Reload, it puts back what the page had before, as if the edit had never run</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
#pragma warning disable IDE1006 // The underscores mark it as not for app code
public sealed class __PreviousUI
#pragma warning restore IDE1006
{
	readonly List<Action> putBackActions = [];
	readonly List<(ResourceDictionary Resources, string Key, object Resource)> removedResources = [];
	Func<bool> isContentReplaced = static () => true;

	/// <summary>Runs OnAppearing after the UI code threw an exception, and logs the exception of OnAppearing, so that it doesn't replace the one of the UI code</summary>
	/// <param name="runOnAppearing">The OnAppearing of the page</param>
	public static void StartAgain(Action runOnAppearing) => RebuildFailures.RunAndLog(runOnAppearing.Target?.GetType() ?? typeof(__PreviousUI), runOnAppearing);

	/// <summary>Remembers the views and the collections in the fields and properties that one class of the page declares, also in readonly ones. A list on screen shows the previous collection. Other objects stay as the UI code leaves them: it can have disposed the previous one</summary>
	/// <param name="element">The page or view. It is an <see cref="object"/>, so that a class whose base class doesn't resolve gets no second error from the generated code</param>
	/// <param name="type">The class that declares the fields and properties</param>
	public void KeepViewsAndCollections(object element, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields)] Type type) =>
		KeepFields(element, type, static value => value is IElement or (IEnumerable and not string));

	/// <summary>Remembers the views in the fields and properties of another object, also in readonly ones and in lists. Its other values stay as the UI code leaves them, because they are data of the app</summary>
	/// <param name="owner">An object that the page gives views to, such as its view model</param>
	/// <param name="type">The class that declares the fields and properties</param>
	public void KeepViews(object? owner, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields)] Type type) =>
		KeepFields(owner, type, static value => value is IElement or IEnumerable<IElement> or IDictionary { Values: IEnumerable<IElement> });

	/// <summary>Remembers the items of a collection that the UI code empties, such as <c>ToolbarItems</c></summary>
	/// <typeparam name="T">The type of the items</typeparam>
	/// <param name="collection">The collection of the page</param>
	public void KeepItems<T>(IList<T> collection)
	{
		var items = collection.ToArray();
		putBackActions.Add(() =>
		{
			// After Clear(), .NET MAUI leaves the page as the parent of a ToolbarItem
			while (collection.Count > 0)
			{
				collection.RemoveAt(0);
			}

			foreach (var item in items)
			{
				collection.Add(item);
			}
		});
	}

	/// <summary>Remembers a resource that the rebuild removes, because the UI code adds it again</summary>
	/// <param name="resources">The resources of the page</param>
	/// <param name="key">The key of the resource</param>
	public void KeepResource(ResourceDictionary resources, string key)
	{
		if (resources.ContainsKey(key))
		{
			var resource = resources[key];
			removedResources.Add((resources, key, resource));
			putBackActions.Add(() => resources[key] = resource);
		}
	}

	/// <summary>Remembers the Content, the title view of the navigation bar, and which layout each view is in</summary>
	/// <param name="element">The page or view</param>
	/// <param name="contentProperty">The property of .NET MAUI, because the app can have a Content property of its own that does more</param>
	public void KeepContent(Element element, BindableProperty contentProperty)
	{
		var content = element.GetValue(contentProperty);
		isContentReplaced = () => !ReferenceEquals(element.GetValue(contentProperty), content);
		var titleViews = new[] { Shell.TitleViewProperty, NavigationPage.TitleViewProperty }.Select(property => (Property: property, WasSet: element.IsSet(property), TitleView: element.GetValue(property))).ToList();
		var parents = RemovedViewBindings.GetViewAndDescendants(element).Select(static view => (View: view, view.Parent)).ToList();
		putBackActions.Add(() => RemovedViewBindings.PauseDuring(element, () =>
		{
			element.SetValue(contentProperty, content);
			foreach (var (property, wasSet, titleView) in titleViews)
			{
				if (wasSet)
				{
					element.SetValue(property, titleView);
				}
				else
				{
					// A page whose title view is set to null hides the one of its Shell
					element.ClearValue(property);
				}
			}

			// The old layout still lists a view that the new layout has taken, such as the view of a tab
			foreach (var (view, parent) in parents.Where(static previous => !ReferenceEquals(previous.View.Parent, previous.Parent)))
			{
				view.Parent = parent;
			}
		}));
	}

	/// <summary>Puts everything back</summary>
	public void PutBack()
	{
		foreach (var putBack in putBackActions)
		{
			RebuildFailures.RunAndLog(GetType(), putBack);
		}
	}

	/// <summary>Puts back the resources that the old Content still needs, when the UI code stops before it adds them again: <c>if (Content is not null) { return; }</c></summary>
	public void PutBackResourcesOfUnchangedContent()
	{
		// With a new Content, a resource is missing because the edit no longer adds it
		if (isContentReplaced())
		{
			return;
		}

		foreach (var (resources, key, resource) in removedResources.Where(static removed => !removed.Resources.ContainsKey(removed.Key)))
		{
			resources.Add(key, resource);
		}
	}

	void KeepFields(object? owner, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields)] Type type, Func<object, bool> shouldKeep)
	{
		if (owner is null)
		{
			return;
		}

		foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
		{
			if (field.GetValue(owner) is object value && shouldKeep(value))
			{
				putBackActions.Add(() => field.SetValue(owner, value));
			}
		}
	}
}