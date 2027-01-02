namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class FullScreenPage : PagesSampleContentPage
{
	public FullScreenPage() : base("Full screen")
	{
		this.NavigationPageHasNavigationBar(false)
			.Content(new VerticalStackLayout()
				.Spacing(12)
				.Padding(16)
				.CenterVertical()
				.Children(
					new Label()
						.Text("This page has no navigation bar, so it brings its own way back")
						.TextCenter(),

					new Button()
						.Text("Close")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(() => Navigation.PopAsync())));
	}
}