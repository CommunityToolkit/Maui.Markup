namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Values for any Markup method, <c>Set</c> and <see cref="Style{T}"/>: a value for the current platform or device type, and the app's resources.
/// Add <c>using static CommunityToolkit.Maui.Markup.MarkupValues;</c> to call them by their short names.
/// </summary>
public static class MarkupValues
{
	/// <summary>Returns the value for the platform that the app runs on, or <paramref name="defaultValue"/> when that platform has none, like <c>{OnPlatform}</c> in XAML.</summary>
	/// <typeparam name="TValue">The type of the values, which C# takes from <paramref name="defaultValue"/>: write <c>15.0</c> for a <see langword="double"/>, not <c>15</c>.</typeparam>
	/// <param name="defaultValue">The value for every platform that has none of its own.</param>
	/// <param name="android">The value on Android.</param>
	/// <param name="iOS">The value on iOS and iPadOS. Mac Catalyst doesn't use it.</param>
	/// <param name="macCatalyst">The value on Mac Catalyst.</param>
	/// <param name="windows">The value on Windows.</param>
	/// <returns>The value for the current platform.</returns>
	/// <remarks><see langword="null"/> and <see langword="default"/> mean that the platform has no value of its own. For zero, write <c>0</c> or <c>Thickness.Zero</c>.</remarks>
	public static TValue OnPlatform<TValue>(TValue defaultValue, TValue? android = null, TValue? iOS = null, TValue? macCatalyst = null, TValue? windows = null)
		where TValue : struct
		=> GetPlatformValue(android, iOS, macCatalyst, windows) ?? defaultValue;

	/// <summary>Returns the value for the platform that the app runs on, or <paramref name="defaultValue"/> when that platform has none, like <c>{OnPlatform}</c> in XAML.</summary>
	/// <typeparam name="TValue">The type of the values. Write it when they have different types, such as <c>OnPlatform&lt;Brush&gt;(Colors.White, windows: Brush.Transparent)</c>.</typeparam>
	/// <param name="defaultValue">The value for every platform that has none of its own.</param>
	/// <param name="android">The value on Android.</param>
	/// <param name="iOS">The value on iOS and iPadOS. Mac Catalyst doesn't use it.</param>
	/// <param name="macCatalyst">The value on Mac Catalyst.</param>
	/// <param name="windows">The value on Windows.</param>
	/// <returns>The value for the current platform.</returns>
	/// <remarks><see langword="null"/> means that the platform has no value of its own. To use <see langword="null"/> on one platform, call the overload that takes pairs: <c>OnPlatform(cardShadow, (DevicePlatform.Android, null))</c>. Every value is created, also those of other platforms, so choose between views with <c>DeviceInfo.Platform</c> instead.</remarks>
	public static TValue OnPlatform<TValue>(TValue defaultValue, TValue? android = null, TValue? iOS = null, TValue? macCatalyst = null, TValue? windows = null)
		where TValue : class?
		=> GetPlatformValue(android, iOS, macCatalyst, windows) ?? defaultValue;

	/// <summary>Returns the first value whose platform is the one that the app runs on, or <paramref name="defaultValue"/> when none is. Use it for a platform without a parameter of its own, such as <c>DevicePlatform.Tizen</c>, and to use <see langword="null"/> on one platform.</summary>
	/// <typeparam name="TValue">The type of the values.</typeparam>
	/// <param name="defaultValue">The value for every platform that has none of its own.</param>
	/// <param name="platformValues">The platforms and their values, such as <c>(DevicePlatform.Tizen, 14.0)</c>.</param>
	/// <returns>The value for the current platform.</returns>
	public static TValue OnPlatform<TValue>(TValue defaultValue, params ReadOnlySpan<(DevicePlatform Platform, TValue Value)> platformValues)
	{
		var currentPlatform = DeviceInfo.Platform;

		foreach (var (platform, value) in platformValues)
		{
			if (platform == currentPlatform)
			{
				return value;
			}
		}

		return defaultValue;
	}

	/// <summary>Returns the value for the type of device that the app runs on, or <paramref name="defaultValue"/> when that type has none, like <c>{OnIdiom}</c> in XAML.</summary>
	/// <typeparam name="TValue">The type of the values, which C# takes from <paramref name="defaultValue"/>: write <c>15.0</c> for a <see langword="double"/>, not <c>15</c>.</typeparam>
	/// <param name="defaultValue">The value for every type of device that has none of its own.</param>
	/// <param name="phone">The value on a phone.</param>
	/// <param name="tablet">The value on a tablet.</param>
	/// <param name="desktop">The value on a computer.</param>
	/// <param name="tv">The value on a TV.</param>
	/// <param name="watch">The value on a watch.</param>
	/// <returns>The value for the current type of device.</returns>
	/// <remarks><see langword="null"/> and <see langword="default"/> mean that the type of device has no value of its own. For zero, write <c>0</c> or <c>Thickness.Zero</c>.</remarks>
	public static TValue OnIdiom<TValue>(TValue defaultValue, TValue? phone = null, TValue? tablet = null, TValue? desktop = null, TValue? tv = null, TValue? watch = null)
		where TValue : struct
		=> GetIdiomValue(phone, tablet, desktop, tv, watch) ?? defaultValue;

