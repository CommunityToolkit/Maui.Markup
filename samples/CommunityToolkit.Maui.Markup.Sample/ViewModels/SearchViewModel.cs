namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class SearchViewModel : BaseViewModel
{
	static readonly string[] messages = ["Release notes are ready", "Your build passed", "A new review is waiting", "Lunch on Friday?"];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Results))]
	public partial string? Query { get; set; }

	public IReadOnlyList<string> Results => [.. messages.Where(message => message.Contains(Query ?? string.Empty, StringComparison.CurrentCultureIgnoreCase))];
}