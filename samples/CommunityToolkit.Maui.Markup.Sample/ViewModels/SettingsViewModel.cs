namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class SettingsViewModel(SettingsService settingsService) : BaseViewModel
{
	readonly SettingsService settingsService = settingsService;

	[ObservableProperty]
	public partial int NumberOfTopStoriesToFetch { get; set; } = settingsService.NumberOfTopStoriesToFetch;

	[ObservableProperty]
	public partial bool IsStoryCountOutOfRange { get; set; }

	partial void OnNumberOfTopStoriesToFetchChanged(int value)
	{
		settingsService.NumberOfTopStoriesToFetch = value;
	}

	[RelayCommand]
	void ResetNumberOfTopStoriesToFetch()
	{
		NumberOfTopStoriesToFetch = SettingsService.DefaultStoriesToFetch;

		// Text that isn't a number, such as an emptied box, never reaches the count, so an unchanged count must still refresh the box
		OnPropertyChanged(nameof(NumberOfTopStoriesToFetch));
	}
}