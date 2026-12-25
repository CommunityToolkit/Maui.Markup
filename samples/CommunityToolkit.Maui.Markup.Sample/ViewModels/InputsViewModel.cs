namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class InputsViewModel : BaseViewModel
{
	static readonly IReadOnlyList<string> topics = [".NET MAUI", "C# Markup", "Hot Reload", "NativeAOT", "Source Generators", "Analyzers"];

	public InputsViewModel() => SearchTopics(null);

	[ObservableProperty]
	public partial string? Email { get; set; }

	[ObservableProperty]
	public partial string? Password { get; set; }

	[ObservableProperty]
	public partial string? SignInResult { get; set; }

	[ObservableProperty]
	public partial string? SearchResults { get; set; }

	[ObservableProperty]
	public partial string? Message { get; set; }

	[ObservableProperty]
	public partial string? DraftStatus { get; set; }

	[RelayCommand]
	void SignIn()
	{
		SignInResult = string.IsNullOrWhiteSpace(Email) ? "Enter your email first" : $"Signed in as {Email}";
		Password = null;
	}

	[RelayCommand]
	void SearchTopics(string? searchText)
	{
		var matches = topics.Where(topic => topic.Contains(searchText ?? string.Empty, StringComparison.OrdinalIgnoreCase)).ToList();
		SearchResults = matches.Count is 0 ? "No topics found" : string.Join('\n', matches);
	}

	[RelayCommand]
	void SaveDraft() => DraftStatus = $"Saved draft, length {Message?.Length ?? 0}";
}
