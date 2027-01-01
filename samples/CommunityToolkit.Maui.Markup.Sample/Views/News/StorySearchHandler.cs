namespace CommunityToolkit.Maui.Markup.Sample.Views.News;

sealed partial class StorySearchHandler : SearchHandler
{
	readonly Func<StoryModel, Task> openStory;

	public StorySearchHandler(ObservableCollection<StoryModel> stories, Func<StoryModel, Task> openStory)
	{
		this.openStory = openStory;

		this.Placeholder("Search these stories")
			// iOS's own color is faint on the Shell's orange bar. Elsewhere the box follows the theme, where black can't be read in dark mode.
			.PlaceholderColor(OperatingSystem.IsIOS() ? AppStyles.BlackColor : null)
			.ShowsResults(true)
			.ItemTemplate(CreateResultLabel)
			.OnQueryChanged(ShowResults);

		// Stories load one at a time, also while the box has a query
		// No unsubscribe: the collection belongs to the view model that only this page owns, so both are collected together
		stories.CollectionChanged += (_, _) => ShowResults(Query);

		void ShowResults(string? query) => this.ItemsSource(FindStories(stories, query));
	}

	// .NET MAUI's SelectedItem doesn't change when the same result is picked again, but it still calls this method
	protected override async void OnItemSelected(object item)
	{
		base.OnItemSelected(item);

		if (item is StoryModel story)
		{
			await openStory(story);
		}
	}

	static List<StoryModel> FindStories(IReadOnlyCollection<StoryModel> stories, string? query) => string.IsNullOrWhiteSpace(query)
		? []
		: [.. stories.Where(story => story.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase))];

	static Label CreateResultLabel() => new Label()
		.LineBreakMode(LineBreakMode.TailTruncation)
		.MaxLines(1)
		.Padding(16, 0)
		// iOS sizes a result row without the padding and draws nothing behind it
		.Height(48)
		.TextCenterVertical()
		.BackgroundColor(light: Colors.White, dark: Colors.Black)
		.Font(size: 16)
		.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark)
		.Bind(Label.TextProperty, static (StoryModel story) => story.Title, mode: BindingMode.OneTime);
}