	/// <summary>Returns the value for the type of device that the app runs on, or <paramref name="defaultValue"/> when that type has none, like <c>{OnIdiom}</c> in XAML.</summary>
	/// <typeparam name="TValue">The type of the values. Write it when they have different types, such as <c>OnIdiom&lt;Brush&gt;(Colors.White, desktop: Brush.Transparent)</c>.</typeparam>
	/// <param name="defaultValue">The value for every type of device that has none of its own.</param>
	/// <param name="phone">The value on a phone.</param>
	/// <param name="tablet">The value on a tablet.</param>
	/// <param name="desktop">The value on a computer.</param>
	/// <param name="tv">The value on a TV.</param>
	/// <param name="watch">The value on a watch.</param>
	/// <returns>The value for the current type of device.</returns>
	/// <remarks><see langword="null"/> means that the type of device has no value of its own. To use <see langword="null"/> on one type of device, make it the default and name the others: <c>OnIdiom&lt;Shadow?&gt;(null, tablet: cardShadow, desktop: cardShadow)</c>. Every value is created, also those of other types of device, so choose between views with <c>DeviceInfo.Idiom</c> instead.</remarks>
	public static TValue OnIdiom<TValue>(TValue defaultValue, TValue? phone = null, TValue? tablet = null, TValue? desktop = null, TValue? tv = null, TValue? watch = null)
		where TValue : class?
		=> GetIdiomValue(phone, tablet, desktop, tv, watch) ?? defaultValue;

	/// <summary>Returns a resource of the app, like <c>{StaticResource}</c> in XAML: <c>.TextColor(StaticResource&lt;Color&gt;("Primary"))</c>.</summary>
	/// <typeparam name="TValue">The type of the resource, such as <see cref="Color"/>, <see langword="double"/> or <see cref="Style"/>.</typeparam>
	/// <param name="key">The key of the resource in <c>Application.Current.Resources</c> or in a dictionary merged into it.</param>
	/// <returns>The resource. For a XAML <c>OnPlatform</c> or <c>OnIdiom</c> resource, its value on the current platform or type of device. When the resource sets none for it, that is the default of <typeparamref name="TValue"/>, as in XAML: <see langword="null"/> for a class, such as <see langword="string"/>, and <c>0</c> for a <see langword="double"/>.</returns>
	/// <remarks>It reads the resource once, when it's called. The app must exist and its <c>Resources</c> must contain the key by then. To follow later changes, call <c>DynamicResource</c> on the element.</remarks>
	/// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException">There is no <c>Application.Current</c> yet, for example in a page that the app's constructor receives.</exception>
	/// <exception cref="KeyNotFoundException">The app has no resource with this key.</exception>
	/// <exception cref="InvalidCastException">The resource has another type.</exception>
	public static TValue StaticResource<TValue>(string key)
	{
		var resource = ResourceLookup.FindInApp(key);

		// An OnPlatform resource without a value for this platform is null, as in XAML
		return ResourceLookup.TryConvert(resource, out TValue? value)
			? value!
			: throw new InvalidCastException($"The resource for key {key} is {resource?.GetType().ToString() ?? "null"}, not {typeof(TValue)}.");
	}

	static TValue? GetPlatformValue<TValue>(TValue? android, TValue? iOS, TValue? macCatalyst, TValue? windows)
	{
		var platform = DeviceInfo.Platform;

		return platform == DevicePlatform.Android ? android
			: platform == DevicePlatform.iOS ? iOS
			: platform == DevicePlatform.MacCatalyst ? macCatalyst
			: platform == DevicePlatform.WinUI ? windows
			: default;
	}

	static TValue? GetIdiomValue<TValue>(TValue? phone, TValue? tablet, TValue? desktop, TValue? tv, TValue? watch)
	{
		var idiom = DeviceInfo.Idiom;

		return idiom == DeviceIdiom.Phone ? phone
			: idiom == DeviceIdiom.Tablet ? tablet
			: idiom == DeviceIdiom.Desktop ? desktop
			: idiom == DeviceIdiom.TV ? tv
			: idiom == DeviceIdiom.Watch ? watch
			: default;
	}
}