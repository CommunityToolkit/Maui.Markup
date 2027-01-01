using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class NewsPage : BaseContentPage<NewsViewModel>
{
	readonly IDispatcher dispatcher;
	readonly RefreshView refreshView;
	readonly IServiceProvider services;

	public NewsPage(IDispatcher dispatcher,
					IServiceProvider services,
					NewsViewModel newsViewModel) : base(newsViewModel, "Top Stories")
	{
		this.dispatcher = dispatcher;
		this.services = services;

		BindingContext.PullToRefreshFailed += HandlePullToRefreshFailed;
		SettingsService.NumberOfTopStoriesToFetchChanged += HandleNumberOfTopStoriesToFetchChanged;

		this.ToolbarItems(
			new ToolbarItem().Text("Settings").Command(new AsyncRelayCommand(NavigateToSettingsPage)).AutomationId("Settings"),
			new ToolbarItem().Text("Any Control").Command(new AsyncRelayCommand(NavigateToAnyControlPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Layouts").Command(new AsyncRelayCommand(NavigateToLayoutsPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Inputs").Command(new AsyncRelayCommand(NavigateToInputsPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Buttons").Command(new AsyncRelayCommand(NavigateToButtonsPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Images").Command(new AsyncRelayCommand(NavigateToImagesPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Toggles and Ranges").Command(new AsyncRelayCommand(NavigateToTogglesAndRangesPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Shapes").Command(new AsyncRelayCommand(NavigateToShapesPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Pickers").Command(new AsyncRelayCommand(NavigateToPickersPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Desktop").Command(new AsyncRelayCommand(NavigateToDesktopPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Web Views").Command(new AsyncRelayCommand(NavigateToWebViewsPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Submit").Command(new AsyncRelayCommand(NavigateToSubmitStoryPage)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Story Feed").Command(new AsyncRelayCommand(NavigateToPage<StoryFeedPage, StoryFeedViewModel>)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Chat").Command(new AsyncRelayCommand(NavigateToPage<ChatPage, ChatViewModel>)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Onboarding").Command(new AsyncRelayCommand(NavigateToPage<OnboardingPage, OnboardingViewModel>)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Text").Command(new AsyncRelayCommand(NavigateToPage<TextPage, TextViewModel>)).Order(ToolbarItemOrder.Secondary),
			new ToolbarItem().Text("Pages").Command(new RelayCommand(ShowPagesSample)).Order(ToolbarItemOrder.Secondary));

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
					.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark),

				new RefreshView()
					.Row(Row.Stories).Column(0)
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
					.Assign(out refreshView));
	}

	enum Row { Header, Stories }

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

	void ShowPagesSample() => Window?.Page = services.GetRequiredService<PagesSampleFlyoutPage>();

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

	Task NavigateToDesktopPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<DesktopPage, DesktopViewModel>();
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

	Task NavigateToWebViewsPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<WebViewsPage, WebViewsViewModel>();
		return Shell.Current.GoToAsync(route);
	});

	Task NavigateToInputsPage() => dispatcher.DispatchAsync(() =>
	{
		var route = AppShell.GetRoute<InputsPage, InputsViewModel>();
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