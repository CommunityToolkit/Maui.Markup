namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="Button"/>.</summary>
public static partial class ButtonExtensions
{
	/// <summary>Sets <see cref="Button.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish i becomes I, not İ.</remarks>
	/// <typeparam name="TButton">The type of the <paramref name="button"/>.</typeparam>
	/// <param name="button">The <see cref="Button"/> to change.</param>
	/// <returns>The same <paramref name="button"/>, so calls chain.</returns>
	public static TButton Uppercase<TButton>(this TButton button) where TButton : Button
	{
		button.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return button;
	}

	/// <summary>Sets <see cref="Button.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish I becomes i, not ı.</remarks>
	/// <typeparam name="TButton">The type of the <paramref name="button"/>.</typeparam>
	/// <param name="button">The <see cref="Button"/> to change.</param>
	/// <returns>The same <paramref name="button"/>, so calls chain.</returns>
	public static TButton Lowercase<TButton>(this TButton button) where TButton : Button
	{
		button.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return button;
	}
}