namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class ChatViewModel : BaseViewModel
{
	public ObservableCollection<ChatMessage> Messages { get; } =
	[
		new("Today", IsSystem: true),
		new("Hello! What are you building?"),
		new UserMessage("A chat with three kinds of rows")
	];

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SendCommand))]
	public partial string Draft { get; set; } = string.Empty;

	bool CanSend => !string.IsNullOrWhiteSpace(Draft);

	[RelayCommand(CanExecute = nameof(CanSend))]
	void Send()
	{
		Messages.Add(new UserMessage(Draft));
		Messages.Add(new($"You wrote {Draft.Length} characters"));
		Draft = string.Empty;
	}
}