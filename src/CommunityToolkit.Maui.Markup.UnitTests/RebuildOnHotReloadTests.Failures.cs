using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// An edit whose UI code throws an exception changes nothing, and the next good edit works as if it had never run
partial class RebuildOnHotReloadTests
{
	[Test]
	public void RebuildThatThrows_LeavesEveryViewOnScreenInItsMember([Values(DashboardBuild.ThrowsAfterTheViews, DashboardBuild.ThrowsAfterTheContent)] DashboardBuild build)
	{
		// Arrange
		var page = new OrdersPage();
		OpenWindow(page);
		var (content, members, toolbarItems) = (page.Content, page.ViewsInMembers, page.ToolbarItems.ToArray());
		using var console = new RecordingErrorConsole();

		// Act
		page.Build = build;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(OrdersPage.ExceptionMessage));
			Assert.That(page.Content, Is.SameAs(content));
			Assert.That(page.ViewsInMembers, Is.EqualTo(members));
			Assert.That(page.ViewsInMembers, Has.All.Property(nameof(VisualElement.Window)).Not.Null);
			Assert.That(page.ToolbarItems, Is.EqualTo(toolbarItems));
			Assert.That(page.ToolbarItems, Has.All.Property(nameof(ToolbarItem.Parent)).SameAs(page));
		});

		// Act
		page.Build = DashboardBuild.Succeeds;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.ViewsInMembers, Has.None.AnyOf(members));
			Assert.That(page.ViewsInMembers, Has.All.Property(nameof(VisualElement.Window)).Not.Null);
			Assert.That(page.ToolbarItems, Has.Count.EqualTo(1).And.None.AnyOf(toolbarItems));
		});
	}

	[Test]
	public void RebuildThatThrows_StartsAgainWhatOnDisappearingStopped([Values(DashboardBuild.ThrowsAfterTheViews, DashboardBuild.ThrowsAfterTheContent)] DashboardBuild build)
	{
		// Arrange
		var page = new OrdersPage();
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		page.Build = build;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.IsTimerRunning, Is.True);
			Assert.That(page.CountOfDisappearing, Is.EqualTo(1));
		});
	}

	[TestCaseSource(nameof(PagesWhoseOnDisappearingDoesNotRun))]
	public void RebuildThatThrows_DoesNotRunOnAppearing_WhenNoOnDisappearingRan(PageThatAddsARowWhenItAppears page)
	{
		// Arrange
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.That(page.Rows.Children, Has.Count.EqualTo(1));

		// Act
		page.ShouldThrow = false;
		ApplyHotReload();

		// Assert
		Assert.That(page.Rows.Children, Has.Count.EqualTo(1));
	}

	[TestCaseSource(nameof(DerivedPagesWithAnOnDisappearingOfTheirOwn))]
	public void BasePageThatThrows_StartsAgainWhatOnlyTheDerivedPageStopped(PageThatFillsItsHeaderWhenItAppears page)
	{
		// Arrange
		OpenWindow(page);
		page.LifecycleCalls.Clear();
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();

		// Assert
		Assert.That(page.LifecycleCalls, Is.EqualTo(new[] { "OnDisappearing", "OnAppearing" }));
	}

	// Such as an edit that adds a label and fills it in OnAppearing, with a mistake before it creates the label
	[Test]
	public void OnAppearingThatThrowsAfterTheUICode_DoesNotHideTheExceptionOfTheUICode()
	{
		// Arrange
		const string exceptionMessage = "OnAppearing failed";
		var page = new OrdersPage();
		OpenWindow(page);
		page.RunInOnAppearing = static () => throw new InvalidOperationException(exceptionMessage);
		using var console = new RecordingErrorConsole();

		// Act
		page.Build = DashboardBuild.ThrowsAfterTheViews;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(OrdersPage.ExceptionMessage));
			Assert.That(console.Text, Does.Contain(exceptionMessage));
		});
	}

	[Test]
	public void OnSizeAllocatedThatThrowsAfterTheRebuild_IsLogged_AndOnAppearingFillsTheNewViews()
	{
		// Arrange
		var page = new PageThatResizesItsHeader();
		OpenWindow(page);
		page.Arrange(new Rect(0, 0, 400, 800));
		var (header, appearingCount) = (page.Header, page.AppearingCount);
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(OrdersPage.ExceptionMessage));
			Assert.That(page.Header, Is.Not.SameAs(header));
			Assert.That(page.Header.Window, Is.Not.Null);
			Assert.That(page.AppearingCount, Is.EqualTo(appearingCount + 1));
		});
	}

	[Test]
	public void RebuildThatThrows_LeavesTheTitleViewInItsField([Values] bool isInShell, [Values(DashboardBuild.ThrowsAfterTheViews, DashboardBuild.ThrowsAfterTheContent)] DashboardBuild build)
	{
		// Arrange
		var titleViewProperty = isInShell ? Shell.TitleViewProperty : NavigationPage.TitleViewProperty;
		var page = new PageWithTitleView(titleViewProperty);
		OpenWindow(isInShell ? new Shell { Items = { page } } : new NavigationPage(page));
		var title = page.TitleLabel;
		using var console = new RecordingErrorConsole();

		// Act
		page.Build = build;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(OrdersPage.ExceptionMessage));
			Assert.That(page.TitleLabel, Is.SameAs(title));
			Assert.That(page.GetValue(titleViewProperty), Is.SameAs(title));
		});

		// Act
		page.Build = DashboardBuild.Succeeds;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.TitleLabel, Is.Not.SameAs(title));
			Assert.That(page.GetValue(titleViewProperty), Is.SameAs(page.TitleLabel));
		});
	}

	[Test]
	public void RebuildThatThrows_RemovesTheTitleViewThatOnlyTheEditAdded()
	{
		// Arrange
		var page = new PageWithTitleView(Shell.TitleViewProperty);
		OpenWindow(page);
		page.ClearValue(Shell.TitleViewProperty);
		using var console = new RecordingErrorConsole();

		// Act
		page.Build = DashboardBuild.ThrowsAfterTheContent;
		ApplyHotReload();

		// Assert
		Assert.That(page.IsSet(Shell.TitleViewProperty), Is.False);
	}

	[Test]
	public void RebuildThatThrows_LeavesTheCollectionsOfThePageThatItsOldUIUses([Values(DashboardBuild.ThrowsAfterTheViews, DashboardBuild.ThrowsAfterTheContent)] DashboardBuild build)
	{
		// Arrange
		var page = new ShopPage();
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		page.Build = build;
		ApplyHotReload();
		page.Products.Add("Bike");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(OrdersPage.ExceptionMessage));
			Assert.That(page.ProductList.Window, Is.Not.Null);
			Assert.That(page.ProductList.ItemsSource, Is.EqualTo(new[] { "Bike" }));
			Assert.That(page.Tabs.Select(static tab => tab.Button.Window), Has.Exactly(1).Items.And.All.Not.Null);
			Assert.That(page.Prices.Keys.Select(static label => label.Window), Has.Exactly(1).Items.And.All.Not.Null);
		});
	}

	[Test]
	public void RebuildThatThrows_PutsBackTheResourcesOfThePage([Values(DashboardBuild.ThrowsAfterTheViews, DashboardBuild.ThrowsAfterTheContent)] DashboardBuild build)
	{
		// Arrange
		var page = new CatalogPage();
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		(page.Build, page.Accent, page.TitleSize) = (build, Colors.Red, 30);
		ApplyHotReload();
		var laterLabel = new Label();
		page.Rows.Add(laterLabel);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(OrdersPage.ExceptionMessage));
			Assert.That(page.Resources, Has.Count.EqualTo(2));
			Assert.That(page.Resources, Does.Contain(new KeyValuePair<string, object>("Accent", Colors.Blue)));
			Assert.That(page.Rows.Children, Has.All.Property(nameof(Label.FontSize)).EqualTo(20));
		});

		// Act
		page.Build = DashboardBuild.Succeeds;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Resources, Does.Contain(new KeyValuePair<string, object>("Accent", Colors.Red)));
			Assert.That(page.Rows.Children, Has.All.Property(nameof(Label.FontSize)).EqualTo(30));
		});
	}

	[Test]
	public void RebuildThatThrows_LeavesTheDataThatTheUICodeLoadedIntoTheViewModel()
	{
		// Arrange
		var player = new PlayerViewModel();
		var page = new PlayerPage(player);
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();

		// Assert
		Assert.That(player.Songs, Is.EqualTo(new[] { "Song 2" }));
	}

	[Test]
	public void RebuildThatThrowsAfterItSetTheContent_LeavesTheValuesOfTheViewModel([ValueSource(nameof(inputsThatResetTheirValue))] BoundInput input, [Values] bool hasControlTemplate)
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var content = new Grid { input.Create() };
		var page = new RebuildablePage { BindingContext = viewModel };
		page.ControlTemplate = hasControlTemplate ? new ControlTemplate(static () => new Grid { new ContentPresenter() }) : null;
		page.Content = content;
		page.AssignContent = () =>
		{
			page.Content = new Grid { input.Create() };
			throw new InvalidOperationException("The edit has a mistake");
		};
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.SameAs(content));
			Assert.That(viewModel.Order, Is.EqualTo(new OrderViewModel().Order));
		});
	}

	// Such as the view of a tab, which the new layout has taken
	[Test]
	public void RebuildThatThrows_LeavesAViewThatThePageKeepsInItsLayout([Values] bool setsContent)
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var label = new Label();
		label.SetBinding(Label.TextProperty, new Binding(nameof(OrderViewModel.Note)));
		var layout = new Grid { label };
		var page = new RebuildablePage { BindingContext = viewModel, Content = layout };
		page.AssignContent = () =>
		{
			var newLayout = new Grid { label };
			page.Content = setsContent ? newLayout : page.Content;
			throw new InvalidOperationException("The edit has a mistake");
		};
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		ApplyHotReload();
		viewModel.Note = "loaded";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(layout.Children, Is.EqualTo(new[] { label }));
			Assert.That(label.Parent, Is.SameAs(layout));
			Assert.That(label.Window, Is.Not.Null);
			Assert.That(label.Text, Is.EqualTo("loaded"));
		});
	}

	[Test]
	public void DerivedPageThatThrows_LosesNoValue_AndTheBasePageShowsItsEdit()
	{
		// Arrange
		var page = new SavingsPage();
		OpenWindow(page);
		page.ShowBalance("$100");
		page.ShowGoal("Bike");
		var (oldBalance, oldAppearingCount) = (page.Balance, page.AppearingCount);
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Balance, Is.Not.SameAs(oldBalance));
			Assert.That(page.Balance.Window, Is.Not.Null);
			Assert.That(page.Balance.Text, Is.EqualTo("$100"));
			Assert.That(page.Goal.Window, Is.Not.Null);
			Assert.That(page.Goal.Text, Is.EqualTo("Bike"));
			Assert.That(page.AppearingCount, Is.EqualTo(oldAppearingCount + 1));
		});

		// Act
		page.ShowGoal("Car");
		page.ShouldThrow = false;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Balance.Text, Is.EqualTo("$100"));
			Assert.That(page.Goal.Text, Is.EqualTo("Car"));
			Assert.That(page.Goal.Window, Is.Not.Null);
		});
	}

	[Test]
	public void BasePageThatThrows_LeavesTheDerivedPageAsItWas()
	{
		// Arrange
		var page = new SavingsPage();
		OpenWindow(page);
		page.ShowGoal("Bike");
		var (content, goal, appearingCount) = (page.Content, page.Goal, page.AppearingCount);
		using var console = new RecordingErrorConsole();

		// Act
		page.BaseShouldThrow = true;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.SameAs(content));
			Assert.That(page.Goal, Is.SameAs(goal));
			Assert.That(page.Goal.Window, Is.Not.Null);
			Assert.That(page.Goal.Text, Is.EqualTo("Bike"));
			Assert.That(page.AppearingCount, Is.EqualTo(appearingCount));
		});
	}

	[Test]
	public void ViewThatThePageGaveToItsViewModel_StaysTheOneOnScreen_WhenTheUICodeThrows()
	{
		// Arrange
		var player = new PlayerViewModel();
		var page = new PlayerPage(player);
		OpenWindow(page);
		var label = player.SongLabel;
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();
		player.Play("Song");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(player.SongLabel, Is.SameAs(label));
			Assert.That(label?.Text, Is.EqualTo("Song"));
		});

		// Act
		page.ShouldThrow = false;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(player.SongLabel, Is.Not.SameAs(label));
			Assert.That(player.SongLabel?.Text, Is.EqualTo("Song"));
		});
	}

	[Test]
	public void OldViewsAndThoseOfAnEditThatThrew_AreCollectedAfterTheNextGoodEdit([Values(DashboardBuild.ThrowsAfterTheViews, DashboardBuild.ThrowsAfterTheContent)] DashboardBuild build)
	{
		// Arrange
		var page = new OrdersPage();
		OpenWindow(page);
		using var console = new RecordingErrorConsole();

		// Act
		RebuildTwice(page, build);
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		// Assert
		Assert.That(page.CreatedLabels.Select(static label => label.IsAlive), Is.EqualTo(new[] { false, false, true }));
		GC.KeepAlive(page);

		[MethodImpl(MethodImplOptions.NoInlining)]
		static void RebuildTwice(OrdersPage page, DashboardBuild build)
		{
			page.Build = build;
			ApplyHotReload();
			page.Build = DashboardBuild.Succeeds;
			ApplyHotReload();
		}
	}

	static IEnumerable<TestCaseData> PagesWhoseOnDisappearingDoesNotRun()
	{
		yield return new TestCaseData(new PageThatAddsARowWhenItAppears()).SetArgDisplayNames("Page without an OnDisappearing");
		yield return new TestCaseData(new PageThatOnlyRunsOnAppearing()).SetArgDisplayNames("Attribute that turns OnDisappearing off");
	}

	static IEnumerable<TestCaseData> DerivedPagesWithAnOnDisappearingOfTheirOwn()
	{
		yield return new TestCaseData(new DerivedPageThatStops()).SetArgDisplayNames("Derived page that isn't partial");
		yield return new TestCaseData(new PartialDerivedPageThatStops()).SetArgDisplayNames("Partial derived page");
	}

	[RebuildOnHotReload]
	public partial class PageThatFillsItsHeaderWhenItAppears : ContentPage
	{
		public PageThatFillsItsHeaderWhenItAppears()
		{
			Header = new Label();
			Content = ShouldThrow ? throw new InvalidOperationException("The edit has a mistake") : Header;
		}

		public bool ShouldThrow { get; set; }

		public Label Header { get; private set; }

		public List<string> LifecycleCalls { get; } = [];

		protected override void OnAppearing()
		{
			base.OnAppearing();
			Header.Text = "Loaded";
			LifecycleCalls.Add(nameof(OnAppearing));
		}
	}

	[RebuildOnHotReload]
	sealed class DerivedPageThatStops : PageThatFillsItsHeaderWhenItAppears
	{
		protected override void OnDisappearing()
		{
			base.OnDisappearing();
			LifecycleCalls.Add(nameof(OnDisappearing));
		}
	}

	[RebuildOnHotReload]
	sealed partial class PartialDerivedPageThatStops : PageThatFillsItsHeaderWhenItAppears
	{
		protected override void OnDisappearing()
		{
			base.OnDisappearing();
			LifecycleCalls.Add(nameof(OnDisappearing));
		}
	}

	[RebuildOnHotReload]
	public partial class PageThatAddsARowWhenItAppears : ContentPage
	{
		public PageThatAddsARowWhenItAppears() => BuildContent();

		public bool ShouldThrow { get; set; }

		public VerticalStackLayout Rows { get; private set; }

		protected override void OnAppearing()
		{
			base.OnAppearing();
			Rows.Add(new Label());
		}

		[MemberNotNull(nameof(Rows))]
		void BuildContent()
		{
			Rows = new VerticalStackLayout();
			Content = ShouldThrow ? throw new InvalidOperationException("The edit has a mistake") : new ScrollView { Content = Rows };
		}
	}

	[RebuildOnHotReload(shouldRunOnDisappearing: false)]
	sealed partial class PageThatOnlyRunsOnAppearing : PageThatAddsARowWhenItAppears
	{
		protected override void OnDisappearing()
		{
			base.OnDisappearing();
			Rows.Clear();
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageThatResizesItsHeader : ContentPage
	{
		readonly Label header = new();

		public PageThatResizesItsHeader() => Content = header;

		public bool ShouldThrow { get; set; }

		public int AppearingCount { get; private set; }

		public Label Header => header;

		protected override void OnAppearing()
		{
			base.OnAppearing();
			header.Text = "Loaded";
			AppearingCount++;
		}

		protected override void OnSizeAllocated(double width, double height)
		{
			base.OnSizeAllocated(width, height);
			header.WidthRequest = ShouldThrow ? throw new InvalidOperationException(OrdersPage.ExceptionMessage) : width / 2;
		}
	}

	[RebuildOnHotReload]
	sealed partial class PageWithTitleView : ContentPage
	{
		readonly BindableProperty titleViewProperty;

		public PageWithTitleView(BindableProperty titleViewProperty)
		{
			this.titleViewProperty = titleViewProperty;
			BuildContent();
		}

		public DashboardBuild Build { get; set; }

		public Label TitleLabel { get; private set; }

		[MemberNotNull(nameof(TitleLabel))]
		void BuildContent()
		{
			TitleLabel = new Label();
			SetValue(titleViewProperty, TitleLabel);
			Content = Build is DashboardBuild.ThrowsAfterTheViews ? throw new InvalidOperationException(OrdersPage.ExceptionMessage) : new Grid();

			if (Build is DashboardBuild.ThrowsAfterTheContent)
			{
				throw new InvalidOperationException(OrdersPage.ExceptionMessage);
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class ShopPage : ContentPage
	{
		readonly List<(Button Button, string Category)> tabs = [];

		public ShopPage() => BuildContent();

		public DashboardBuild Build { get; set; }

		public IReadOnlyList<(Button Button, string Category)> Tabs => tabs;

		public Dictionary<Label, decimal> Prices { get; private set; }

		public ObservableCollection<string> Products { get; private set; }

		public CollectionView ProductList { get; private set; }

		[MemberNotNull(nameof(Prices), nameof(Products), nameof(ProductList))]
		void BuildContent()
		{
			var (button, price) = (new Button(), new Label());
			tabs.Add((button, "All"));
			Prices = new() { [price] = 10 };
			Products = [];
			ProductList = new CollectionView { ItemsSource = Products };
			Content = Build is DashboardBuild.ThrowsAfterTheViews ? throw new InvalidOperationException(OrdersPage.ExceptionMessage) : new Grid { button, price, ProductList };

			if (Build is DashboardBuild.ThrowsAfterTheContent)
			{
				throw new InvalidOperationException(OrdersPage.ExceptionMessage);
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class CatalogPage : ContentPage
	{
		public CatalogPage() => BuildContent();

		public DashboardBuild Build { get; set; }

		public Color Accent { get; set; } = Colors.Blue;

		public double TitleSize { get; set; } = 20;

		public VerticalStackLayout Rows { get; private set; }

		[MemberNotNull(nameof(Rows))]
		void BuildContent()
		{
			Rows = Build is DashboardBuild.ThrowsAfterTheViews ? throw new InvalidOperationException(OrdersPage.ExceptionMessage) : [new Label()];
			Resources.Add("Accent", Accent);
			Resources.Add(new Style<Label>((Label.FontSizeProperty, TitleSize)));
			Content = Rows;

			if (Build is DashboardBuild.ThrowsAfterTheContent)
			{
				throw new InvalidOperationException(OrdersPage.ExceptionMessage);
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class OrdersPage : ContentPage
	{
		public const string ExceptionMessage = "The edit has a mistake";

		readonly Label status = new();
		List<Button> tabs;
		Button[] actions;
		Dictionary<string, Button> filters;

		public OrdersPage()
		{
			Header = new Label();
			BuildContent();
		}

		public DashboardBuild Build { get; set; }

		public Label Header { get; }

		public Action RunInOnAppearing { get; set; } = static () => { };

		public IReadOnlyList<View> ViewsInMembers => [Header, status, .. tabs, .. actions, .. filters.Values];

		public List<WeakReference> CreatedLabels { get; } = [];

		public bool IsTimerRunning { get; private set; }

		public int CountOfDisappearing { get; private set; }

		protected override void OnAppearing()
		{
			base.OnAppearing();
			status.Text = "Loaded";
			IsTimerRunning = true;
			RunInOnAppearing();
		}

		protected override void OnDisappearing()
		{
			base.OnDisappearing();
			IsTimerRunning = false;
			CountOfDisappearing++;
		}

		[MemberNotNull(nameof(tabs), nameof(actions), nameof(filters))]
		void BuildContent()
		{
			CreatedLabels.Add(new(status));
			tabs = [new Button(), new Button()];
			actions = [new Button()];
			filters = new() { ["Open"] = new Button() };

			if (Build is DashboardBuild.ThrowsAfterTheViews)
			{
				throw new InvalidOperationException(ExceptionMessage);
			}

			ToolbarItems.Add(new ToolbarItem { Text = "New" });
			Content = new VerticalStackLayout { Header, status, tabs[0], tabs[1], actions[0], filters["Open"] };

			if (Build is DashboardBuild.ThrowsAfterTheContent)
			{
				throw new InvalidOperationException(ExceptionMessage);
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class PlayerPage : ContentPage
	{
		readonly PlayerViewModel player;

		public PlayerPage(PlayerViewModel player)
		{
			this.player = player;
			BuildContent();
		}

		public bool ShouldThrow { get; set; }

		void BuildContent()
		{
			player.SongLabel = new Label();
			player.Load();
			Content = ShouldThrow ? throw new InvalidOperationException("The edit has a mistake") : new VerticalStackLayout { player.SongLabel };
		}
	}

	sealed class PlayerViewModel
	{
		int countOfLoads;

		public Label? SongLabel { get; set; }

		public IReadOnlyList<string> Songs { get; private set; } = [];

		public void Load() => Songs = [$"Song {++countOfLoads}"];

		public void Play(string song) => SongLabel?.Text = song;
	}
}