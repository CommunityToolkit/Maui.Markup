namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class NavigationSamplePage : PagesSampleContentPage
{
	public NavigationSamplePage() : base("Navigation")
	{
		// iOS and Mac Catalyst show this on the back button of the page that is pushed on top of this one
		this.NavigationPageBackButtonTitle("Overview")
			.Content(new VerticalStackLayout()
				.Spacing(12)
				.Padding(16)
				.Children(
					new Label()
						.Text("Each button opens a page on top of this one. The first page has a back button, and this page chose its text on iOS and Mac Catalyst. The second page has no navigation bar."),

					new Button()
						.Text("Open a page")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(() => Navigation.PushAsync(new PushedPage())),

					new Button()
						.Text("Open without a navigation bar")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(() => Navigation.PushAsync(new FullScreenPage()))));
	}
}