using static CommunityToolkit.Maui.Markup.GridRowsColumns;
using AndroidApplication = Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.Application;
using SoftInputMode = Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.WindowSoftInputModeAdjust;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class ChatPage : BaseContentPage<ChatViewModel>
{
	public ChatPage(ChatViewModel chatViewModel) : base(chatViewModel, "Chat")
	{
		Content = new Grid()
			.RowDefinitions(
				(Row.Header, Auto),
				(Row.Messages, Star),
				(Row.Input, Auto))
			.ColumnDefinitions(
				(Column.Draft, Star),
				(Column.Send, Auto))
			.Spacing(8)
			.Padding(16)
			.SafeAreaEdges(SafeAreaEdges.All)
			.Children(
				new Label().Text("A chat with three kinds of rows, chosen by one template selector. Send a message to add rows.")
					.Row(Row.Header).Column(Column.Draft, Column.Send),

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

	enum Row { Header, Messages, Input }

	enum Column { Draft, Send }

	// Android moves the whole window up for the keyboard by default, which pushes the messages off the screen
	protected override void OnAppearing()
	{
		base.OnAppearing();
		SetAndroidSoftInputMode(SoftInputMode.Resize);
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		SetAndroidSoftInputMode(SoftInputMode.Pan);
	}

	static void SetAndroidSoftInputMode(SoftInputMode softInputMode)
	{
		if (Application.Current is Application application)
		{
			AndroidApplication.SetWindowSoftInputModeAdjust(application, softInputMode);
		}
	}

	static Label CreateSystemLabel() => new Label()
		.FontSize(12)
		.TextCenterHorizontal()
		.Bind(Label.TextProperty, static (ChatMessage message) => message.Text, mode: BindingMode.OneTime);
}