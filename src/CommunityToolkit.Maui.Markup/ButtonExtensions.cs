namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="Button"/>.</summary>
public static partial class ButtonExtensions
{
	/// <summary>Sets <see cref="Button.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <typeparam name="TButton">The type of the <paramref name="button"/>.</typeparam>
	/// <param name="button">The <see cref="Button"/> to change.</param>
	/// <returns>The same <paramref name="button"/>, so calls chain.</returns>
	public static TButton Uppercase<TButton>(this TButton button) where TButton : Button
	{
		button.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return button;
	}

	/// <summary>Sets <see cref="Button.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <typeparam name="TButton">The type of the <paramref name="button"/>.</typeparam>
	/// <param name="button">The <see cref="Button"/> to change.</param>
	/// <returns>The same <paramref name="button"/>, so calls chain.</returns>
	public static TButton Lowercase<TButton>(this TButton button) where TButton : Button
	{
		button.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return button;
	}
}