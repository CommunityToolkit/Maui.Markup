namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

static class TabbedPageColorExtensions
{
	public static TTabbedPage ThemedTabColors<TTabbedPage>(this TTabbedPage tabbedPage) where TTabbedPage : TabbedPage => tabbedPage
		.BarBackgroundColor(light: Color.FromArgb("FFE6D5"), dark: Color.FromArgb("2B2B2B"))
		.SelectedTabColor(light: Color.FromArgb("A8470A"), dark: Color.FromArgb("FF9D57"))
		.UnselectedTabColor(light: Color.FromArgb("5F5F5F"), dark: Color.FromArgb("BBBBBB"));
}