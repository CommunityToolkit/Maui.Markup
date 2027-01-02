namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class StoryFeedPage : BaseContentPage<StoryFeedViewModel>
{
	public StoryFeedPage(StoryFeedViewModel storyFeedViewModel) : base(storyFeedViewModel, "Story Feed")
	{
		Content = new CollectionView()
			.VerticalGrid(span: 2, itemSpacing: 8)
			.SelectionMode(SelectionMode.Single)
			.Header(new VerticalStackLayout()
				.Spacing(8)
				.Children(
					new Label().Text("Stories in a grid with two columns. Select a story to see it in an alert."),

					new Label().Text("Top Stories").Font(size: 20, bold: true).Margins(bottom: 8)))
			.EmptyView("There are no stories")
			.ItemTemplate(() => new StoryCard())
			.OnSelectionChanged(HandleSelectionChanged)
			.Bind(ItemsView.ItemsSourceProperty, static (StoryFeedViewModel vm) => vm.Stories)
			.Margin(16);
	}

	async Task HandleSelectionChanged(CollectionView collectionView, SelectionChangedEventArgs e)
	{
		// Clearing the selection raises this event again, with nothing selected
		if (e.CurrentSelection.FirstOrDefault() is StoryModel story)
		{
			collectionView.SelectedItem = null;
			await DisplayAlertAsync(story.Title, story.Description, "OK");
		}
	}
}