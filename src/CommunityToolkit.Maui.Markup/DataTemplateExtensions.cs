namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="DataTemplate"/>.</summary>
public static partial class DataTemplateExtensions
{
	/// <summary>Sets <paramref name="property"/> on every object that the template creates, like an attribute inside <c>DataTemplate</c> in XAML.</summary>
	/// <remarks>
	/// .NET MAUI sets the value each time it uses the template to create an object, after that object is created, so it replaces a value that the constructor or lambda set. All objects get the same value, not a copy of it.
	/// A later <c>Set</c> or <c>Bind</c> of the same property replaces this one.
	/// .NET MAUI ignores it on a <see cref="DataTemplateSelector"/>: call <c>Set</c> on the templates that the selector returns instead.
	/// Inside a lambda template, the normal Markup methods do the same: <c>.ItemTemplate(() => new Label().Height(40))</c>.
	/// </remarks>
	/// <typeparam name="TDataTemplate">The type of the <paramref name="dataTemplate"/>.</typeparam>
	/// <param name="dataTemplate">The <see cref="DataTemplate"/> to change.</param>
	/// <param name="property">The property to set, such as <see cref="VisualElement.HeightRequestProperty"/>.</param>
	/// <param name="value">The value of the property.</param>
	/// <returns>The same <paramref name="dataTemplate"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="property"/> is <see langword="null"/>.</exception>
	public static TDataTemplate Set<TDataTemplate>(this TDataTemplate dataTemplate, BindableProperty property, object? value) where TDataTemplate : DataTemplate
	{
		dataTemplate.SetValue(property, value);
		return dataTemplate;
	}

	/// <summary>Binds <paramref name="targetProperty"/> on every object that the template creates, like a binding inside <c>DataTemplate</c> in XAML. In a list, a binding without a source reads the item that the object shows.</summary>
	/// <remarks>
	/// Every created object gets its own copy of <paramref name="binding"/>. .NET MAUI adds it after that object is created, so it replaces a value or binding that the constructor or lambda set.
	/// A later <c>Set</c> or <c>Bind</c> of the same property replaces this one.
	/// .NET MAUI ignores it on a <see cref="DataTemplateSelector"/>: call <c>Bind</c> on the templates that the selector returns instead.
	/// Inside a lambda template, the normal Markup methods do the same: <c>.ItemTemplate(() => new Label().Bind(Label.TextProperty, static (Person person) => person.Name))</c>.
	/// </remarks>
	/// <typeparam name="TDataTemplate">The type of the <paramref name="dataTemplate"/>.</typeparam>
	/// <param name="dataTemplate">The <see cref="DataTemplate"/> to change.</param>
	/// <param name="targetProperty">The property to bind, such as <see cref="Label.TextProperty"/>.</param>
	/// <param name="binding">The binding, for example from <c>BindingBase.Create</c>.</param>
	/// <returns>The same <paramref name="dataTemplate"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="targetProperty"/> or <paramref name="binding"/> is <see langword="null"/>.</exception>
	public static TDataTemplate Bind<TDataTemplate>(this TDataTemplate dataTemplate, BindableProperty targetProperty, BindingBase binding) where TDataTemplate : DataTemplate
	{
		dataTemplate.SetBinding(targetProperty, binding);
		return dataTemplate;
	}
}