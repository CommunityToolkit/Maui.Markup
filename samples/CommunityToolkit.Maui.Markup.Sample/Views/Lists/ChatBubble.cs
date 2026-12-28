using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup.Sample.Views.Lists;

sealed class ChatBubble : Border
{
	public ChatBubble(Color backgroundColor)
	{
		StrokeShape = new RoundRectangle { CornerRadius = 12 };
		StrokeThickness = 0;

		this.Padding(12, 8)
			.BackgroundColor(backgroundColor)
			.Content(new Label()
				.TextColor(Colors.Black)
				.Bind(Label.TextProperty, static (ChatMessage message) => message.Text, mode: BindingMode.OneTime));
	}
}