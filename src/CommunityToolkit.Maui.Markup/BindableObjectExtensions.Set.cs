namespace CommunityToolkit.Maui.Markup;

public static partial class BindableObjectExtensions
{
	/// <summary>Sets any bindable property, including attached properties, and returns the same object so calls chain.</summary>
	/// <typeparam name="TBindable">The type of the <paramref name="bindable"/>.</typeparam>
	/// <param name="bindable">The object to change.</param>
	/// <param name="property">The property to set, for example <c>Expander.ContentProperty</c>.</param>
	/// <param name="value">The new value. Pass the property's own type, such as <c>0.5f</c> for a <see langword="float"/> property: .NET MAUI converts some other types, and can ignore a value that it can't convert, without an exception.</param>
	/// <returns>The same <paramref name="bindable"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="property"/> is <see langword="null"/>.</exception>
	public static TBindable Set<TBindable>(this TBindable bindable, BindableProperty property, object? value)
		where TBindable : BindableObject
	{
		ArgumentNullException.ThrowIfNull(property);
		bindable.SetValue(property, value);
		return bindable;
	}
}