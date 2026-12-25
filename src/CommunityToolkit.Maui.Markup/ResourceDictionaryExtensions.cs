using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Extension methods for <see cref="ResourceDictionary"/>.</summary>
public static partial class ResourceDictionaryExtensions
{
	/// <summary>Gets a resource when it exists and has the type <typeparamref name="TValue"/>: <c>Resources.TryGetValue("Primary", out Color? primary)</c>.</summary>
	/// <typeparam name="TValue">The type of the resource, such as <see cref="Color"/>, <see langword="double"/> or <see cref="Style"/>.</typeparam>
	/// <param name="resources">The dictionary to look in, including the dictionaries merged into it.</param>
	/// <param name="key">The key of the resource.</param>
	/// <param name="value">The resource. For a XAML <c>OnPlatform</c> or <c>OnIdiom</c> resource, its value on the current platform or type of device.</param>
	/// <returns><see langword="true"/> when the dictionary has a value of this type for the key. A XAML <c>OnPlatform</c> or <c>OnIdiom</c> resource that sets no value for the current platform or type of device gives <see langword="false"/> for a class, such as <see langword="string"/>, but <see langword="true"/> and <c>0</c> for a <see langword="double"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
	public static bool TryGetValue<TValue>(this ResourceDictionary resources, string key, [NotNullWhen(true)] out TValue? value)
	{
		ArgumentNullException.ThrowIfNull(key);

		value = default;
		return resources.TryGetValue(key, out object? resource)
			&& ResourceLookup.TryConvert(resource, out value)
			&& value is not null;
	}
}