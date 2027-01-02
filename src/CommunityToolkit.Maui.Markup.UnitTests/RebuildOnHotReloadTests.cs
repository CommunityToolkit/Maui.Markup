using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
partial class RebuildOnHotReloadTests : BaseTestFixture
{
	Application? fixtureApplication;
	IPlatformApplication? previousPlatformApplication;

	[SetUp]
	public override void Setup()
	{
		previousPlatformApplication = IPlatformApplication.Current;
		base.Setup();
		fixtureApplication = Application.Current;
	}

	[TearDown]
	public override void TearDown()
	{
		Application.Current = fixtureApplication;
		IPlatformApplication.Current = previousPlatformApplication;

		base.TearDown();
	}

	[Test]
	public async Task EveryPageAndViewInAWindow_IsRebuiltOnceForEachEdit()
	{
		// Arrange
		var view = new RebuildableView();
		var titleBarView = new RebuildableView();
		var rootPage = new RebuildablePage { Content = new VerticalStackLayout { Children = { view } } };
		var pushedPage = new RebuildablePage();
		var modalPage = new RebuildablePage();
		var navigationPage = new NavigationPage(rootPage);
		var window = OpenWindow(navigationPage);
		window.TitleBar = new TitleBar { Content = titleBarView };
		await navigationPage.Navigation.PushAsync(pushedPage, false);
		await window.Navigation.PushModalAsync(modalPage, false);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(rootPage.BuildCount, Is.EqualTo(1), "root page");
			Assert.That(view.BuildCount, Is.EqualTo(1), "nested view");
			Assert.That(titleBarView.BuildCount, Is.EqualTo(1), "title bar view");
			Assert.That(pushedPage.BuildCount, Is.EqualTo(1), "pushed page");
			Assert.That(modalPage.BuildCount, Is.EqualTo(1), "modal page");
		});

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(rootPage.BuildCount, Is.EqualTo(2), "root page");
			Assert.That(view.BuildCount, Is.EqualTo(2), "nested view");
			Assert.That(titleBarView.BuildCount, Is.EqualTo(2), "title bar view");
			Assert.That(pushedPage.BuildCount, Is.EqualTo(2), "pushed page");
			Assert.That(modalPage.BuildCount, Is.EqualTo(2), "modal page");
		});
	}

	[TestCase(true)]
	[TestCase(false)]
	public void ChildThatBuildReplaces_IsNotRebuilt_AndItsReplacementIsNotBuiltAgain(bool hasControlTemplate)
	{
		// Arrange
		var oldChild = new RebuildableView();
		var newChild = new RebuildableView();
		var page = new RebuildablePage { ControlTemplate = hasControlTemplate ? new ControlTemplate(static () => new Grid { new ContentPresenter() }) : null, Content = oldChild };
		page.AssignContent = () => page.Content = newChild;
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(oldChild.BuildCount, Is.Zero, "old child");
			Assert.That(newChild.BuildCount, Is.Zero, "new child");
		});
	}

	// Otherwise an edit gets slow on a page with a list of marked cards
	[Test]
	public void EachRebuild_ReadsOnlyItsOwnViews()
	{
		// Arrange
		var layout = new ReadCountingLayout();
		var cards = Enumerable.Range(0, 20).Select(static _ => new RebuildableView()).ToList();
		cards.ForEach(layout.Add);
		OpenWindow(new ContentPage { Content = layout });
		layout.ReadCount = 0;

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(cards, Has.All.Property(nameof(RebuildableView.BuildCount)).EqualTo(1));
			Assert.That(layout.ReadCount, Is.EqualTo(1));
		});
	}

	[Test]
	public void ChildThatBuildUsesAgain_IsRebuiltOnce()
	{
		// Arrange
		var child = new RebuildableView();
		var page = new RebuildablePage { Content = new Grid { Children = { child } } };
		page.AssignContent = () =>
		{
			((Grid)page.Content).Children.Clear();
			page.Content = new Grid { Children = { child } };
		};
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(child.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void PageThatWasClosedDuringTheEdit_IsRebuiltBeforeItAppearsAgain()
	{
		// Arrange
		var buildCountWhenAppearing = 0;
		var page = new RebuildablePage();
		page.Appearing += (_, _) => buildCountWhenAppearing = page.BuildCount;
		var window = OpenWindow(new ContentPage());
		window.Page = page;
		ApplyHotReload();
		window.Page = new ContentPage();
		ApplyHotReload();
		var buildCountWhileClosed = page.BuildCount;

		// Act
		window.Page = page;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountWhileClosed, Is.EqualTo(1));
			Assert.That(page.BuildCount, Is.EqualTo(2));
			Assert.That(buildCountWhenAppearing, Is.EqualTo(2));
		});
	}

	[Test]
	public async Task PagePushedAgainInANavigationPage_IsRebuiltBeforeItAppears()
	{
		// Arrange
		var navigationPage = new NavigationPage(new ContentPage());
		OpenWindow(navigationPage);
		((IPageController)navigationPage).SendAppearing();
		var page = new RebuildablePage();
		await navigationPage.Navigation.PushAsync(page, false);
		ApplyHotReload();
		await navigationPage.Navigation.PopAsync(false);
		ApplyHotReload();
		var buildCountsWhenAppearing = RecordBuildCountWhenAppearing(page);

		// Act
		await navigationPage.Navigation.PushAsync(page, false);

		// Assert
		Assert.That(buildCountsWhenAppearing, Is.EqualTo(new[] { 2 }));
	}

	[Test]
	public async Task ModalPagePushedAgain_IsRebuiltBeforeItAppears()
	{
		// Arrange
		var window = OpenWindow(new ContentPage());
		var page = new RebuildablePage();
		await window.Navigation.PushModalAsync(page, false);
		ApplyHotReload();
		await window.Navigation.PopModalAsync(false);
		ApplyHotReload();
		var buildCountsWhenAppearing = RecordBuildCountWhenAppearing(page);

		// Act
		await window.Navigation.PushModalAsync(page, false);

		// Assert
		Assert.That(buildCountsWhenAppearing, Is.EqualTo(new[] { 2 }));
	}

	[Test]
	public async Task PageThatWasClosedBeforeTheFirstEdit_IsRebuiltWhenItOpensAgain()
	{
		// Arrange
		var navigationPage = new NavigationPage(new ContentPage());
		OpenWindow(navigationPage);
		var page = new RebuildablePage();
		await navigationPage.Navigation.PushAsync(page, false);
		GiveSize(page);
		await navigationPage.Navigation.PopAsync(false);
		ApplyHotReload();
		var buildCountWhileClosed = page.BuildCount;

		// Act
		await navigationPage.Navigation.PushAsync(page, false);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountWhileClosed, Is.Zero);
			Assert.That(page.BuildCount, Is.EqualTo(1));
		});
	}

	// An app gets many edits in one session, so each closed page that Markup keeps would stay in memory until the app stops
	[Test]
	public async Task PageThatWasClosedAfterAnEdit_IsCollected()
	{
		// Arrange
		var navigationPage = new NavigationPage(new ContentPage());
		OpenWindow(navigationPage);
		var page = await RebuildAndClosePage(navigationPage);

		// Act
		ApplyHotReload();
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		// Assert
		Assert.That(page.IsAlive, Is.False);
		GC.KeepAlive(navigationPage);

		// In a method of its own, so that no local of the test keeps the page
		[MethodImpl(MethodImplOptions.NoInlining)]
		static async Task<WeakReference> RebuildAndClosePage(NavigationPage navigationPage)
		{
			var page = new RebuildablePage();
			await navigationPage.Navigation.PushAsync(page, false);
			ApplyHotReload();
			await navigationPage.Navigation.PopAsync(false);

			return new(page);
		}
	}

	// Shell raises Appearing as soon as the page has a parent, which is before .NET MAUI raises DescendantAdded
	[Test]
	public async Task PagePushedAgainInAShell_IsRebuiltRightAfterItAppears()
	{
		// Arrange
		var shell = new Shell { Items = { new ContentPage() } };
		OpenWindow(shell);
		var page = new RebuildablePage();
		await shell.Navigation.PushAsync(page, false);
		ApplyHotReload();
		await shell.Navigation.PopAsync(false);
		ApplyHotReload();
		var buildCountsWhenAppearing = RecordBuildCountWhenAppearing(page);

		// Act
		await shell.Navigation.PushAsync(page, false);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountsWhenAppearing, Is.EqualTo(new[] { 1 }));
			Assert.That(page.BuildCount, Is.EqualTo(2));
		});
	}

	// Android and Windows remove a pooled cell from the logical tree and add it back to reuse it
	[Test]
	public void PooledCellThatWasVisibleDuringAnEarlierEdit_IsRebuiltWhenItIsUsedAgain()
	{
		// Arrange
		var list = new CollectionView();
		OpenWindow(new ContentPage { Content = list });
		var cell = new RebuildableView();
		list.AddLogicalChild(cell);
		ApplyHotReload();
		list.RemoveLogicalChild(cell);
		ApplyHotReload();
		var buildCountWhilePooled = cell.BuildCount;

		// Act
		list.AddLogicalChild(cell);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountWhilePooled, Is.EqualTo(1));
			Assert.That(cell.BuildCount, Is.EqualTo(2));
		});
	}

	[Test]
	public void CellThatWasPooledBeforeTheFirstEdit_IsRebuiltWhenItIsUsedAgain()
	{
		// Arrange
		var list = new CollectionView();
		OpenWindow(new ContentPage { Content = list });
		var visibleCell = new RebuildableView();
		var pooledCell = new RebuildableView();
		list.AddLogicalChild(visibleCell);
		list.AddLogicalChild(pooledCell);
		GiveSize(visibleCell);
		GiveSize(pooledCell);
		list.RemoveLogicalChild(pooledCell);
		ApplyHotReload();

		// Act
		list.AddLogicalChild(pooledCell);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(visibleCell.BuildCount, Is.EqualTo(1), "visible cell");
			Assert.That(pooledCell.BuildCount, Is.EqualTo(1), "pooled cell");
		});
	}

	[Test]
	public void PageCreatedAfterTheEdit_IsNotRebuiltUntilTheNextEdit_AlsoNotWhenItOpensAgain()
	{
		// Arrange
		var window = OpenWindow(new ContentPage());
		ApplyHotReload();
		var page = new RebuildablePage();

		// Act
		window.Page = page;
		GiveSize(page);
		window.Page = new ContentPage();
		window.Page = page;

		// Assert
		Assert.That(page.BuildCount, Is.Zero);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void ViewThatBuildCreates_IsNotBuiltAgain_WhenItsPageOpensAgain()
	{
		// Arrange
		var newView = new RebuildableView();
		var page = new RebuildablePage();
		page.AssignContent = () => page.Content = newView;
		var window = OpenWindow(page);
		ApplyHotReload();
		GiveSize(newView);
		window.Page = new ContentPage();

		// Act
		window.Page = page;

		// Assert
		Assert.That(newView.BuildCount, Is.Zero);
	}

	[Test]
	public async Task ShellPages_CurrentPushedAndOpenedTabs_AreRebuilt_AndATabNeverOpenedIsNotCreated()
	{
		// Arrange
		var firstTabPage = new RebuildablePage();
		var secondTabPage = new RebuildablePage();
		var pushedPage = new RebuildablePage();
		var neverOpenedPageCreationCount = 0;
		var firstTab = new ShellContent { ContentTemplate = new DataTemplate(() => firstTabPage) };
		var secondTab = new ShellContent { ContentTemplate = new DataTemplate(() => secondTabPage) };
		var neverOpenedTab = new ShellContent
		{
			ContentTemplate = new DataTemplate(() =>
			{
				neverOpenedPageCreationCount++;
				return new RebuildablePage();
			})
		};
		var shell = new Shell { Items = { new TabBar { Items = { firstTab, secondTab, neverOpenedTab } } } };
		OpenWindow(shell);
		ShowTab(shell, firstTab);
		ShowTab(shell, secondTab);
		await shell.Navigation.PushAsync(pushedPage, false);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(pushedPage.BuildCount, Is.EqualTo(1), "pushed page");
			Assert.That(secondTabPage.BuildCount, Is.EqualTo(1), "page under the pushed page");
			Assert.That(firstTabPage.BuildCount, Is.EqualTo(1), "opened other tab");
			Assert.That(neverOpenedPageCreationCount, Is.Zero, "tab never opened");
		});
	}

	[Test]
	public void EveryTabOfATabbedPage_IsRebuilt()
	{
		// Arrange
		var currentTab = new RebuildablePage();
		var otherTab = new RebuildablePage();
		OpenWindow(new TabbedPage { Children = { currentTab, otherTab } });

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(currentTab.BuildCount, Is.EqualTo(1), "current tab");
			Assert.That(otherTab.BuildCount, Is.EqualTo(1), "other tab");
		});
	}

	[Test]
	public void BothPagesOfAFlyoutPage_AreRebuilt()
	{
		// Arrange
		var flyout = new RebuildablePage { Title = "Menu" };
		var detail = new RebuildablePage();
		OpenWindow(new FlyoutPage { Flyout = flyout, Detail = detail });

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(flyout.BuildCount, Is.EqualTo(1), "flyout");
			Assert.That(detail.BuildCount, Is.EqualTo(1), "detail");
		});
	}

	[Test]
	public void PagesInTwoWindows_AreRebuilt()
	{
		// Arrange
		var firstPage = new RebuildablePage();
		var secondPage = new RebuildablePage();
		OpenWindow(firstPage);
		OpenWindow(secondPage);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstPage.BuildCount, Is.EqualTo(1), "first window");
			Assert.That(secondPage.BuildCount, Is.EqualTo(1), "second window");
		});
	}

	[Test]
	public void PageWithoutTheAttribute_KeepsItsContent_WhileItsViewIsRebuilt()
	{
		// Arrange
		var view = new RebuildableView();
		var content = new VerticalStackLayout { Children = { view } };
		var page = new ContentPage { Content = content };
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.SameAs(content));
			Assert.That(view.BuildCount, Is.EqualTo(1));
		});
	}

	[Test]
	public void DerivedPageWithoutTheAttribute_KeepsItsUI()
	{
		// Arrange
		var page = new DerivedPageWithoutAttribute();
		var content = page.Content;
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.Content, Is.SameAs(content));
	}

	[Test]
	public void DerivedPageWithTheAttributeAndItsOwnContent_GetsItsOwnContentAgain()
	{
		// Arrange
		var page = new DerivedPageWithContent();
		var content = page.Content;
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(content));
			Assert.That(((Label)page.Content).Text, Is.EqualTo("derived"));
		});
	}

	[Test]
	public void DerivedPageWithTheAttributeAndWithoutContent_GetsTheContentOfItsBasePage()
	{
		// Arrange
		var page = new DerivedPageWithoutContent();
		var content = page.Content;
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(content));
			Assert.That(((Label)page.Content).Text, Is.EqualTo("base"));
		});
	}

	[Test]
	public void ReadonlyFieldThatTheStatementAssigns_HoldsTheViewThatIsOnScreen()
	{
		// Arrange
		var page = new ReadonlyFieldPage("title");
		var firstLabel = page.TitleLabel;
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.TitleLabel, Is.Not.SameAs(firstLabel));
			Assert.That(page.Content, Is.SameAs(page.TitleLabel));
			Assert.That(page.TitleLabel.Text, Is.EqualTo("title"));
		});
	}

	[Test]
	public void GetOnlyPropertiesThatTheUIAssigns_HoldTheViewsThatAreOnScreen()
	{
		// Arrange
		var page = new GetOnlyPropertyPage<string>();
		var (firstHeader, firstFooter) = (page.Header, page.Footer);
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Header, Is.Not.SameAs(firstHeader));
			Assert.That(page.Footer, Is.Not.SameAs(firstFooter));
			Assert.That(page.Content, Is.InstanceOf<VerticalStackLayout>().And.Property(nameof(VerticalStackLayout.Children)).EqualTo(new IView[] { page.Header, page.Footer }));
			Assert.That(page.Buttons, Is.EqualTo(new View[] { page.Header, page.Footer }));
			Assert.That(page.ButtonsOfBasePage, Is.SameAs(page.Buttons));
			Assert.That(page.Hint, Is.EqualTo("hint"));
		});
	}

	[Test]
	public void GetOnlyPropertyOfABasePage_HoldsTheViewThatIsOnScreen()
	{
		// Arrange
		var page = new DerivedPageOfGetOnlyPropertyPage();
		var firstHeader = page.Header;
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Header, Is.Not.SameAs(firstHeader));
			Assert.That(((VerticalStackLayout)page.Content).Children, Has.Some.SameAs(page.Header));
			Assert.That(page.Header.Text, Is.EqualTo("derived"));
		});
	}

	[Test]
	public void EverythingThatBuildsTheUI_RunsAgain_AndTheRestOfTheConstructorDoesNot()
	{
		// Arrange
		var viewModel = new object();
		var page = new OrdinaryPage(viewModel, "News");
		OpenWindow(page);
		var (previousContent, previousStatus) = (page.Content, page.StatusLabel);

		// Act
		ApplyHotReload();
		page.Subtitle = "Today";
		var grid = (Grid)page.Content;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(grid, Is.Not.SameAs(previousContent));
			Assert.That(page.StatusLabel, Is.Not.SameAs(previousStatus));
			Assert.That(grid.Children, Is.EqualTo(new IView[] { page.StatusLabel, page.SubtitleLabel }));
			Assert.That(page.StatusLabel.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(page.StatusLabel.Text, Is.EqualTo("News"));
			Assert.That(page.SubtitleLabel.Text, Is.EqualTo("Today"));
			Assert.That(Grid.GetRow(page.SubtitleLabel), Is.EqualTo(1));
			Assert.That(grid.Scale, Is.EqualTo(0.5));
			Assert.That(page.ToolbarItems, Has.Count.EqualTo(1));
			Assert.That(page.BindingContext, Is.SameAs(viewModel));
		});
	}

	[Test]
	public void ContentMethodAfterOtherMethodsOfThePage_RunsAgain_AndTheOtherMethodsDoNot()
	{
		// Arrange
		var page = new PageWithContentMethod();
		OpenWindow(page);
		var (viewModel, firstStatus) = (page.BindingContext, page.Status);
		page.ShowSaved();

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Status, Is.Not.SameAs(firstStatus));
			Assert.That(page.Content, Is.InstanceOf<VerticalStackLayout>().And.Property(nameof(VerticalStackLayout.Children)).EqualTo(new IView[] { page.Status }));
			Assert.That(page.Status.Text, Is.EqualTo("Saved"));
			Assert.That(page.BindingContext, Is.SameAs(viewModel));
			Assert.That(page.Title, Is.EqualTo("News (saved)"));
			Assert.That(page.ToolbarItems, Has.Count.EqualTo(1));
		});
	}

	[Test]
	public void ContentMethodThatThrows_LeavesTheViewsOnScreen_AndTheNextEditShows()
	{
		// Arrange
		var page = new PageWithContentMethod();
		OpenWindow(page);
		var (content, status) = (page.Content, page.Status);
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(OrdersPage.ExceptionMessage));
			Assert.That(page.Content, Is.SameAs(content));
			Assert.That(page.Status, Is.SameAs(status));
		});

		// Act
		page.ShouldThrow = false;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(content));
			Assert.That(page.Status, Is.Not.SameAs(status).And.Property(nameof(Element.Parent)).SameAs(page.Content));
		});
	}

	[Test]
	public void MethodThatAddsResourcesAndSetsContent_RunsAgain()
	{
		// Arrange
		var page = new PageWithResources();
		OpenWindow(page);
		var previousStyle = page.TitleLabel.Style;

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.TitleLabel.Style, Is.Not.SameAs(previousStyle));
			Assert.That(page.TitleLabel.Style, Is.SameAs(page.Resources["Title"]));
			Assert.That(page.TitleLabel.FontSize, Is.EqualTo(32));
			Assert.That(page.Content, Is.SameAs(page.TitleLabel));
			Assert.That(page.TitleLabel.Scale, Is.EqualTo(2));
		});
	}

	[Test]
	public void MethodThatAddsToThePageAndSetsContent_LeavesOneOfEachAfterTwoEdits()
	{
		// Arrange
		var page = new PageWithToolbar();
		var (firstToolbarItem, firstHelpItem) = (page.ToolbarItems[0], page.ToolbarItems[1]);
		OpenWindow(page);

		// Act
		ApplyHotReload();
		ApplyHotReload();
		page.CountOfTriggers = 0;
		page.Title = "News";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.ToolbarItems.Select(static item => item.Text), Is.EqualTo(new[] { "Refresh", "Help" }));
			Assert.That(page.ToolbarItems, Has.None.SameAs(firstToolbarItem).And.None.SameAs(firstHelpItem));
			Assert.That(page.ToolbarItems, Has.All.Property(nameof(ToolbarItem.Parent)).SameAs(page));
			Assert.That(firstToolbarItem.Parent, Is.Null);
			Assert.That(page.Triggers, Has.Count.EqualTo(1));
			Assert.That(page.CountOfTriggers, Is.EqualTo(1));
			Assert.That(page.Behaviors, Has.Count.EqualTo(1));
			Assert.That(page.CountOfBehaviors, Is.EqualTo(1));
		});
	}

	[Test]
	public void ImplicitStyles_ApplyToTheNewViewsAfterTwoEdits()
	{
		// Arrange
		var page = new PageWithImplicitStyles();
		OpenWindow(page);
		var previousContent = page.Content;

		// Act
		ApplyHotReload();
		ApplyHotReload();
		var layout = (VerticalStackLayout)page.Content;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(layout, Is.Not.SameAs(previousContent));
			Assert.That(((BoxView)layout[0]).HeightRequest, Is.EqualTo(1));
			Assert.That(((Label)layout[1]).FontSize, Is.EqualTo(32));
			Assert.That(page.Resources, Has.Count.EqualTo(2));
		});
	}

	[Test]
	public void ContentPropertyOfTheApp_AddsItsToolbarItemOnceAfterTwoEdits()
	{
		// Arrange
		var page = new PageOfPageWithActionButton();
		OpenWindow(page);

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.That(page.ToolbarItems.Select(static item => item.Text), Is.EqualTo(new[] { "Settings" }));
	}

	[Test]
	public void MenuBarItems_AppearOnceAfterTwoEdits()
	{
		// Arrange
		var page = new PageWithMenus();
		OpenWindow(page);

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.That(page.MenuBarItems.Select(static item => item.Text), Is.EqualTo(new[] { "File", "Help" }));
	}

	[Test]
	public void ViewThatAddsItsGestureWhenItSetsContent_HandlesEachTapOnceAfterTwoEdits()
	{
		// Arrange
		var countOfTaps = 0;
		var card = new TappableCard(() => countOfTaps++);
		var firstContent = card.Content;
		OpenWindow(new ContentPage { Content = card });

		// Act
		ApplyHotReload();
		ApplyHotReload();
		foreach (var gesture in card.GestureRecognizers.OfType<TapGestureRecognizer>())
		{
			gesture.Command?.Execute(null);
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(card.Content, Is.Not.SameAs(firstContent));
			Assert.That(countOfTaps, Is.EqualTo(1));
		});
	}

	[Test]
	public void PageWhoseBasePageAddsToolbarItemsToo_LosesNone()
	{
		// Arrange
		var page = new PageOfPageWithHelp();
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.ToolbarItems.Select(static item => item.Text), Has.Exactly(1).EqualTo("Help").And.Some.EqualTo("Refresh"));
	}

	[TestCase(typeof(PageWithoutAttributeOfPageWithRefresh))]
	[TestCase(typeof(PageWithAttributeOfPageWithRefresh))]
	public void DerivedPageThatAddsToolbarItemsToo_LosesNone(Type type)
	{
		// Arrange
		var page = (ContentPage)(Activator.CreateInstance(type) ?? throw new InvalidOperationException("Every page has a constructor without parameters"));
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.ToolbarItems.Select(static item => item.Text), Has.Exactly(1).EqualTo("Help").And.Exactly(1).EqualTo("About").And.Some.EqualTo("Refresh"));
	}

	[Test]
	public void MethodThatBuildsThePageOnlyOnce_LeavesItsToolbarItems()
	{
		// Arrange
		var page = new PageThatIsBuiltOnce();
		OpenWindow(page);

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.That(page.ToolbarItems.Select(static item => item.Text), Is.EqualTo(new[] { "Refresh" }));
	}

	[Test]
	public void MethodThatBuildsThePageOnlyOnce_LosesNoResource()
	{
		// Arrange
		var page = new PageThatAddsItsTitleStyleOnce();
		OpenWindow(page);
		var (content, titleStyle) = (page.Content, page.Resources["TitleStyle"]);

		// Act
		page.Accent = Colors.Red;
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.SameAs(content));
			Assert.That(page.Resources, Does.Contain(new KeyValuePair<string, object>("TitleStyle", titleStyle)));
			Assert.That(page.Resources["Accent"], Is.EqualTo(Colors.Red));
		});
	}

	// Otherwise the page would hide the edit
	[Test]
	public void ResourceThatTheEditNoLongerAdds_IsGone()
	{
		// Arrange
		var page = new PageWithACompactStyle();
		OpenWindow(page);
		var content = page.Content;

		// Act
		page.IsCompact = false;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(content));
			Assert.That(page.Resources, Is.Empty);
		});
	}

	[Test]
	public void DerivedPageThatChangesTheContentOfItsBasePage_GetsBothAgain()
	{
		// Arrange
		var page = new DerivedPageThatAddsToTheContent();
		OpenWindow(page);
		var previousContent = page.Content;

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(previousContent));
			Assert.That(((Label)page.Content).Text, Is.EqualTo("base and derived"));
		});
	}

	[Test]
	public void EditOfAPageTwoClassesBelowItsBasePage_KeepsTheRowOfThePageInBetweenOnce()
	{
		// Arrange
		var page = new PageThatAddsATotalRow();
		OpenWindow(page);
		var previousContent = page.Content;

		// Act
		ApplyHotReload(typeof(PageThatAddsATotalRow));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(previousContent));
			Assert.That(((VerticalStackLayout)page.Content).Children.OfType<Label>().Select(static label => label.Text), Is.EqualTo(new[] { "status", "total" }));
		});
	}

	[Test]
	public void ViewThatAReturningPageUsesAgain_IsRebuiltOnce()
	{
		// Arrange
		var view = new RebuildableView();
		var page = new RebuildablePage { Content = new Grid { Children = { view } } };
		page.AssignContent = () =>
		{
			((Grid)page.Content).Children.Clear();
			page.Content = new Grid { Children = { view } };
		};
		var window = OpenWindow(page);
		ApplyHotReload();
		window.Page = new ContentPage();
		ApplyHotReload();
		var buildCountWhileClosed = view.BuildCount;

		// Act
		window.Page = page;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountWhileClosed, Is.EqualTo(1));
			Assert.That(view.BuildCount, Is.EqualTo(2));
		});
	}

	[Test]
	public void PageThatIsClosedAndShownAgainWithoutAnEdit_IsNotRebuilt()
	{
		// Arrange
		var page = new RebuildablePage();
		var window = OpenWindow(page);
		ApplyHotReload();
		window.Page = new ContentPage();

		// Act
		window.Page = page;

		// Assert
		Assert.That(page.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void BuildThatThrows_IsLoggedWithItsType_AndTheOthersAreStillRebuilt()
	{
		// Arrange
		var throwingView = new ThrowingView();
		var nextView = new RebuildableView();
		var hotReloadHandler = new RecordingHotReloadHandler();
		Register(hotReloadHandler);
		OpenWindow(new ContentPage { Content = new VerticalStackLayout { Children = { throwingView, nextView } } });
		using var log = new RecordingTraceListener();
		using var console = new RecordingErrorConsole();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain($"{typeof(ThrowingView)} threw an exception after a Hot Reload"));
			Assert.That(console.Text, Does.Contain(ThrowingView.ExceptionMessage));
			Assert.That(nextView.BuildCount, Is.EqualTo(1));
			Assert.That(hotReloadHandler.ReceivedTypes, Has.Count.EqualTo(1));
			Assert.That(log.Text, Does.Contain($"{typeof(ThrowingView)} threw an exception after a Hot Reload"));
			Assert.That(log.Text, Does.Contain(ThrowingView.ExceptionMessage));
		});
	}

	[Test]
	public void OnHotReloadThatThrows_IsLoggedAndDoesNotEscape()
	{
		// Arrange
		const string exceptionMessage = "OnHotReload failed";
		var hotReloadHandler = new RecordingHotReloadHandler { RunDuringReload = static () => throw new InvalidOperationException(exceptionMessage) };
		Register(hotReloadHandler);
		using var log = new RecordingTraceListener();

		// Act & Assert
		Assert.That(() => ApplyHotReload(), Throws.Nothing);
		Assert.Multiple(() =>
		{
			Assert.That(log.Text, Does.Contain($"{typeof(ICommunityToolkitHotReloadHandler)} threw an exception after a Hot Reload"));
			Assert.That(log.Text, Does.Contain(exceptionMessage));
		});
	}

	[Test]
	public void HandlerThatCannotBeCreated_IsLoggedAndDoesNotEscape()
	{
		// Arrange
		const string exceptionMessage = "The handler needs a service that isn't registered";
		var services = new ServiceCollection().AddSingleton<ICommunityToolkitHotReloadHandler>(static _ => throw new InvalidOperationException(exceptionMessage));
		IPlatformApplication.Current = new PlatformApplicationStub(services.BuildServiceProvider());
		using var log = new RecordingTraceListener();

		// Act & Assert
		Assert.That(() => ApplyHotReload(), Throws.Nothing);
		Assert.That(log.Text, Does.Contain(exceptionMessage));
	}

	[Test]
	public void OnHotReload_RunsAfterTheRebuilds_AndGetsTheChangedTypes()
	{
		// Arrange
		var page = new RebuildablePage();
		var buildCountWhenReloading = 0;
		var hotReloadHandler = new RecordingHotReloadHandler { RunDuringReload = () => buildCountWhenReloading = page.BuildCount };
		Register(hotReloadHandler);
		OpenWindow(page);

		// Act
		ApplyHotReload(typeof(RebuildablePage), typeof(RebuildableView));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountWhenReloading, Is.EqualTo(1));
			Assert.That(hotReloadHandler.ReceivedTypes, Has.Count.EqualTo(1));
			Assert.That(hotReloadHandler.ReceivedTypes[0], Is.EqualTo(new[] { typeof(RebuildablePage), typeof(RebuildableView) }));
		});
	}

	[Test]
	public void OnHotReload_GetsAnEmptyList_WhenDotNetPassesNoTypes()
	{
		// Arrange
		var hotReloadHandler = new RecordingHotReloadHandler();
		Register(hotReloadHandler);

		// Act
		ApplyHotReload(null);

		// Assert
		Assert.That(hotReloadHandler.ReceivedTypes, Has.Count.EqualTo(1).And.All.Empty);
	}

	[Test]
	public void EachEdit_DispatchesOnce_AndNothingRunsBeforeTheDispatcherRunsIt()
	{
		// Arrange
		var dispatcher = new QueueingDispatcher();
		DispatcherProvider.SetCurrent(dispatcher);
		// An application keeps the dispatcher that was current when it was created
		InitializeMockApplication(out _);
		var page = new RebuildablePage();
		OpenWindow(page);
		dispatcher.IsQueueing = true;
		var hotReloadHandler = new RecordingHotReloadHandler();
		Register(hotReloadHandler);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(dispatcher.QueuedActions, Has.Count.EqualTo(1));
			Assert.That(page.BuildCount, Is.Zero);
			Assert.That(hotReloadHandler.ReceivedTypes, Is.Empty);
		});

		// Act
		dispatcher.QueuedActions.Dequeue().Invoke();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.BuildCount, Is.EqualTo(1));
			Assert.That(hotReloadHandler.ReceivedTypes, Has.Count.EqualTo(1));
		});
	}

	[Test]
	public void EditBeforeThereIsAnApplication_DoesNothing()
	{
		// Arrange
		var hotReloadHandler = new RecordingHotReloadHandler();
		Register(hotReloadHandler);
		Application.Current = null;

		// Act & Assert
		Assert.That(() => ApplyHotReload(), Throws.Nothing);
		Assert.That(hotReloadHandler.ReceivedTypes, Is.Empty);
	}

	static Window OpenWindow(Page page)
	{
		var window = new Window(page);
		OpenWindow(window);
		return window;
	}

	static void OpenWindow(Window window)
	{
		var application = Application.Current ?? throw new InvalidOperationException("The fixture creates the application");
		application.OpenWindow(window);
		// OpenWindow keeps only a weak reference, so a garbage collection could take the Window before it is in Application.Windows
		GC.KeepAlive(window);
	}

	// Finds and calls the handler the same way as .NET does
	static void ApplyHotReload(params Type[]? types)
	{
		var handlerType = typeof(RebuildOnHotReloadAttribute).Assembly.GetCustomAttribute<MetadataUpdateHandlerAttribute>()?.HandlerType;
		var updateApplication = handlerType?.GetMethod("UpdateApplication", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public, [typeof(Type[])]);
		Assert.That(updateApplication, Is.Not.Null);
		updateApplication?.Invoke(null, [types]);
	}

	static void Register(ICommunityToolkitHotReloadHandler hotReloadHandler) =>
		IPlatformApplication.Current = new PlatformApplicationStub(new ServiceCollection().AddSingleton(hotReloadHandler).BuildServiceProvider());

	static List<int> RecordBuildCountWhenAppearing(RebuildablePage page)
	{
		List<int> buildCounts = [];
		page.Appearing += (_, _) => buildCounts.Add(page.BuildCount);
		return buildCounts;
	}

	// A view gets its size when the platform shows it
	static void GiveSize(IView view) => view.Arrange(new Rect(0, 0, 100, 100));

	static void ShowTab(Shell shell, ShellContent tab)
	{
		shell.CurrentItem = tab;
		// The platform renderer creates the page of a tab when it shows it
		((IShellContentController)tab).GetOrCreateContent();
	}

	// The constructor runs Build() once, so BuildCount counts the rebuilds
	[RebuildOnHotReload]
	sealed partial class RebuildablePage : ContentPage
	{
		public RebuildablePage() => Build();

		public Action AssignContent { get; set; } = static () => { };

		public int BuildCount { get; private set; } = -1;

		void Build()
		{
			BuildCount++;
			Content = Content;
			AssignContent();
		}
	}

	[RebuildOnHotReload]
	sealed partial class RebuildableView : ContentView
	{
		public RebuildableView() => Build();

		public int BuildCount { get; private set; } = -1;

		void Build()
		{
			BuildCount++;
			Content = Content;
		}
	}

	sealed class ReadCountingLayout : VerticalStackLayout, IVisualTreeElement
	{
		public int ReadCount { get; set; }

		IReadOnlyList<IVisualTreeElement> IVisualTreeElement.GetVisualChildren()
		{
			ReadCount++;
			return [.. Children.OfType<IVisualTreeElement>()];
		}
	}

	[RebuildOnHotReload]
	sealed partial class ThrowingView : ContentView
	{
		public const string ExceptionMessage = "Build failed";

		readonly bool isCreated;

		public ThrowingView()
		{
			Build();
			isCreated = true;
		}

		void Build() => Content = isCreated ? throw new InvalidOperationException(ExceptionMessage) : null;
	}

	[RebuildOnHotReload]
	partial class BaseRebuildablePage : ContentPage
	{
		public BaseRebuildablePage() => Content = new Label { Text = "base" };
	}

	sealed class DerivedPageWithoutAttribute : BaseRebuildablePage
	{
		public DerivedPageWithoutAttribute() => Content = new Label { Text = "derived" };
	}

	[RebuildOnHotReload]
	sealed partial class DerivedPageWithContent : BaseRebuildablePage
	{
		public DerivedPageWithContent() => Content = new Label { Text = "derived" };
	}

	[RebuildOnHotReload]
	sealed class DerivedPageWithoutContent : BaseRebuildablePage;

	[RebuildOnHotReload]
	sealed partial class ReadonlyFieldPage : ContentPage
	{
		readonly string title;
		readonly Label titleLabel;

		public ReadonlyFieldPage(string title)
		{
			this.title = title;
			Content = new Label().Text(this.title).Assign(out titleLabel);
		}

		public Label TitleLabel => titleLabel;
	}

	abstract class PageWithButtons : ContentPage
	{
		public IReadOnlyList<View> ButtonsOfBasePage => Buttons;

		public abstract IReadOnlyList<View> Buttons { get; }
	}

	[RebuildOnHotReload]
	partial class GetOnlyPropertyPage<T> : PageWithButtons
	{
		public GetOnlyPropertyPage()
		{
			Content = new VerticalStackLayout { Children = { (Header = new()), (Footer = new()) } };
			Hint ??= "hint";
			Header.Text = Hint;
			Buttons = [Header, Footer];
		}

		public Label Header { get; }

		public Label Footer => field;

		public string? Hint { get; }

		public override IReadOnlyList<View> Buttons { get; }
	}

	[RebuildOnHotReload]
	sealed partial class DerivedPageOfGetOnlyPropertyPage : GetOnlyPropertyPage<string>
	{
		public DerivedPageOfGetOnlyPropertyPage() => Header.Text = "derived";
	}

	[RebuildOnHotReload]
	sealed partial class DerivedPageThatAddsToTheContent : BaseRebuildablePage
	{
		public DerivedPageThatAddsToTheContent() => ((Label)Content).Text += " and derived";
	}

	[RebuildOnHotReload]
	partial class PageWithRows : ContentPage
	{
		public PageWithRows() => Content = Rows;

		protected VerticalStackLayout Rows { get; } = new();
	}

	[RebuildOnHotReload]
	partial class PageThatAddsAStatusRow : PageWithRows
	{
		public PageThatAddsAStatusRow() => Rows.Add(new Label { Text = "status" });
	}

	[RebuildOnHotReload]
	sealed partial class PageThatAddsATotalRow : PageThatAddsAStatusRow
	{
		public PageThatAddsATotalRow() => Rows.Add(new Label { Text = "total" });
	}

	[RebuildOnHotReload]
	sealed partial class PageWithResources : ContentPage
	{
		public PageWithResources()
		{
			InitializeComponent();
			TitleLabel.Scale = 2;
		}

		public Label TitleLabel { get; private set; }

		[System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(TitleLabel))]
		void InitializeComponent()
		{
			Resources.Add("Title", new Style(typeof(Label)) { Setters = { new Setter { Property = Label.FontSizeProperty, Value = 32d } } });
			Content = TitleLabel = new Label { Style = (Style)Resources["Title"] };
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageWithToolbar : ContentPage
	{
		public PageWithToolbar()
		{
			InitializeComponent();
			ToolbarItems.Add(new ToolbarItem { Text = "Help" });
		}

		public int CountOfTriggers { get; set; }

		public int CountOfBehaviors { get; set; }

		void InitializeComponent()
		{
			ToolbarItems.Add(new ToolbarItem { Text = "Refresh" });
			Triggers.Add(new EventTrigger { Event = nameof(PropertyChanged), Actions = { new CountingAction() } });
			Behaviors.Add(new CountingBehavior());
			Content = new Label();
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageWithImplicitStyles : ContentPage
	{
		public PageWithImplicitStyles() => InitializeComponent();

		void InitializeComponent()
		{
			Resources.Add(new Style(typeof(BoxView)) { Setters = { new Setter { Property = HeightRequestProperty, Value = 1d } } });
			Resources.Add(new Style<Label>((Label.FontSizeProperty, 32d)));
			Content = new VerticalStackLayout { new BoxView(), new Label() };
		}
	}

	abstract class PageWithActionButton : ContentPage
	{
		protected string ActionText { get; set; } = "";

		protected new View Content
		{
			get => base.Content;
			set
			{
				ToolbarItems.Add(new ToolbarItem { Text = ActionText });
				base.Content = new Grid { value, new ImageButton() };
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageOfPageWithActionButton : PageWithActionButton
	{
		public PageOfPageWithActionButton()
		{
			ActionText = "Settings";
			Content = new Label();
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageWithMenus : ContentPage
	{
		public PageWithMenus() => InitializeComponent();

		void InitializeComponent()
		{
			MenuBarItems.Add(new MenuBarItem { Text = "File" });
			MenuBarItems.Add(new MenuBarItem { Text = "Help" });
			Content = new Label();
		}
	}

	[RebuildOnHotReload]
	sealed partial class TappableCard : ContentView
	{
		readonly Action handleTap;

		public TappableCard(Action handleTap)
		{
			this.handleTap = handleTap;
			Build();
		}

		void Build()
		{
			this.TapGesture(handleTap);
			Content = new Label();
		}
	}

	sealed class CountingAction : TriggerAction<PageWithToolbar>
	{
		protected override void Invoke(PageWithToolbar sender) => sender.CountOfTriggers++;
	}

	sealed class CountingBehavior : Behavior<PageWithToolbar>
	{
		protected override void OnAttachedTo(PageWithToolbar bindable) => bindable.CountOfBehaviors++;

		protected override void OnDetachingFrom(PageWithToolbar bindable) => bindable.CountOfBehaviors--;
	}

	class PageWithHelp : ContentPage
	{
		public PageWithHelp() => ToolbarItems.Add(new ToolbarItem { Text = "Help" });
	}

	[RebuildOnHotReload]
	sealed partial class PageOfPageWithHelp : PageWithHelp
	{
		public PageOfPageWithHelp() => InitializeComponent();

		void InitializeComponent()
		{
			ToolbarItems.Add(new ToolbarItem { Text = "Refresh" });
			Content = new Label();
		}
	}

	[RebuildOnHotReload]
	partial class PageWithRefresh : ContentPage
	{
		public PageWithRefresh() => InitializeComponent();

		void InitializeComponent()
		{
			ToolbarItems.Add(new ToolbarItem { Text = "Refresh" });
			Content = new Label();
		}
	}

	sealed class PageWithoutAttributeOfPageWithRefresh : PageWithRefresh
	{
		public PageWithoutAttributeOfPageWithRefresh()
		{
			ToolbarItems.Add(new ToolbarItem { Text = "Help" });
			AddAbout();
		}

		void AddAbout() => this.ToolbarItems.Add(new ToolbarItem { Text = "About" });
	}

	[RebuildOnHotReload]
	sealed partial class PageWithAttributeOfPageWithRefresh : PageWithRefresh
	{
		public PageWithAttributeOfPageWithRefresh()
		{
			ToolbarItems.Add(new ToolbarItem { Text = "Help" });
			AddAbout();
		}

		void AddAbout() => ToolbarItems.Add(new ToolbarItem { Text = "About" });
	}

	[RebuildOnHotReload]
	sealed partial class PageThatIsBuiltOnce : ContentPage
	{
		public PageThatIsBuiltOnce() => InitializeComponent();

		void InitializeComponent()
		{
			if (Content is not null)
			{
				return;
			}

			ToolbarItems.Add(new ToolbarItem { Text = "Refresh" });
			Content = new Label();
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageThatAddsItsTitleStyleOnce : ContentPage
	{
		public PageThatAddsItsTitleStyleOnce() => InitializeComponent();

		public Color Accent { get; set; } = Colors.Blue;

		void InitializeComponent()
		{
			Resources.Add("Accent", Accent);
			if (Content is not null)
			{
				return;
			}

			Resources.Add("TitleStyle", new Style(typeof(Label)));
			Content = new Label();
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageWithACompactStyle : ContentPage
	{
		public PageWithACompactStyle() => InitializeComponent();

		public bool IsCompact { get; set; } = true;

		void InitializeComponent()
		{
			if (IsCompact)
			{
				Resources.Add(new Style(typeof(Label)));
			}

			Content = new Label();
		}
	}

	// Written like the pages of apps: views in fields, gestures, events, a toolbar and a constructor that calls another one
	[RebuildOnHotReload]
	sealed partial class OrdinaryPage : ContentPage
	{
		readonly Label statusLabel = new();
		readonly string status;

		public OrdinaryPage(object viewModel, string status) : this(viewModel)
		{
			this.status = status;
			var tapGesture = new TapGestureRecognizer();
			tapGesture.Tapped += OnTapped;
			statusLabel.Text = status;
			statusLabel.GestureRecognizers.Add(tapGesture);
			Content.Scale = 0.5;
		}

		OrdinaryPage(object viewModel)
		{
			status = "";
			BindingContext = viewModel;
			ToolbarItems.Add(new ToolbarItem { Text = "Refresh" });

			var subtitleLabel = new Label();
			SubtitleLabel = subtitleLabel;
			PropertyChanged += (_, args) => subtitleLabel.Text = Subtitle;
			Content = new Grid { statusLabel, subtitleLabel };
			Grid.SetRow(subtitleLabel, 1);
		}

		public Label StatusLabel => statusLabel;

		public Label SubtitleLabel { get; private set; }

		public string Subtitle
		{
			get;
			set
			{
				field = value;
				OnPropertyChanged();
			}
		} = "";

		void OnTapped(object? sender, TappedEventArgs args) => Subtitle = status;
	}

	[RebuildOnHotReload]
	sealed partial class PageWithContentMethod : ContentPage
	{
		Label status;

		public PageWithContentMethod() => this
			.BindingContext(new object())
			.Title("News")
			.ToolbarItems(new ToolbarItem { Text = "Refresh" })
			.Content(new VerticalStackLayout
			{
				new Label().Text("Loading").Assign(out status),
				ShouldThrow ? throw new InvalidOperationException(OrdersPage.ExceptionMessage) : null
			});

		public Label Status => status;

		public bool ShouldThrow { get; set; }

		public void ShowSaved()
		{
			Title = "News (saved)";
			status.Text = "Saved";
		}
	}

	sealed class PlatformApplicationStub(IServiceProvider services) : IPlatformApplication
	{
		public IServiceProvider Services => services;

		public IApplication Application => throw new NotSupportedException();
	}

	sealed class RecordingHotReloadHandler : ICommunityToolkitHotReloadHandler
	{
		public Action RunDuringReload { get; init; } = static () => { };

		public List<IReadOnlyList<Type>> ReceivedTypes { get; } = [];

		public void OnHotReload(IReadOnlyList<Type> types)
		{
			ReceivedTypes.Add(types);
			RunDuringReload();
		}
	}

	sealed class RecordingTraceListener : TraceListener
	{
		readonly StringBuilder text = new();

		public RecordingTraceListener() => Trace.Listeners.Add(this);

		public string Text => text.ToString();

		public override void Write(string? message) => text.Append(message);

		public override void WriteLine(string? message) => text.AppendLine(message);

		protected override void Dispose(bool disposing)
		{
			Trace.Listeners.Remove(this);
			base.Dispose(disposing);
		}
	}

	sealed class RecordingErrorConsole : IDisposable
	{
		readonly TextWriter previousError = Console.Error;
		readonly StringWriter text = new();

		public RecordingErrorConsole() => Console.SetError(text);

		public string Text => text.ToString();

		public void Dispose()
		{
			Console.SetError(previousError);
			text.Dispose();
		}
	}

	sealed class QueueingDispatcher : IDispatcherProvider, IDispatcher
	{
		public Queue<Action> QueuedActions { get; } = new();

		// Off while the test opens its window, which also dispatches
		public bool IsQueueing { get; set; }

		public bool IsDispatchRequired => IsQueueing;

		public IDispatcher GetForCurrentThread() => this;

		public bool Dispatch(Action action)
		{
			if (IsQueueing)
			{
				QueuedActions.Enqueue(action);
			}
			else
			{
				action();
			}

			return true;
		}

		public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();

		public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
	}
}