using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls.Internals;

namespace CommunityToolkit.Maui.Markup;

// .NET MAUI takes the BindingContext away from a view that leaves its parent, and then updates one binding after the other.
// A Picker loses its list first and writes null through the binding of its selection, which still has the view model.
static class RemovedViewBindings
{
	public static void PauseDuring(Element element, Action rebuild)
	{
		var views = GetViewAndDescendants(element);
		var boundLists = views.OfType<SelectableItemsView>().Where(InheritsBindingContext).ToList();
		views.ForEach(static view => view.PropertyChanging += OnPropertyChanging);

		try
		{
			rebuild();
		}
		finally
		{
			views.ForEach(static view => view.PropertyChanging -= OnPropertyChanging);

			foreach (var removedList in boundLists.Except(GetViewAndDescendants(element).OfType<SelectableItemsView>()))
			{
				RemoveItems(removedList);
			}
		}
	}

	public static List<Element> GetViewAndDescendants(Element view)
	{
		List<IVisualTreeElement> elements = [view];
		for (var index = 0; index < elements.Count; index++)
		{
			var element = elements[index];
			// A layout still lists a view that already moved to a new layout. Searching the whole list for each child would be slow on a page with many views
			elements.AddRange(element.GetVisualChildren().Where(child => child is not Element { Parent: Element parent } || ReferenceEquals(parent, element) || elements.Contains(parent)));
		}

		return [.. elements.OfType<Element>()];
	}

	// .NET MAUI doesn't raise ParentChanging for the content of a page with a ControlTemplate
	static void OnPropertyChanging(object? sender, PropertyChangingEventArgs args)
	{
		if (args.PropertyName is nameof(Element.Parent) && sender is Element removedView)
		{
			PauseBindings(removedView);
		}
	}

	// A view that the page keeps gets its next parent during the rebuild or later, such as the content of another tab
	static void OnParentChanged(object? sender, EventArgs args)
	{
		if (sender is Element { Parent: not null } returningView)
		{
			ResumeBindings(returningView);
		}
		// After an earlier rebuild the view also inherits its BindingContext, and losing that applies the bindings again
		else if (sender is Element removedView)
		{
			GetViewAndDescendants(removedView).ForEach(UnapplyBindings);
		}
	}

	static void PauseBindings(Element removedView)
	{
		foreach (var view in GetViewAndDescendants(removedView))
		{
			if (IsInput(view) && InheritsBindingContext(view))
			{
				SetFallbackBindingContext(view);
			}

			// After the BindingContext, because .NET MAUI applies all bindings again when that changes
			UnapplyBindings(view);
			view.ParentChanged -= OnParentChanged;
			view.ParentChanged += OnParentChanged;
		}
	}

	static void ResumeBindings(Element returningView)
	{
		foreach (var view in GetViewAndDescendants(returningView))
		{
			view.ParentChanged -= OnParentChanged;
			// Ends the null of RemoveItems, so that the binding shows the items again
			if (view is SelectableItemsView { ItemsSource: null })
			{
				view.ClearValue(ItemsView.ItemsSourceProperty);
			}

			ApplyBindings(view);
			ApplyBindingsExceptBindingContext(view, false);
		}
	}

	// One that the app set on the view itself stays, for example the item of a cell
	static bool InheritsBindingContext(Element view) => ReferenceEquals(view.BindingContext, view.Parent?.BindingContext);

	// Without a BindingContext they show their default value, and its event runs the app's handler: a search for "", or a setting that is saved as false
	static bool IsInput(Element view) => view is InputView or Picker or DatePicker or TimePicker or Slider or Stepper or Switch or CheckBox or RadioButton or SelectableItemsView;

	// The old native list must not follow the collection any longer. Its selection stays, because the app's handler would clear it in the view model too
	static void RemoveItems(SelectableItemsView removedList)
	{
		var items = removedList.ItemsSource;
		removedList.ClearValue(ItemsView.ItemsSourceProperty);
		// A list that the app filled itself keeps its items
		removedList.ItemsSource = ReferenceEquals(removedList.ItemsSource, items) ? null : items;
	}

	// The value that a removed binding leaves behind ranks below the BindingContext of a parent, so the view still follows its next parent
	static void SetFallbackBindingContext(Element view)
	{
		var bindingContext = view.BindingContext;
		// GetValue doesn't return an inherited one. One that the app set itself can be the same object as the page's, and has to stay when the page gets another
		if (!ReferenceEquals(view.GetValue(BindableObject.BindingContextProperty), bindingContext))
		{
			view.SetBinding(BindableObject.BindingContextProperty, new TypedBinding<Element, object?>(_ => (bindingContext, true), null, null) { Source = view });
			view.RemoveBinding(BindableObject.BindingContextProperty);
		}
	}

	// Both are protected. The public RemoveBinding needs the names of all properties of all controls, and a view that returns couldn't get its bindings back
	[UnsafeAccessor(UnsafeAccessorKind.Method)]
	static extern void UnapplyBindings(BindableObject bindable);

	[UnsafeAccessor(UnsafeAccessorKind.Method)]
	static extern void ApplyBindings(BindableObject bindable);

	// While the BindingContext has a binding of the app, ApplyBindings applies only that one. This private method applies the others
	[UnsafeAccessor(UnsafeAccessorKind.Method, Name = "ApplyBindings")]
	static extern void ApplyBindingsExceptBindingContext(BindableObject bindable, bool fromBindingContextChanged);
}