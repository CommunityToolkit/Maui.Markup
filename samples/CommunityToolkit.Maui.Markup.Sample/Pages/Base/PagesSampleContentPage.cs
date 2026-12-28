namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

abstract class PagesSampleContentPage : ContentPage
{
	protected PagesSampleContentPage(string pageTitle)
	{
		// The default icon color is hard to read on the orange navigation bar
		this.Title(pageTitle)
			.NavigationPageIconColor(light: Colors.Black, dark: Colors.White);
	}
}