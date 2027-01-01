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
		var oldBalance = page.Balance;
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
		});

		// Act
		page.ShouldThrow = false;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Balance.Text, Is.EqualTo("$100"));
			Assert.That(page.Goal.Text, Is.EqualTo("Bike"));
			Assert.That(page.Goal.Window, Is.Not.Null);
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

		public IReadOnlyList<View> ViewsInMembers => [Header, status, .. tabs, .. actions, .. filters.Values];

		public List<WeakReference> CreatedLabels { get; } = [];

		public bool IsTimerRunning { get; private set; }

		public int CountOfDisappearing { get; private set; }

		protected override void OnAppearing()
		{
			base.OnAppearing();
			status.Text = "Loaded";
			IsTimerRunning = true;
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
			Content = ShouldThrow ? throw new InvalidOperationException("The edit has a mistake") : new VerticalStackLayout { player.SongLabel };
		}
	}

	sealed class PlayerViewModel
	{
		public Label? SongLabel { get; set; }

		public void Play(string song) => SongLabel?.Text = song;
	}
}