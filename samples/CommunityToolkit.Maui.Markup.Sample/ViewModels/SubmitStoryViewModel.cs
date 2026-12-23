namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class SubmitStoryViewModel : BaseViewModel
{
	public static IReadOnlyList<string> TitlePrefixes { get; } = ["Ask HN", "Show HN", "Tell HN"];

	[ObservableProperty]
	public partial string? Title { get; set; }

	[ObservableProperty]
	public partial string? Url { get; set; }

	[ObservableProperty]
	public partial string? Text { get; set; }

	[RelayCommand]
	void StartTitleWith(string titlePrefix)
	{
		var title = Title ?? string.Empty;
		var previousPrefix = TitlePrefixes.Select(static prefix => $"{prefix}: ").FirstOrDefault(prefix => title.StartsWith(prefix, StringComparison.Ordinal));
		Title = $"{titlePrefix}: {title[(previousPrefix?.Length ?? 0)..]}";
	}
}