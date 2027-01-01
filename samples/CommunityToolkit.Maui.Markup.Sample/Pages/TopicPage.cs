namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class TopicPage : PagesSampleContentPage
{
	public TopicPage(Action showLastTopic) : base(string.Empty)
	{
		this.Bind(Page.TitleProperty, static (TopicModel topic) => topic.Name)
			.Content(new VerticalStackLayout()
				.Spacing(12)
				.Padding(16)
				.Children(
					new Label()
						.Text("A template created this tab for one item of a list. The button selects the last item."),

					new Label()
						.Bind(Label.TextProperty, static (TopicModel topic) => topic.Summary),

					new Button()
						.Text("Show the last topic")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(showLastTopic)));
	}
}