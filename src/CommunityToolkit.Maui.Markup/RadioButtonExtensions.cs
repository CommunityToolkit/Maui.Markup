namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="RadioButton"/>.</summary>
public static partial class RadioButtonExtensions
{
	/// <summary>Sets <see cref="RadioButton.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish i becomes I, not İ.</remarks>
	/// <typeparam name="TRadioButton">The type of the <paramref name="radioButton"/>.</typeparam>
	/// <param name="radioButton">The <see cref="RadioButton"/> to change.</param>
	/// <returns>The same <paramref name="radioButton"/>, so calls chain.</returns>
	public static TRadioButton Uppercase<TRadioButton>(this TRadioButton radioButton) where TRadioButton : RadioButton
	{
		radioButton.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return radioButton;
	}

	/// <summary>Sets <see cref="RadioButton.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <remarks>In .NET MAUI 11, casing ignores the app's language, so a Turkish I becomes i, not ı.</remarks>
	/// <typeparam name="TRadioButton">The type of the <paramref name="radioButton"/>.</typeparam>
	/// <param name="radioButton">The <see cref="RadioButton"/> to change.</param>
	/// <returns>The same <paramref name="radioButton"/>, so calls chain.</returns>
	public static TRadioButton Lowercase<TRadioButton>(this TRadioButton radioButton) where TRadioButton : RadioButton
	{
		radioButton.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return radioButton;
	}
}