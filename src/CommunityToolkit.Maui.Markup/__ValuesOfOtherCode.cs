using System.ComponentModel;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Only generated code uses this class. After a Hot Reload, it gives the new views of a page what other code of the app had given the old ones, such as a text that <c>ApplyQueryAttributes</c> set</summary>
/// <remarks>The generated code names the same views twice: before the page gets its new UI, and after <see cref="GiveToNewViews"/></remarks>
/// <param name="startValuesOfPage">What the UI code set when the page got the UI that is on screen. When an edit changed it for a property, the new view keeps the edited value</param>
[EditorBrowsable(EditorBrowsableState.Never)]
#pragma warning disable IDE1006 // The underscores mark it as not for app code
public sealed class __ValuesOfOtherCode(string? startValuesOfPage)
#pragma warning restore IDE1006
{
	readonly Queue<BindableObject?> oldViews = new();

	bool hasNewViews;

	/// <summary>Gets the start values that are still the same, for a page that keeps some new views and some old ones after an edit that threw</summary>
	/// <remarks>The edited value of a property can be on screen then. Without its old start value, the next edit doesn't take it for a value of other code, also when that edit undoes the change</remarks>
	/// <param name="startValuesOfPage">What the UI code set when the page got the UI that was on screen before the edit</param>
	/// <param name="startValuesOfCode">What the UI code sets after the edit</param>
	/// <returns>The start values that both have</returns>
	public static string GetUnchangedStartValues(string? startValuesOfPage, string startValuesOfCode) =>
		$"{string.Join('|', (startValuesOfPage ?? "").Split('|').Intersect(startValuesOfCode.Split('|')))}|";

	/// <summary>From now on, <see cref="KeepValue"/> and <see cref="KeepChildren"/> get the new views</summary>
	public void GiveToNewViews() => hasNewViews = true;

	/// <summary>Gives the new view the value of the old one</summary>
	/// <param name="view">The view that the page has now</param>
	/// <param name="property">The property that other code sets</param>
	/// <param name="startValue">What the UI code sets the property to: its name with a hash of that code</param>
	public void KeepValue(BindableObject? view, BindableProperty property, string startValue) => Keep(view, startValue, (oldView, newView) =>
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
		}
	});

	/// <summary>Moves the children of the old layout to the new one</summary>
	/// <param name="layout">The layout that the page has now</param>
	/// <param name="startValue">Says that the UI code adds no children itself</param>
	public void KeepChildren(Layout? layout, string startValue) => Keep(layout, startValue, static (oldLayout, newLayout) =>
	{
		if (newLayout.Count is 0)
		{
			Move(oldLayout, newLayout);
		}
	});

	static void Move<T>(ICollection<T> source, ICollection<T> target)
	{
		foreach (var item in source.ToArray())
		{
			source.Remove(item);
			target.Add(item);
		}
	}

	/// <summary>Removes the value from the old view. Returns false when the old view has the value for another reason, which the new view has too: a style, a visual state, or a form that is off while the app saves</summary>
	static bool TryTakeValue(BindableObject oldView, BindableProperty property, object? value)
	{
		// Without its list, the old Picker would select nothing and tell the app about it
		if (property.PropertyName is "ItemsSource" or "Minimum" or "Maximum" or "MinimumDate" or "MaximumDate")
		{
			return true;
		}

		oldView.ClearValue(property);

		return !oldView.IsSet(property) || !Equals(value, oldView.GetValue(property));
	}

	void Keep<T>(T? view, string startValue, Action<T, T> give) where T : BindableObject
	{
		if (!hasNewViews)
		{
			oldViews.Enqueue(view);
		}
		// The same view after an early return: giving a grid its own rows would remove them
		else if (oldViews.Dequeue() is T oldView && view is not null && !ReferenceEquals(oldView, view) && startValuesOfPage?.Contains($"|{startValue}|", StringComparison.Ordinal) is true)
		{
			RebuildFailures.RunAndLog(view.GetType(), () => give(oldView, view));
		}
	}
}