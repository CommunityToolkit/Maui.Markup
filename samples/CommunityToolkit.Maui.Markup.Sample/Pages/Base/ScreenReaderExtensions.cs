namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

static class ScreenReaderExtensions
{
	// On Android, a description stops TalkBack's actions in a text field. On iOS, Mac Catalyst and Windows, only a description names the field.
	public static TView ScreenReaderName<TView>(this TView view, string name) where TView : View =>
		OperatingSystem.IsAndroid() ? view.SemanticHint(name) : view.SemanticDescription(name);
}