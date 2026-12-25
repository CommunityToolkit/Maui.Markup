namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class StoryFeedPage : BaseContentPage<StoryFeedViewModel>
{
	public StoryFeedPage(StoryFeedViewModel storyFeedViewModel) : base(storyFeedViewModel, "Story Feed")
	{
		Content = new CollectionView()
			.VerticalGrid(span: 2, verticalItemSpacing: 8, horizontalItemSpacing: 8)
			.SelectionMode(SelectionMode.Single)
			.Header(new Label().Text("Today's Stories").Font(size: 20, bold: true).Margins(bottom: 8))
			.EmptyView("There are no stories today")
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