using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup.Sample.Views.Lists;

sealed class StoryCard : Border
{
	public StoryCard()
	{
		Stroke = Colors.Gray;
		StrokeShape = new RoundRectangle { CornerRadius = 12 };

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