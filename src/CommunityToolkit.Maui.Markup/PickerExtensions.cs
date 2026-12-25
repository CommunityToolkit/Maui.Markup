using Microsoft.Maui.Controls.Internals;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Picker"/>.</summary>
public static partial class PickerExtensions
{
	/// <summary>Adds texts to the end of <see cref="Picker.Items"/>.</summary>
	/// <remarks>
	/// Calling it again adds more texts. A <see langword="null"/> text is skipped. Pass a list with a spread: <c>.Items([.. names])</c>. For objects, or for a list that changes, set <see cref="Picker.ItemsSource"/> instead. Set <see cref="Picker.SelectedItem"/> after this method, because .NET MAUI loses a selected item that isn't in the list yet.
	/// </remarks>
	/// <typeparam name="TPicker">The type of the <paramref name="picker"/>.</typeparam>
	/// <param name="picker">The picker to change.</param>
	/// <param name="items">The texts to add, in order.</param>
	/// <returns>The same <paramref name="picker"/>.</returns>
	/// <exception cref="InvalidOperationException">A text is added while <see cref="Picker.ItemsSource"/> is set.</exception>
	public static TPicker Items<TPicker>(this TPicker picker, params ReadOnlySpan<string?> items)
		where TPicker : Picker
	{
		foreach (var item in items)
		{
			if (item is not null)
			{
				picker.Items.Add(item);
			}
		}

		return picker;
	}

	/// <summary>Sets <see cref="Picker.ItemDisplayBinding"/> to show the text that <paramref name="getter"/> returns for each item.</summary>
	/// <remarks>
	/// The <paramref name="getter"/> may hold logic, such as <c>static (Person person) => $"{person.Name} ({person.Home?.City})"</c>. It is for the items of <see cref="Picker.ItemsSource"/>; it doesn't change texts added with <c>Items</c>. The picker reads the text of each item once and doesn't follow later changes of the item. A <see langword="null"/> item, an item that isn't a <typeparamref name="TItem"/> and a <paramref name="getter"/> that throws show an empty text. .NET MAUI formats a number or a date that <paramref name="getter"/> returns, so return a <see cref="string"/> to choose the format.
	/// </remarks>
	/// <typeparam name="TPicker">The type of the <paramref name="picker"/>.</typeparam>
	/// <typeparam name="TItem">The type of the items.</typeparam>
	/// <typeparam name="TProperty">The type of the value that <paramref name="getter"/> returns.</typeparam>
	/// <param name="picker">The picker to change.</param>
	/// <param name="getter">Gets what to show for an item.</param>
	/// <returns>The same <paramref name="picker"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="getter"/> is <see langword="null"/>.</exception>
	public static TPicker ItemDisplayBinding<TPicker, TItem, TProperty>(this TPicker picker, Func<TItem, TProperty> getter)
		where TPicker : Picker
	{
		ArgumentNullException.ThrowIfNull(getter);

		// A picker reads each item once and never watches it, so the binding has no property to watch
		return picker.ItemDisplayBinding(new TypedBinding<TItem, TProperty>(item => (getter(item), true), null, null));
	}
}