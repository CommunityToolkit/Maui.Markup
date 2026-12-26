using System.Diagnostics.CodeAnalysis;
using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class NewsPage : BaseContentPage<NewsViewModel>
{
	readonly IDispatcher dispatcher;
	RefreshView refreshView;

	public NewsPage(IDispatcher dispatcher,
					NewsViewModel newsViewModel) : base(newsViewModel, "Top Stories")
	{
		this.dispatcher = dispatcher;

		BindingContext.PullToRefreshFailed += HandlePullToRefreshFailed;
		SettingsService.NumberOfTopStoriesToFetchChanged += HandleNumberOfTopStoriesToFetchChanged;

		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToSettingsPage) }.Text("Settings"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToAnyControlPage), Order = ToolbarItemOrder.Secondary }.Text("Any Control"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToLayoutsPage), Order = ToolbarItemOrder.Secondary }.Text("Layouts"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToSubmitStoryPage), Order = ToolbarItemOrder.Secondary }.Text("Submit"));

		Build();
	}

	enum Row { Header, Stories }

	[MemberNotNull(nameof(refreshView))]
	public override void Build()
	{
		Content = new Grid()
			.SafeAreaEdges(left: SafeAreaRegions.Container, top: SafeAreaRegions.Container, right: SafeAreaRegions.Container, bottom: SafeAreaRegions.None)
			.RowDefinitions(
				(Row.Header, Auto),
				(Row.Stories, Star))
			.Children(
				new Label()
					.Text("This page binds a CollectionView to the top stories of Hacker News. Tap a story to read it, or pull down to refresh.")
					.Row(Row.Header).Column(0)
					.Padding(10)
					.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark),

				new RefreshView()
					.Row(Row.Stories).Column(0)
					.Content(new CollectionView { SelectionMode = SelectionMode.Single }
						.BackgroundColor(Colors.Transparent)
						.ItemTemplate(new StoryDataTemplate())
						.OnSelectionChanged(HandleSelectionChanged)
						.Bind(CollectionView.ItemsSourceProperty, static (NewsViewModel vm) => vm.TopStoryCollection)
						.AutomationId("NewsCollectionView"))
					.Bind(RefreshView.IsRefreshingProperty, static (NewsViewModel vm) => vm.IsListRefreshing, static (vm, isRefreshing) => vm.IsListRefreshing = isRefreshing)
					.BindCommand(static (NewsViewModel vm) => vm.PullToRefreshCommand, mode: BindingMode.OneTime)
					.AppThemeColorBinding(RefreshView.RefreshColorProperty, Colors.Black, Colors.LightGray)
					.Assign(out refreshView));
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();

		if (refreshView.Content is CollectionView collectionView
			&& IsNullOrEmpty(collectionView.ItemsSource))
		{
			TryRefreshCollectionView();
		}

		static bool IsNullOrEmpty(in IEnumerable? enumerable) => !enumerable?.GetEnumerator().MoveNext() ?? true;
	}

	async Task HandleSelectionChanged(CollectionView collectionView, SelectionChangedEventArgs e)
	{
		collectionView.SelectedItem = null;

		if (e.CurrentSelection.FirstOrDefault() is StoryModel storyModel)
		{
			if (!string.IsNullOrEmpty(storyModel.Url))
			{
				await NavigateToNewsDetailPage(storyModel);
			}
			else
			{
				await DisplayAlertAsync("Invalid Article", "ASK HN articles have no url", "OK");
			}
		}
	}

	async void HandlePullToRefreshFailed(object? sender, string message) =>
		await dispatcher.DispatchAsync(() => DisplayAlertAsync("Refresh Failed", message, "OK"));

	bool TryRefreshCollectionView()
	{
		if (!refreshView.IsRefreshing)
		{
			refreshView.IsRefreshing = true;
			return true;
		}

		return false;
	}

	void HandleNumberOfTopStoriesToFetchChanged(object? sender, int e) => TryRefreshCollectionView();

	Task NavigateToSettingsPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<SettingsPage, SettingsViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToAnyControlPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<AnyControlPage, AnyControlViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToLayoutsPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<LayoutsPage, LayoutsViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToSubmitStoryPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<SubmitStoryPage, SubmitStoryViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToNewsDetailPage(StoryModel storyModel) => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<NewsDetailPage, NewsDetailViewModel>();

		// Shell passes these parameters to NewsDetailViewModel.ApplyQueryAttributes
		var parameters = new Dictionary<string, object>
		{
			{ nameof(NewsDetailViewModel.Uri), storyModel.Url },
			{ nameof(NewsDetailViewModel.Title), storyModel.Title },
			{ nameof(NewsDetailViewModel.ScoreDescription), storyModel.Description}
		};

		return Shell.Current.GoToAsync(route, parameters);
	});
}