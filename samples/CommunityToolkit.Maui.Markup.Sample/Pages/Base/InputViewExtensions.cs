namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

static class InputViewExtensions
{
	// On Android, a description stops TalkBack's actions in a text field. On iOS, Mac Catalyst and Windows, only a description names the field.
	public static TInputView ScreenReaderName<TInputView>(this TInputView inputView, string name) where TInputView : InputView =>
		OperatingSystem.IsAndroid() ? inputView.SemanticHint(name) : inputView.SemanticDescription(name);
}