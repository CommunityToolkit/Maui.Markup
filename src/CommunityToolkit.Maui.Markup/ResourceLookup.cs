namespace CommunityToolkit.Maui.Markup;

static class ResourceLookup
{
	public static object? FindInApp(string key)
	{
		ArgumentNullException.ThrowIfNull(key);

		if (Application.Current is not Application app)
		{
			throw new InvalidOperationException($"StaticResource can't look up key {key}, because the app doesn't exist yet (Application.Current is null). Create the page in the app's CreateWindow, or call DynamicResource on the element.");
		}

		return app.Resources.TryGetValue(key, out var resource)
			? resource
			: throw new KeyNotFoundException($"StaticResource not found for key {key}. Add it to the app's Resources before this code runs: a dictionary that is still being built isn't in them yet. The resources of a page or another parent aren't searched: call DynamicResource on the element for those.");
	}

	public static object? FindInElementOrApp(BindableObject bindable, string key)
	{
		ArgumentNullException.ThrowIfNull(key);

		return bindable is VisualElement element && element.Resources.TryGetValue(key, out var resource)
			? resource
			: FindInApp(key);
	}

	/// <returns>Whether the resource has this type. The value can be <see langword="null"/> then, for an <c>OnPlatform</c> resource without a value for the current platform.</returns>
	public static bool TryConvert<TValue>(object? resource, out TValue? value)
	{
		switch (resource)
		{
			case TValue typedResource:
				value = typedResource;
				return true;
			case OnPlatform<TValue> onPlatform:
				value = onPlatform;
				return true;
			case OnIdiom<TValue> onIdiom:
				value = onIdiom;
				return true;
			case IMauiStyleWrapper { MauiStyle: TValue mauiStyle }:
				value = mauiStyle;
				return true;
			default:
				value = default;
				return false;
		}
	}
}