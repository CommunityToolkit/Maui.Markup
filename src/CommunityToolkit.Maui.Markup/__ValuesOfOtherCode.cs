using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Only generated code uses this class. After a Hot Reload, it gives the new views of a page what other code of the app had given the old ones, such as a text that <c>ApplyQueryAttributes</c> set</summary>
/// <remarks>The generated code names the same views twice: before the page gets its new UI, and after <see cref="GiveToNewViews"/></remarks>
/// <param name="startValuesOfPage">What the UI code set when the page got the UI that is on screen. When an edit changed it for a property, the new view keeps the edited value</param>
[EditorBrowsable(EditorBrowsableState.Never)]
#pragma warning disable IDE1006 // The underscores mark it as not for app code
public sealed class __ValuesOfOtherCode(string? startValuesOfPage)
#pragma warning restore IDE1006
{
	// For a new view that didn't get on screen: the one on screen, which still has its rows, children and Content
	static readonly ConditionalWeakTable<BindableObject, BindableObject> viewsOnScreen = [];

	readonly Queue<BindableObject?> oldViews = new();
	readonly List<(BindableObject OldView, BindableProperty Property, object? Value)> takenValues = [];

	bool hasNewViews;
	bool didUICodeThrow;

	/// <summary>From now on, <see cref="KeepValue"/> and <see cref="KeepChildren"/> get the new views</summary>
	/// <param name="didUICodeThrow">Whether the UI code threw an exception, so the old views can still be on screen</param>
	public void GiveToNewViews(bool didUICodeThrow)
	{
		hasNewViews = true;
		this.didUICodeThrow = didUICodeThrow;
	}

	/// <summary>Gives the new view the value of the old one</summary>
	/// <param name="view">The view that the page has now</param>
	/// <param name="property">The property that other code sets</param>
	/// <param name="startValue">What the UI code sets the property to: its name with a hash of that code</param>
	public void KeepValue(BindableObject? view, BindableProperty property, string startValue) => Keep(view, startValue, IsOnlyInOneView(property), (oldView, newView) =>
	{
		switch (oldView.GetValue(property), newView.GetValue(property))
		{
			case (RowDefinitionCollection oldRows, RowDefinitionCollection newRows):
				newRows.Clear();
				Move(oldRows, newRows);
				break;
			case (ColumnDefinitionCollection oldColumns, ColumnDefinitionCollection newColumns):
				newColumns.Clear();
				Move(oldColumns, newColumns);
				break;
			case var (oldValue, newValue) when !Equals(oldValue, newValue) && oldView.IsSet(property) && TryTakeValue(oldView, property, oldValue):
				newView.SetValue(property, oldValue);
				break;
			// Otherwise an undo would show the value of the edit that threw
			case var _ when !oldView.IsSet(property) && IsNeverShown(newView):
				newView.ClearValue(property);
				break;
		}
	});

	/// <summary>Moves the children of the old layout to the new one</summary>
	/// <param name="layout">The layout that the page has now</param>
	/// <param name="startValue">Says that the UI code adds no children itself</param>
	public void KeepChildren(Layout? layout, string startValue) => Keep(layout, startValue, isOnlyInOneView: true, static (oldLayout, newLayout) =>
	{
		if (newLayout.Count is 0)
		{
			Move(oldLayout, newLayout);
		}
	});

	static bool IsOnlyInOneView(BindableProperty property) =>
		property.ReturnType == typeof(RowDefinitionCollection) || property.ReturnType == typeof(ColumnDefinitionCollection)
		|| (typeof(Element).IsAssignableFrom(property.ReturnType) && !typeof(Brush).IsAssignableFrom(property.ReturnType) && !typeof(ImageSource).IsAssignableFrom(property.ReturnType));

	static void Move<T>(ICollection<T> source, ICollection<T> target)
	{
		foreach (var item in source.ToArray())
		{
			source.Remove(item);
			target.Add(item);
		}
	}

	/// <summary>Removes the value from the old view. Returns false when the old view has the value for another reason, which the new view has too: a style, a visual state, or a form that is off while the app saves</summary>
	bool TryTakeValue(BindableObject oldView, BindableProperty property, object? value)
	{
		// Without its list, the old Picker would select nothing and tell the app about it
		if (property.PropertyName is "ItemsSource" or "Minimum" or "Maximum" or "MinimumDate" or "MaximumDate")
		{
			return true;
		}

		oldView.ClearValue(property);
		if (oldView.IsSet(property) && Equals(value, oldView.GetValue(property)))
		{
			return false;
		}

		// .NET MAUI only logs a warning when a view, such as the Content of a ContentView, gets a second parent
		// Two views can share a brush, but it gets its BindingContext from the view that took it last
		if (value is not Element || (didUICodeThrow && value is Brush or ImageSource))
		{
			takenValues.Add((oldView, property, value));
		}

		return true;
	}

	// The UI code can also throw after it set the Content
	bool IsNeverShown(BindableObject newView) => didUICodeThrow && newView is VisualElement { Window: null };

	void Keep<T>(T? view, string startValue, bool isOnlyInOneView, Action<T, T> give) where T : BindableObject
	{
		if (!hasNewViews)
		{
			oldViews.Enqueue(view);
			return;
		}

		if (oldViews.Dequeue() is T oldView && view is not null)
		{
			var source = isOnlyInOneView && viewsOnScreen.TryGetValue(oldView, out var found) && found is T viewOnScreen ? viewOnScreen : oldView;
			var isNeverShown = IsNeverShown(view);

			if (isNeverShown && isOnlyInOneView && source is VisualElement { Window: not null })
			{
				viewsOnScreen.AddOrUpdate(view, source);
			}
			// A view that is never shown only hands the value on, so that hides no edit. Giving a grid its own rows would remove them, for example after an early return
			else if (!ReferenceEquals(source, view) && (isNeverShown || startValuesOfPage?.Contains($"|{startValue}|", StringComparison.Ordinal) is true))
			{
				RebuildFailures.RunAndLog(view.GetType(), () => give(source, view));
			}
		}

		if (oldViews.Count is 0)
		{
			ReturnTakenValues();
		}
	}

	// The old views stay on screen when the UI code throws an exception
	void ReturnTakenValues()
	{
		foreach (var (oldView, property, value) in takenValues)
		{
			RebuildFailures.RunAndLog(oldView.GetType(), () => oldView.SetValue(property, value));
		}
	}
}