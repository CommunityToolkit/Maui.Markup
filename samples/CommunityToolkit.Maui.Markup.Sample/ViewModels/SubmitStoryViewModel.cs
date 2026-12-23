namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class SubmitStoryViewModel : BaseViewModel
{
	[ObservableProperty]
	public partial string? Title { get; set; }

	[ObservableProperty]
	public partial string? Url { get; set; }

	[ObservableProperty]
	public partial string? Text { get; set; }
}