using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Pages that fill their views in OnAppearing
partial class RebuildOnHotReloadTests
{
	static readonly string[] everyStep = [disappearing, build, appearing];

	const string disappearing = "OnDisappearing";
	const string build = "Build";
	const string appearing = "OnAppearing";

	[Test]
	public void PageOnScreen_RunsOnDisappearing_ThenTheRebuild_ThenOnAppearing()
	{
		// Arrange
		var page = new StoriesPage();
		OpenWindow(page);
		page.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Steps, Is.EqualTo(everyStep));
			Assert.That(page.TextOnScreen, Is.EqualTo(StoriesPage.LoadedText));
		});
	}

	// The pages inherit the generated code of their base page, whose attribute has other arguments
	[TestCaseSource(nameof(PagesWithArguments))]
	public void ArgumentsOfTheAttribute_TurnEachMethodOff(StoriesPage page, string[] expectedSteps)
	{
		// Arrange
		OpenWindow(page);
		page.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Steps, Is.EqualTo(expectedSteps));
			// Without OnAppearing, the new label gets the text that it had set on the old one
			Assert.That(page.TextOnScreen, Is.EqualTo(StoriesPage.LoadedText));
		});
	}

	[Test]
	public void PageWhoseOnAppearingUsesNoRebuiltView_OnlyGetsItsUIAgain()
	{
		// Arrange
		var page = new AnalyticsPage();
		OpenWindow(page);
		var (previousContent, previousCount) = (page.Content, page.AppearingCount);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(previousContent));
			Assert.That(page.AppearingCount, Is.EqualTo(previousCount));
		});
	}

	[Test]
	public async Task PageBelowAnotherPage_RunsOnAppearingOnlyWhenItIsShownAgain()
	{
		// Arrange
		var (lowerPage, topPage) = (new StoriesPage(), new StoriesPage());
		var navigationPage = new NavigationPage(lowerPage);
		OpenWindow(navigationPage);
		await navigationPage.Navigation.PushAsync(topPage, false);
		lowerPage.Steps.Clear();
		topPage.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(lowerPage.Steps, Is.EqualTo(new[] { build }));
			Assert.That(topPage.Steps, Is.EqualTo(everyStep));
		});

		// Act
		await navigationPage.Navigation.PopAsync(false);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(lowerPage.Steps, Is.EqualTo(new[] { build, appearing }));
			Assert.That(lowerPage.TextOnScreen, Is.EqualTo(StoriesPage.LoadedText));
		});
	}

	[Test]
	public void TabThatIsNotSelected_RunsNeitherMethod()
	{
		// Arrange
		var (selectedTab, otherTab) = (new StoriesPage(), new StoriesPage());
		var tabbedPage = new TabbedPage { Children = { new NavigationPage(otherTab), new NavigationPage(selectedTab) } };
		tabbedPage.CurrentPage = tabbedPage.Children[1];
		OpenWindow(tabbedPage);
		selectedTab.Steps.Clear();
		otherTab.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(selectedTab.Steps, Is.EqualTo(everyStep));
			Assert.That(otherTab.Steps, Is.EqualTo(new[] { build }));
		});
	}

	[Test]
	public async Task PageUnderAModalPage_RunsNeitherMethod()
	{
		// Arrange
		var (pageBelow, lowerModalPage, topModalPage) = (new StoriesPage(), new StoriesPage(), new StoriesPage());
		var window = OpenWindow(pageBelow);
		await window.Navigation.PushModalAsync(lowerModalPage, false);
		await window.Navigation.PushModalAsync(new NavigationPage(topModalPage), false);
		pageBelow.Steps.Clear();
		lowerModalPage.Steps.Clear();
		topModalPage.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(pageBelow.Steps, Is.EqualTo(new[] { build }), "page of the window");
			Assert.That(lowerModalPage.Steps, Is.EqualTo(new[] { build }), "lower modal page");
			Assert.That(topModalPage.Steps, Is.EqualTo(everyStep), "top modal page");
		});
	}

	[Test]
	public async Task ShellPageThatIsNotCurrent_RunsNeitherMethod()
	{
		// Arrange
		var (otherTabPage, pageBelow, currentPage) = (new StoriesPage(), new StoriesPage(), new StoriesPage());
		var otherTab = new ShellContent { ContentTemplate = new DataTemplate(() => otherTabPage) };
		var currentTab = new ShellContent { ContentTemplate = new DataTemplate(() => pageBelow) };
		var shell = new Shell { Items = { new TabBar { Items = { otherTab, currentTab } } } };
		OpenWindow(shell);
		ShowTab(shell, otherTab);
		ShowTab(shell, currentTab);
		await shell.Navigation.PushAsync(currentPage, false);
		otherTabPage.Steps.Clear();
		pageBelow.Steps.Clear();
		currentPage.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(currentPage.Steps, Is.EqualTo(everyStep), "current page");
			Assert.That(pageBelow.Steps, Is.EqualTo(new[] { build }), "page under the current page");
			Assert.That(otherTabPage.Steps, Is.EqualTo(new[] { build }), "page of the other tab");
		});
	}

	// .NET MAUI runs the OnAppearing of both when the FlyoutPage appears, and not again when the flyout opens
	[Test]
	public void ClosedFlyoutAndDetailOfAFlyoutPage_RunBothMethods()
	{
		// Arrange
		var (flyout, detail) = (new StoriesPage { Title = "Menu" }, new StoriesPage());
		OpenWindow(new FlyoutPage { Flyout = flyout, Detail = new NavigationPage(detail), IsPresented = false });
		flyout.Steps.Clear();
		detail.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(flyout.Steps, Is.EqualTo(everyStep), "flyout");
			Assert.That(detail.Steps, Is.EqualTo(everyStep), "detail");
		});
	}

	[Test]
	public void PagesInTwoWindows_RunBothMethods()
	{
		// Arrange
		var (firstPage, secondPage) = (new StoriesPage(), new StoriesPage());
		OpenWindow(firstPage);
		OpenWindow(secondPage);
		firstPage.Steps.Clear();
		secondPage.Steps.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstPage.Steps, Is.EqualTo(everyStep), "first window");
			Assert.That(secondPage.Steps, Is.EqualTo(everyStep), "second window");
		});
	}

	[Test]
	public void ViewThatOnlyOnAppearingAddsToTheContent_IsOnScreenOnceAndNewAfterTwoEdits()
	{
		// Arrange
		var page = new PageThatAddsItsFooterWhenItAppears();
		OpenWindow(page);
		var firstFooter = page.Footer;

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Footer, Is.Not.SameAs(firstFooter));
			Assert.That(((VerticalStackLayout)page.Content).Children, Has.Count.EqualTo(2).And.Exactly(1).SameAs(page.Footer));
			Assert.That(firstFooter.Parent, Is.Not.SameAs(page.Content));
		});
	}

	[Test]
	public void OnDisappearingThatRemovesTheContent_RunsBeforeThePageGetsItsContentAgain()
	{
		// Arrange
		var page = new StoriesPage();
		OpenWindow(page);
		page.RunInOnDisappearing = () => page.Content = null;

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.TextOnScreen, Is.EqualTo(StoriesPage.LoadedText));
	}

	[Test]
	public void OnDisappearingThatThrows_IsLogged_AndThePageIsStillRebuiltAndFilled()
	{
		// Arrange
		const string exceptionMessage = "OnDisappearing failed";
		var page = new StoriesPage();
		OpenWindow(page);
		page.Steps.Clear();
		page.RunInOnDisappearing = static () => throw new InvalidOperationException(exceptionMessage);
		using var log = new RecordingTraceListener();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Steps, Is.EqualTo(everyStep));
			Assert.That(page.TextOnScreen, Is.EqualTo(StoriesPage.LoadedText));
			Assert.That(log.Text, Does.Contain($"{typeof(StoriesPage)} threw an exception after a Hot Reload"));
			Assert.That(log.Text, Does.Contain(exceptionMessage));
		});
	}

	[Test]
	public async Task AsyncOnAppearing_FillsTheNewViewAfterItsAwait_AndTheOldDataStaysUntilThen()
	{
		// Arrange
		var page = new AsyncStoriesPage();
		OpenWindow(page);
		page.LoadStories("old");
		await page.StoriesShownTask;

		// Act
		ApplyHotReload();
		var textBeforeTheData = ((Label)page.Content).Text;
		page.LoadStories("new");
		await page.StoriesShownTask;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(textBeforeTheData, Is.EqualTo("old"));
			Assert.That(((Label)page.Content).Text, Is.EqualTo("new"));
		});
	}

	// The base page's own OnAppearing uses none of its views, so its generated code doesn't know that this page fills them
	[Test]
	public void DerivedPageThatFillsTheContentOfItsBasePage_RunsBothMethods()
	{
		// Arrange
		var page = new DerivedPageThatFillsTheContent();
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(((Label)page.Content).Text, Is.EqualTo("base, filled in OnAppearing"));
	}

	[Test]
	public async Task PagePushedAgainInANavigationPage_IsRebuilt_AndDotNetMauiRunsItsOnAppearingOnce()
	{
		// Arrange
		var navigationPage = new NavigationPage(new ContentPage());
		OpenWindow(navigationPage);
		var page = new StoriesPage();
		await navigationPage.Navigation.PushAsync(page, false);
		ApplyHotReload();
		await navigationPage.Navigation.PopAsync(false);
		ApplyHotReload();
		page.Steps.Clear();

		// Act
		await navigationPage.Navigation.PushAsync(page, false);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Steps, Is.EqualTo(new[] { build, appearing }));
			Assert.That(page.TextOnScreen, Is.EqualTo(StoriesPage.LoadedText));
		});
	}

	// In a Shell, .NET MAUI runs OnAppearing before it raises DescendantAdded, so OnAppearing fills the old view first
	[Test]
	public async Task PagePushedAgainInAShell_RunsBothMethodsAroundTheRebuild()
	{
		// Arrange
		var shell = new Shell { Items = { new ContentPage() } };
		OpenWindow(shell);
		var page = new StoriesPage();
		await shell.Navigation.PushAsync(page, false);
		ApplyHotReload();
		await shell.Navigation.PopAsync(false);
		ApplyHotReload();
		page.Steps.Clear();

		// Act
		await shell.Navigation.PushAsync(page, false);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Steps, Is.EqualTo(new[] { appearing, disappearing, build, appearing }));
			Assert.That(page.TextOnScreen, Is.EqualTo(StoriesPage.LoadedText));
		});
	}

	// GitTrends' splash screen subscribes in OnAppearing, and only its handler unsubscribes
	[Test]
	public void PageThatOpensTheNextPageAfterAnEvent_OpensItOnceAfterTwoEdits()
	{
		// Arrange
		var initializer = new AppInitializer();
		var page = new SplashScreenPage(initializer);
		OpenWindow(page);
		var previousContent = page.Content;

		// Act
		ApplyHotReload();
		ApplyHotReload();
		initializer.Complete();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(previousContent));
			Assert.That(page.CountOfOpenedPages, Is.EqualTo(1));
		});
	}

	// OnDisappearing cancels the loop that scrolls the text, and nothing replaces its CancellationTokenSource
	[Test]
	public void PageThatScrollsUntilItsTokenIsCancelled_ScrollsItsNewViewAfterTwoEdits()
	{
		// Arrange
		var page = new ScrollingPage();
		OpenWindow(page);

		// Act
		ApplyHotReload();
		ApplyHotReload();
		page.ScrollOnce();

		// Assert
		Assert.That(((Label)page.Content).TranslationY, Is.EqualTo(1));
	}

	static IEnumerable<TestCaseData> PagesWithArguments()
	{
		yield return new TestCaseData(new PageWithoutOnDisappearing(), new[] { build, appearing }).SetArgDisplayNames("Without OnDisappearing");
		yield return new TestCaseData(new PageWithoutOnAppearing(), new[] { disappearing, build }).SetArgDisplayNames("Without OnAppearing");
		yield return new TestCaseData(new PageWithoutBoth(), new[] { build }).SetArgDisplayNames("Without both");
	}

	[RebuildOnHotReload]
	public partial class StoriesPage : ContentPage
	{
		public const string LoadedText = "Stories";

		Label? storiesLabel;

		public StoriesPage() => Build();

		public Action RunInOnDisappearing { get; set; } = static () => { };

		public List<string> Steps { get; } = [];

		public string? TextOnScreen => (Content as Label)?.Text;

		protected override void OnAppearing()
		{
			base.OnAppearing();

			Steps.Add(appearing);
			storiesLabel?.Text = LoadedText;
		}

		protected override void OnDisappearing()
		{
			base.OnDisappearing();

			Steps.Add(disappearing);
			RunInOnDisappearing();
		}

		void Build()
		{
			Steps.Add(build);
			Content = storiesLabel = new Label();
		}
	}

	[RebuildOnHotReload(shouldRunOnDisappearing: false)]
	sealed class PageWithoutOnDisappearing : StoriesPage;

	[RebuildOnHotReload]
	sealed partial class PageThatAddsItsFooterWhenItAppears : ContentPage
	{
		public PageThatAddsItsFooterWhenItAppears()
		{
			Content = new VerticalStackLayout { new Label() };
			Footer = new Label { Text = "Footer" };
		}

		public Label Footer { get; private set; }

		protected override void OnAppearing()
		{
			base.OnAppearing();

			if (Content is VerticalStackLayout layout && !layout.Contains(Footer))
			{
				layout.Add(Footer);
			}
		}
	}

	[RebuildOnHotReload(shouldRunOnAppearing: false)]
	sealed class PageWithoutOnAppearing : StoriesPage;

	[RebuildOnHotReload(false, false)]
	sealed class PageWithoutBoth : StoriesPage;

	[RebuildOnHotReload]
	sealed partial class AnalyticsPage : ContentPage
	{
		public AnalyticsPage() => Content = new Label();

		public int AppearingCount { get; private set; }

		protected override void OnAppearing()
		{
			base.OnAppearing();
			AppearingCount++;
		}
	}

	[RebuildOnHotReload]
	sealed partial class AsyncStoriesPage : ContentPage
	{
		readonly Label storiesLabel = new();

		TaskCompletionSource<string> storiesSource = new();
		TaskCompletionSource storiesShownSource = new();

		public AsyncStoriesPage() => Content = storiesLabel;

		public Task StoriesShownTask => storiesShownSource.Task;

		public void LoadStories(string stories) => storiesSource.SetResult(stories);

		protected override async void OnAppearing()
		{
			base.OnAppearing();

			storiesSource = new();
			storiesShownSource = new();
			storiesLabel.Text = await storiesSource.Task;
			storiesShownSource.SetResult();
		}
	}

	sealed class AppInitializer
	{
		public event EventHandler? Completed;

		public void Complete() => Completed?.Invoke(this, EventArgs.Empty);
	}

	[RebuildOnHotReload]
	sealed partial class SplashScreenPage : ContentPage
	{
		readonly AppInitializer initializer;
		readonly Label loadingLabel;

		public SplashScreenPage(AppInitializer initializer)
		{
			this.initializer = initializer;
			Content = new Label().Assign(out loadingLabel);
		}

		public int CountOfOpenedPages { get; private set; }

		protected override void OnAppearing()
		{
			base.OnAppearing();

			loadingLabel.Text = "Loading";
			initializer.Completed += HandleCompleted;
		}

		void HandleCompleted(object? sender, EventArgs e)
		{
			initializer.Completed -= HandleCompleted;
			CountOfOpenedPages++;
		}
	}

	[RebuildOnHotReload]
	sealed partial class ScrollingPage : ContentPage
	{
		readonly Label scrollingLabel;

		CancellationTokenSource? scrollingTokenSource;

		public ScrollingPage() => Content = new Label().Assign(out scrollingLabel);

		public Action ScrollOnce { get; private set; } = static () => { };

		protected override void OnAppearing()
		{
			base.OnAppearing();

			scrollingTokenSource ??= new();
			var token = scrollingTokenSource.Token;
			ScrollOnce = () => scrollingLabel.TranslationY += token.IsCancellationRequested ? 0 : 1;
		}

		protected override void OnDisappearing()
		{
			base.OnDisappearing();

			scrollingTokenSource?.Cancel();
		}
	}

	[RebuildOnHotReload]
	sealed partial class DerivedPageThatFillsTheContent : BaseRebuildablePage
	{
		protected override void OnAppearing()
		{
			base.OnAppearing();
			((Label)Content).Text += ", filled in OnAppearing";
		}
	}
}