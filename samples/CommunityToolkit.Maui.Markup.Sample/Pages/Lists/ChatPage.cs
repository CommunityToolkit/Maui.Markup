using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class ChatPage : BaseContentPage<ChatViewModel>
{
	public ChatPage(ChatViewModel chatViewModel) : base(chatViewModel, "Chat")
	{
		Content = new Grid()
			.RowDefinitions(
				(Row.Messages, Star),
				(Row.Input, Auto))
			.ColumnDefinitions(
				(Column.Draft, Star),
				(Column.Send, Auto))
			.Spacing(8)
			.Padding(16)
			.Children(
				new CollectionView()
					.Row(Row.Messages).Column(Column.Draft, Column.Send)
					.VerticalList(itemSpacing: 8)
					.ItemsUpdatingScrollMode(ItemsUpdatingScrollMode.KeepLastItemInView)
					.ItemTemplate(new TemplateSelector<ChatMessage>()
						.Case<UserMessage>(() => new ChatBubble(Colors.LightSkyBlue).End())
						.When(static message => message.IsSystem, CreateSystemLabel)
						.Default(() => new ChatBubble(Colors.LightGray).Start()))
					.Footer(new BoxView().Height(8))
					.Bind(ItemsView.ItemsSourceProperty, static (ChatViewModel vm) => vm.Messages),

				new Entry()
					.Row(Row.Input).Column(Column.Draft)
					.Placeholder("Write a message")
					.ScreenReaderName("Message")
					.Bind(Entry.TextProperty, static (ChatViewModel vm) => vm.Draft, static (vm, text) => vm.Draft = text ?? string.Empty),

				new Button()
					.Row(Row.Input).Column(Column.Send)
					.Text("Send")
					.BindCommand(static (ChatViewModel vm) => vm.SendCommand, mode: BindingMode.OneTime));
	}

	enum Row { Messages, Input }

	enum Column { Draft, Send }

	static Label CreateSystemLabel() => new Label()
		.FontSize(12)
		.TextCenterHorizontal()
		.Bind(Label.TextProperty, static (ChatMessage message) => message.Text, mode: BindingMode.OneTime);
}