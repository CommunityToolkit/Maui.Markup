namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="InputView"/>.</summary>
public static partial class InputViewExtensions
{
	/// <summary>Sets <see cref="InputView.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <typeparam name="TInputView">The type of the <paramref name="inputView"/>.</typeparam>
	/// <param name="inputView">The <see cref="InputView"/> to change.</param>
	/// <returns>The same <paramref name="inputView"/>, so calls chain.</returns>
	public static TInputView Uppercase<TInputView>(this TInputView inputView) where TInputView : InputView
	{
		inputView.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return inputView;
	}

	/// <summary>Sets <see cref="InputView.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <typeparam name="TInputView">The type of the <paramref name="inputView"/>.</typeparam>
	/// <param name="inputView">The <see cref="InputView"/> to change.</param>
	/// <returns>The same <paramref name="inputView"/>, so calls chain.</returns>
	public static TInputView Lowercase<TInputView>(this TInputView inputView) where TInputView : InputView
	{
		inputView.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return inputView;
	}
}