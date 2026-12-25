namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="RadioButton"/>.</summary>
public static partial class RadioButtonExtensions
{
	/// <summary>Sets <see cref="RadioButton.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <typeparam name="TRadioButton">The type of the <paramref name="radioButton"/>.</typeparam>
	/// <param name="radioButton">The <see cref="RadioButton"/> to change.</param>
	/// <returns>The same <paramref name="radioButton"/>, so calls chain.</returns>
	public static TRadioButton Uppercase<TRadioButton>(this TRadioButton radioButton) where TRadioButton : RadioButton
	{
		radioButton.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return radioButton;
	}

	/// <summary>Sets <see cref="RadioButton.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <typeparam name="TRadioButton">The type of the <paramref name="radioButton"/>.</typeparam>
	/// <param name="radioButton">The <see cref="RadioButton"/> to change.</param>
	/// <returns>The same <paramref name="radioButton"/>, so calls chain.</returns>
	public static TRadioButton Lowercase<TRadioButton>(this TRadioButton radioButton) where TRadioButton : RadioButton
	{
		radioButton.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return radioButton;
	}
}