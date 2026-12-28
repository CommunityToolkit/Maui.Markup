using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Style Extensions
/// </summary>
/// <typeparam name="T"></typeparam>
[TypeConverter(typeof(StyleTypeConverter))]
public class Style<T> : IMauiStyleWrapper where T : BindableObject
{
	/// <summary>
	/// Initialize Style
	/// </summary>
	/// <param name="property">"The <see cref="BindableProperty"/> to mauiStyle </param>
	/// <param name="value">The value for the <see cref="BindableProperty"/>. <see langword="null"/> overrides the value of a base style, if the property can be null, such as a color.</param>
	public Style(BindableProperty property, object? value)
	{
		MauiStyle = new Style(typeof(T));
		Add(property, value);
	}

	/// <summary>
	/// Initialize Style
	/// </summary>
	/// <param name="setters"></param>
	public Style(params ReadOnlySpan<(BindableProperty Property, object Value)> setters)
	{
		MauiStyle = new Style(typeof(T));
		Add(setters);
	}

	/// <summary>
	/// Initialize Style
	/// </summary>
	/// <param name="mauiStyle"></param>
	public Style(Style mauiStyle)
	{
		if (!mauiStyle.TargetType.IsAssignableTo(typeof(T)))
		{
			throw new ArgumentException($"Invalid type. The Type used in {nameof(mauiStyle)}.{nameof(mauiStyle.TargetType)} ({mauiStyle.TargetType.FullName}) must be assignable to the Type used in {nameof(Style<T>)} ({typeof(T).FullName})", nameof(mauiStyle));
		}

		MauiStyle = mauiStyle;
	}

	/// <summary>
	/// Style(typeof(T))
	/// </summary>
	public Style MauiStyle { get; }

	/// <summary>
	/// Converts <see cref="CommunityToolkit.Maui.Markup.Style{T}"/> to <see cref="Microsoft.Maui.Controls.Style"/>
	/// </summary>
	/// <param name="style">The style to convert. <see langword="null"/> stays <see langword="null"/>.</param>
	[return: NotNullIfNotNull(nameof(style))]
	public static implicit operator Style?(Style<T>? style) => style?.MauiStyle;

	/// <summary>
	/// Converts <see cref="Microsoft.Maui.Controls.Style"/> to <see cref="CommunityToolkit.Maui.Markup.Style{T}"/>
	/// </summary>
	/// <param name="style"></param>
	/// <returns></returns>
	public static implicit operator Style<T>(Style style) => new(style);

	/// <summary>
	/// Apply to derived types
	/// </summary>
	/// <param name="value"></param>
	/// <returns>Style</returns>
	public Style<T> ApplyToDerivedTypes(bool value)
	{
		MauiStyle.ApplyToDerivedTypes = value;
		return this;
	}

	/// <summary>
	/// Set BasedOn
	/// </summary>
	/// <param name="value">The style to start from. <see langword="null"/> removes it.</param>
	/// <returns>Style with added BasedOn</returns>
	public Style<T> BasedOn(Style? value)
	{
		MauiStyle.BasedOn = value;
		return this;
	}

	/// <summary>
	/// Add Setters
	/// </summary>
	/// <param name="property">"The <see cref="BindableProperty"/> to mauiStyle </param>
	/// <param name="value">The value for the <see cref="BindableProperty"/>. <see langword="null"/> overrides the value of a base style, if the property can be null, such as a color.</param>
	/// <returns>Style with added setters</returns>
	public Style<T> Add(BindableProperty property, object? value)
	{
		MauiStyle.Setters.Add(property, value);
		return this;
	}

	/// <summary>
	/// Add Setters
	/// </summary>
	/// <param name="setters"></param>
	/// <returns>Style with added setters</returns>
	public Style<T> Add(params ReadOnlySpan<(BindableProperty Property, object Value)> setters)
	{
		foreach (var (property, value) in setters)
		{
			Add(property, value);
		}

		return this;
	}

	/// <summary>Adds a setter whose value is a resource of the app, like <c>{StaticResource}</c> in XAML.</summary>
	/// <param name="property">The property to set.</param>
	/// <param name="key">The key of the resource in <c>Application.Current.Resources</c> or in a dictionary merged into it.</param>
	/// <returns>The same style.</returns>
	/// <remarks>It reads the resource once, when it's called. The app must exist and its <c>Resources</c> must contain the key by then. A <see cref="ResourceDictionary"/> of styles doesn't find its own keys while it is being built: first add the dictionary with the colors to <c>Resources.MergedDictionaries</c>, then create the one with the styles.</remarks>
	/// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="key"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException">There is no <c>Application.Current</c> yet.</exception>
	/// <exception cref="KeyNotFoundException">The app has no resource with this key.</exception>
	public Style<T> StaticResource(BindableProperty property, string key)
	{
		ArgumentNullException.ThrowIfNull(property);

		MauiStyle.Setters.Add(property, ResourceLookup.FindInApp(key));
		return this;
	}

	/// <summary>
	/// Adds the supplied <paramref name="light"/> and <paramref name="dark"/> values in an <see cref="AppThemeBinding"/>.
	/// </summary>
	/// <param name="property">"The <see cref="BindableProperty"/> to mauiStyle </param>
	/// <param name="light">The light value for the <see cref="BindableProperty"/>. If it is <see langword="null"/>, the property is null in that theme: <paramref name="dark"/> isn't used instead.</param>
	/// <param name="dark">The dark value for the <see cref="BindableProperty"/>. If it is <see langword="null"/>, the property is null in that theme: <paramref name="light"/> isn't used instead.</param>
	/// <returns>Style with added setters</returns>
	public Style<T> AddAppThemeBinding(BindableProperty property, object? light, object? dark)
	{
		MauiStyle.Setters.Add(property, new AppThemeBinding
		{
			Light = light,
			Dark = dark
		});
		return this;
	}

	/// <summary>
	/// Adds the supplied <paramref name="setters"/> in an <see cref="AppThemeBinding"/>.
	/// </summary>
	/// <param name="setters">A set of <see cref="BindableProperty"/>, and value for light and dark theme.</param>
	/// <returns>Style with added setters</returns>
	public Style<T> AddAppThemeBindings(params ReadOnlySpan<(BindableProperty Property, object Light, object Dark)> setters)
	{
		foreach (var (property, light, dark) in setters)
		{
			AddAppThemeBinding(property, light, dark);
		}

		return this;
	}

	/// <summary>
	/// Add Behaviors
	/// </summary>
	/// <param name="behaviors"></param>
	/// <returns>Style with added behaviors</returns>
	public Style<T> Add(params ReadOnlySpan<Behavior> behaviors)
	{
		foreach (var behavior in behaviors)
		{
			MauiStyle.Behaviors.Add(behavior);
		}

		return this;
	}

	/// <summary>
	/// Add Triggers
	/// </summary>
	/// <param name="triggers"></param>
	/// <returns>Style with added Triggers</returns>
	public Style<T> Add(params ReadOnlySpan<TriggerBase> triggers)
	{
		foreach (var trigger in triggers)
		{
			MauiStyle.Triggers.Add(trigger);
		}

		return this;
	}

	/// <summary>
	/// Set CanCascade
	/// </summary>
	/// <param name="value"></param>
	/// <returns>Style with added CanCascade</returns>
	public Style<T> CanCascade(bool value)
	{
		MauiStyle.CanCascade = value;
		return this;
	}
}