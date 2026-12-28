namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Fluent extension methods for <see cref="ItemsView"/>
/// </summary>
public static partial class ItemsViewExtensions
{
	/// <summary>
	/// Assigns the <see cref="ItemsView.VerticalScrollBarVisibility"/> and <see cref="ItemsView.HorizontalScrollBarVisibility"/> properties
	/// </summary>
	/// <typeparam name="TItemsView"></typeparam>
	/// <param name="itemsView"></param>
	/// <param name="visibility"></param>
	/// <returns>ItemsView with updated Horiztonal + Vertical Scroll Bar Visibility</returns>
	public static TItemsView ScrollBarVisibility<TItemsView>(this TItemsView itemsView, ScrollBarVisibility visibility) where TItemsView : ItemsView
	{
		return itemsView.HorizontalScrollBarVisibility(visibility).VerticalScrollBarVisibility(visibility);
	}

	/// <summary>Sets <see cref="ItemsView.ItemTemplate"/> to a selector that runs <paramref name="selectTemplate"/> to choose the template of each item.</summary>
	/// <remarks>
	/// Give the parameter of the lambda a type, as in <c>(Person person) => ...</c>. Without the type, the call doesn't compile. A method name alone doesn't compile either: call the method in the lambda, as in <c>(Person person) => ChooseTemplate(person)</c>.
	/// For a <see cref="DataTemplateSelector"/> object, such as your own selector class, use <c>ItemTemplate(selector)</c>.
	/// Create the templates once, for example in fields, and return those. A new <see cref="DataTemplate"/> for each call keeps the list from reusing its rows.
	/// To choose by the type of the item or by a condition, <see cref="TemplateSelector{TItem}"/> keeps one template for each case.
	/// The list chooses a template when it creates or reuses a row, not when a property of the item changes. For a value that changes, bind inside one template.
	/// A <see langword="null"/> item never reaches <paramref name="selectTemplate"/>: it throws. For a list with <see langword="null"/> items, write your own selector class.
	/// </remarks>
	/// <typeparam name="TItemsView">The type of the <paramref name="itemsView"/>.</typeparam>
	/// <typeparam name="TItem">The type of the items.</typeparam>
	/// <param name="itemsView">The <see cref="ItemsView"/> to change.</param>
	/// <param name="selectTemplate">Returns the template for an item. When the list shows an item that isn't a <typeparamref name="TItem"/>, it throws <see cref="InvalidOperationException"/>.</param>
	/// <returns>The same <paramref name="itemsView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="selectTemplate"/> is <see langword="null"/>.</exception>
	/// <example>
	/// <code>
	/// new CollectionView()
	///     .ItemTemplateSelector((ChatMessage message) => message.IsSystem ? systemTemplate : userTemplate);
	/// </code>
	/// </example>
	public static TItemsView ItemTemplateSelector<TItemsView, TItem>(this TItemsView itemsView, Func<TItem, DataTemplate> selectTemplate) where TItemsView : ItemsView =>
		itemsView.ItemTemplate(new FuncDataTemplateSelector<TItem>(selectTemplate));
}