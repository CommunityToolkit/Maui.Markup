namespace CommunityToolkit.Maui.Markup;

/// <summary>A <see cref="DataTemplateSelector"/> that chooses the template of each item with a function, so that a list needs no selector class of its own.</summary>
/// <remarks>Keep the templates in fields and return the same ones each time. With a new <see cref="DataTemplate"/> for each call, .NET MAUI can't use the views of the list again.
/// The list chooses a template when it creates or reuses a row, not when a property of the item changes. For a value that changes, bind inside one template.
/// To choose by the type of the item or by a condition, <see cref="TemplateSelector{TItem}"/> keeps the templates for you.
/// A <see langword="null"/> item never reaches the function: it throws. For a list with <see langword="null"/> items, write your own selector class.</remarks>
/// <typeparam name="TItem">The type of the items.</typeparam>
public sealed class FuncDataTemplateSelector<TItem> : DataTemplateSelector
{
	readonly Func<TItem, BindableObject, DataTemplate> selectTemplate;

	/// <summary>Creates a selector that chooses by the item.</summary>
	/// <param name="selectTemplate">Returns the template for an item.</param>
	/// <exception cref="ArgumentNullException"><paramref name="selectTemplate"/> is <see langword="null"/>.</exception>
	public FuncDataTemplateSelector(Func<TItem, DataTemplate> selectTemplate)
	{
		ArgumentNullException.ThrowIfNull(selectTemplate);
		this.selectTemplate = (item, _) => selectTemplate(item);
	}

	/// <summary>Creates a selector that chooses by the item and by the control that shows it.</summary>
	/// <param name="selectTemplate">Returns the template for an item and the control that shows it, for example the <see cref="CollectionView"/>.</param>
	/// <exception cref="ArgumentNullException"><paramref name="selectTemplate"/> is <see langword="null"/>.</exception>
	public FuncDataTemplateSelector(Func<TItem, BindableObject, DataTemplate> selectTemplate)
	{
		ArgumentNullException.ThrowIfNull(selectTemplate);
		this.selectTemplate = selectTemplate;
	}

	/// <inheritdoc/>
	/// <exception cref="InvalidOperationException">The item isn't a <typeparamref name="TItem"/>.</exception>
	protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => item is TItem typedItem
		? selectTemplate(typedItem, container)
		// A cast would throw without the names of the types under NativeAOT
		: throw new InvalidOperationException($"FuncDataTemplateSelector<{typeof(TItem)}> can't choose a template for an item of type {item?.GetType().ToString() ?? "null"}.");
}