namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="InputView"/>.</summary>
public static partial class InputViewExtensions
{
	/// <summary>Sets <see cref="InputView.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Uppercase"/>.</summary>
	/// <remarks>
	/// <para>In .NET MAUI 11 this can change the text itself: a view model with a two-way binding can get the changed text, also for a value that it only loaded.</para>
	/// <para>In .NET MAUI 11, casing ignores the app's language, so a Turkish i becomes I, not İ.</para>
	/// </remarks>
	/// <typeparam name="TInputView">The type of the <paramref name="inputView"/>.</typeparam>
	/// <param name="inputView">The <see cref="InputView"/> to change.</param>
	/// <returns>The same <paramref name="inputView"/>, so calls chain.</returns>
	public static TInputView Uppercase<TInputView>(this TInputView inputView) where TInputView : InputView
	{
		inputView.TextTransform = Microsoft.Maui.TextTransform.Uppercase;
		return inputView;
	}

	/// <summary>Sets <see cref="InputView.TextTransform"/> to <see cref="Microsoft.Maui.TextTransform.Lowercase"/>.</summary>
	/// <remarks>
	/// <para>In .NET MAUI 11 this can change the text itself: a view model with a two-way binding can get the changed text, also for a value that it only loaded.</para>
	/// <para>In .NET MAUI 11, casing ignores the app's language, so a Turkish I becomes i, not ı.</para>
	/// </remarks>
	/// <typeparam name="TInputView">The type of the <paramref name="inputView"/>.</typeparam>
	/// <param name="inputView">The <see cref="InputView"/> to change.</param>
	/// <returns>The same <paramref name="inputView"/>, so calls chain.</returns>
	public static TInputView Lowercase<TInputView>(this TInputView inputView) where TInputView : InputView
	{
		inputView.TextTransform = Microsoft.Maui.TextTransform.Lowercase;
		return inputView;
	}
}