namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class NewsPage : BaseContentPage<NewsViewModel>
{
	readonly IDispatcher dispatcher;
	readonly RefreshView refreshView;

	public NewsPage(IDispatcher dispatcher,
					NewsViewModel newsViewModel) : base(newsViewModel, "Top Stories")
	{
		this.dispatcher = dispatcher;

		BindingContext.PullToRefreshFailed += HandlePullToRefreshFailed;
		SettingsService.NumberOfTopStoriesToFetchChanged += HandleNumberOfTopStoriesToFetchChanged;

		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToSettingsPage) }.Text("Settings").AutomationId("Settings"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToAnyControlPage), Order = ToolbarItemOrder.Secondary }.Text("Any Control"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToLayoutsPage), Order = ToolbarItemOrder.Secondary }.Text("Layouts"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToButtonsPage), Order = ToolbarItemOrder.Secondary }.Text("Buttons"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToImagesPage), Order = ToolbarItemOrder.Secondary }.Text("Images"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToTogglesAndRangesPage), Order = ToolbarItemOrder.Secondary }.Text("Toggles and Ranges"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToShapesPage), Order = ToolbarItemOrder.Secondary }.Text("Shapes"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToPickersPage), Order = ToolbarItemOrder.Secondary }.Text("Pickers"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToSubmitStoryPage), Order = ToolbarItemOrder.Secondary }.Text("Submit"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToPage<StoryFeedPage, StoryFeedViewModel>), Order = ToolbarItemOrder.Secondary }.Text("Story Feed"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToPage<ChatPage, ChatViewModel>), Order = ToolbarItemOrder.Secondary }.Text("Chat"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToPage<OnboardingPage, OnboardingViewModel>), Order = ToolbarItemOrder.Secondary }.Text("Onboarding"));
		ToolbarItems.Add(new ToolbarItem { Command = new AsyncRelayCommand(NavigateToPage<TextPage, TextViewModel>), Order = ToolbarItemOrder.Secondary }.Text("Text"));

		Content = new RefreshView()
			.Content(new CollectionView()
				.SelectionMode(SelectionMode.Single)
				.BackgroundColor(Colors.Transparent)
				.ItemTemplate(new StoryDataTemplate())
				.OnSelectionChanged(HandleSelectionChanged)
				.Bind(CollectionView.ItemsSourceProperty, static (NewsViewModel vm) => vm.TopStoryCollection)
				.AutomationId("NewsCollectionView"))
			.BindTwoWay(RefreshView.IsRefreshingProperty, static (NewsViewModel vm) => vm.IsListRefreshing)
			.BindCommand(static (NewsViewModel vm) => vm.PullToRefreshCommand, mode: BindingMode.OneTime)
			.AppThemeBinding(RefreshView.RefreshColorProperty, Colors.Black, Colors.LightGray)
			.Assign(out refreshView);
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

	Task NavigateToButtonsPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<ButtonsPage, ButtonsViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToImagesPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<ImagesPage, ImagesViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToTogglesAndRangesPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<TogglesAndRangesPage, TogglesAndRangesViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToShapesPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<ShapesPage, ShapesViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToPickersPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<PickersPage, PickersViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToSubmitStoryPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<SubmitStoryPage, SubmitStoryViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToPage<TPage, TViewModel>() where TPage : BaseContentPage<TViewModel> where TViewModel : BaseViewModel
		=> dispatcher.DispatchAsync(() => Shell.Current.GoToAsync(AppShell.GetRoute<TPage, TViewModel>()));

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