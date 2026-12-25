namespace CommunityToolkit.Maui.Markup;

public static partial class BindableObjectExtensions
{
	/// <summary>Sets a property to a resource, like <c>{StaticResource}</c> in XAML: <c>.StaticResource(VisualElement.StyleProperty, "Headline")</c>.</summary>
	/// <typeparam name="TBindable">The type of the <paramref name="bindable"/>.</typeparam>
	/// <param name="bindable">The object to change.</param>
	/// <param name="property">The property to set.</param>
	/// <param name="key">The key of the resource. Markup looks in the object's own <c>Resources</c> first, then in <c>Application.Current.Resources</c>. It doesn't look in the object's parents.</param>
	/// <returns>The same <paramref name="bindable"/>.</returns>
	/// <remarks>It reads the resource once, when it's called. .NET MAUI converts some other types to the property's type, such as a <see cref="Color"/> to a <see cref="Brush"/>, and can ignore a value that it can't convert, without an exception.</remarks>
	/// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="key"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException">The object doesn't have the resource, and there is no <c>Application.Current</c> yet.</exception>
	/// <exception cref="KeyNotFoundException">Neither the object nor the app has a resource with this key.</exception>
	public static TBindable StaticResource<TBindable>(this TBindable bindable, BindableProperty property, string key)
		where TBindable : BindableObject
	{
		ArgumentNullException.ThrowIfNull(property);

		bindable.SetValue(property, ResourceLookup.FindInElementOrApp(bindable, key));
		return bindable;
	}
}
