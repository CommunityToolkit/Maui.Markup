namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class InboxViewModel : BaseViewModel
{
	public IReadOnlyList<string> Messages { get; } = ["Release notes are ready", "Your build passed", "A new review is waiting"];

	// null removes the badge, and "" would show a dot
	[ObservableProperty]
	public partial string? BadgeText { get; private set; } = "3";

	[RelayCommand]
	void MarkAllAsRead() => BadgeText = null;
}