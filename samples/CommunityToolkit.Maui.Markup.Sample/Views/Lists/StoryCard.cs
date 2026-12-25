namespace CommunityToolkit.Maui.Markup.Sample.Views.Lists;

sealed class StoryCard : Border
{
	public StoryCard()
	{
		this.Padding(12)
			.Content(new VerticalStackLayout()
				.Spacing(4)
				.Children(
					new Label()
						.Bold()
						.Bind(Label.TextProperty, static (StoryModel story) => story.Title, mode: BindingMode.OneTime),

					new Label()
						.FontSize(12)
						.Bind(Label.TextProperty, static (StoryModel story) => story.By, mode: BindingMode.OneTime)));
	}
}