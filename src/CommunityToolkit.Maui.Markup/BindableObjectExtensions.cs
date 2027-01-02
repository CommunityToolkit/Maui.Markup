using CommunityToolkit.Maui.Markup.SourceGenerators;

namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension Methods for Bindable Objects
/// </summary>
public static partial class BindableObjectExtensions
{
	/// <summary>
	/// Sets the property values for <paramref name="light"/> and <paramref name="dark"/> themes respectively.
	/// </summary>
	/// <typeparam name="TBindable">The type of the <paramref name="bindable"/> object.</typeparam>
	/// <typeparam name="TValue">The value type to be set for <paramref name="light"/> and <paramref name="dark"/> theme.</typeparam>
	/// <param name="bindable">The bindable object to <c>SetAppTheme</c> on.</param>
	/// <param name="bindableProperty">The property to apply to the <paramref name="light"/> and <paramref name="dark"/> values to.</param>
	/// <param name="light">The value to use when the device is configured to use a light theme.</param>
	/// <param name="dark">The value to use when the device is configured to use a dark theme.</param>
	/// <returns>The <paramref name="bindable"/> instance to allow for fluently building the user interface.</returns>
	public static TBindable AppThemeBinding<TBindable, TValue>(this TBindable bindable, BindableProperty bindableProperty, TValue light, TValue dark) where TBindable : BindableObject
	{
		bindable.SetAppTheme(bindableProperty, light, dark);

		return bindable;
	}

	/// <summary>
	/// Set the app theme color for <paramref name="light"/> and <paramref name="dark"/> themes respectively.
	/// </summary>
	/// <typeparam name="TBindable">The type of the <paramref name="bindable"/> object.</typeparam>
	/// <param name="bindable">The bindable object to <c>SetAppThemeColor</c> on.</param>
	/// <param name="bindableProperty">The property to apply to the <paramref name="light"/> and <paramref name="dark"/> values to.</param>
	/// <param name="light">The <see cref="Color"/> to use when the device is configured to use a light theme. If it is <see langword="null"/>, the property is null in that theme: <paramref name="dark"/> isn't used instead.</param>
	/// <param name="dark">The <see cref="Color"/> to use when the device is configured to use a dark theme. If it is <see langword="null"/>, the property is null in that theme: <paramref name="light"/> isn't used instead.</param>
	/// <returns>The <paramref name="bindable"/> instance to allow for fluently building the user interface.</returns>
	[Obsolete("Use AppThemeBinding(property, light, dark), or a Color setter's (light, dark) overload such as TextColor(light, dark). This method will be removed in the .NET 12 release.",
		DiagnosticId = MarkupDiagnosticIds.AppThemeColorBinding, UrlFormat = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/obsoletions#{0}")]
	public static TBindable AppThemeColorBinding<TBindable>(this TBindable bindable, BindableProperty bindableProperty, Color? light, Color? dark) where TBindable : BindableObject
	{
		bindable.SetAppThemeColor(bindableProperty, light, dark);

		return bindable;
	}

	/// <summary>
	/// Sets the binding to the specified <paramref name="targetProperty"/> with the provided <paramref name="binding"/>.
	/// </summary>
	/// <typeparam name="TBindable">The type of the <paramref name="bindable"/> object.</typeparam>
	/// <param name="bindable">The bindable object to set the binding on.</param>
	/// <param name="targetProperty">The property to apply the binding to.</param>
	/// <param name="binding">The binding to apply to the <paramref name="targetProperty"/>.</param>
	/// <returns>The <paramref name="bindable"/> instance to allow for fluently building the user interface.</returns>
	public static TBindable Bind<TBindable>(this TBindable bindable, BindableProperty targetProperty, BindingBase binding) where TBindable : BindableObject
	{
		BindingSourceHelpers.ReplaceSelfSource(binding, bindable);
		TypedBindingExtensions.ForgetAncestorSource(bindable, targetProperty);
		bindable.SetBinding(targetProperty, binding);
		return bindable;
	}
}