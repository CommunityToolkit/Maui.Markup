namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class PushedPage : PagesSampleContentPage
{
	public PushedPage() : base("Pushed")
	{
		this.Content(new Label()
			.Text("On iOS and Mac Catalyst, the page below chose the text of the back button")
			.Padding(16));
	}
}