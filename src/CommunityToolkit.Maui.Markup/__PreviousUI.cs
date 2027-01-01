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
	readonly List<Action> returns = [];

	/// <summary>Remembers the views in the fields and properties that one class declares, also in readonly ones and in lists. Other objects stay as the UI code leaves them: it can have disposed the previous one</summary>
	/// <param name="owner">The page, or a view model that the page gives views to</param>
	/// <param name="type">The class that declares the fields and properties</param>
	public void KeepViews(object? owner, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields)] Type type)
	{
		if (owner is null)
		{
			return;
		}

		foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
		{
			if (field.GetValue(owner) is object value && HoldsViews(value))
			{
				returns.Add(() => field.SetValue(owner, value));
			}
		}
	}

	/// <summary>Remembers the items of a collection that the UI code empties, such as <c>ToolbarItems</c></summary>
	/// <typeparam name="T">The type of the items</typeparam>
	/// <param name="collection">The collection of the page</param>
	public void KeepItems<T>(IList<T> collection)
	{
		var items = collection.ToArray();
		returns.Add(() =>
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

	/// <summary>Remembers the Content, and which layout each view is in</summary>
	/// <param name="element">The page or view</param>
	/// <param name="contentProperty">The property of .NET MAUI, because the app can have a Content property of its own that does more</param>
	public void KeepContent(Element element, BindableProperty contentProperty)
	{
		var content = element.GetValue(contentProperty);
		var parents = RemovedViewBindings.GetViewAndDescendants(element).Select(static view => (View: view, view.Parent)).ToList();
		returns.Add(() => RemovedViewBindings.PauseDuring(element, () =>
		{
			element.SetValue(contentProperty, content);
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
		foreach (var putBack in returns)
		{
			RebuildFailures.RunAndLog(GetType(), putBack);
		}
	}

	static bool HoldsViews(object value) => value is IElement or IEnumerable<IElement> or IDictionary { Values: IEnumerable<IElement> };
}