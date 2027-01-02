using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ShellExtensionsTests : BaseMarkupTestFixture
{
	const string registeredRoute = "page-with-service";

	// A deferral that never completes must fail its test, not stop the whole run
	static readonly TimeSpan navigationTimeout = TimeSpan.FromSeconds(10);

	static IEnumerable<TestCaseData<Func<Shell, Task, Shell>>> AsyncOverloads =>
	[
		new TestCaseData<Func<Shell, Task, Shell>>(static (shell, handledTask) => shell.OnNavigating(() => handledTask)).SetArgDisplayNames("no parameters"),
		new TestCaseData<Func<Shell, Task, Shell>>(static (shell, handledTask) => shell.OnNavigating(e => handledTask)).SetArgDisplayNames("args"),
		new TestCaseData<Func<Shell, Task, Shell>>(static (shell, handledTask) => shell.OnNavigating((navigatingShell, e) => navigatingShell == shell ? handledTask : Task.CompletedTask)).SetArgDisplayNames("sender and args")
	];

	[TestCase(true, "//edit")]
	[TestCase(false, "//list")]
	public async Task OnNavigating_AsyncHandlerAnswersAfterAwait_ShellWaitsForTheAnswer(bool isCanceled, string expectedLocation)
	{
		// Arrange
		var answerSource = new TaskCompletionSource<bool>();
		var shell = CreateShell().OnNavigating(async e =>
		{
			if (await answerSource.Task)
			{
				e.Cancel();
			}
		});

		// Act
		var navigationTask = shell.GoToAsync("//list");
		var locationBeforeTheAnswer = GetLocation(shell);
		answerSource.SetResult(isCanceled);
		await navigationTask.WaitAsync(navigationTimeout);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(locationBeforeTheAnswer, Is.EqualTo("//edit"));
			Assert.That(GetLocation(shell), Is.EqualTo(expectedLocation));
		}
	}

	// One overload per Shell: next to a handler that makes it wait, one that doesn't can't be seen
	[TestCaseSource(nameof(AsyncOverloads))]
	public async Task OnNavigating_EachAsyncOverload_MakesTheShellWait(Func<Shell, Task, Shell> addHandler)
	{
		// Arrange
		var handledSource = new TaskCompletionSource();
		var shell = addHandler(CreateShell(), handledSource.Task);

		// Act
		var navigationTask = shell.GoToAsync("//list");
		var locationWhileHandling = GetLocation(shell);
		handledSource.SetResult();
		await navigationTask.WaitAsync(navigationTimeout);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(locationWhileHandling, Is.EqualTo("//edit"));
			Assert.That(GetLocation(shell), Is.EqualTo("//list"));
		}
	}

	[Test]
	public void OnNavigating_NavigationThatCannotBeCanceled_DoesNotWait()
	{
		// Arrange
		using var context = new RecordingSynchronizationContext();
		var answerSource = new TaskCompletionSource();
		bool? isCanceled = null;
		var shell = CreateShell().OnNavigating(async e =>
		{
			await answerSource.Task;
			isCanceled = e.Cancel();
		});

		// Act
		shell.CurrentItem = shell.Items[1];
		var locationBeforeTheAnswer = GetLocation(shell);
		answerSource.SetResult();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(locationBeforeTheAnswer, Is.EqualTo("//list"));
			Assert.That(isCanceled, Is.False);
			Assert.That(context.Exceptions, Is.Empty);
		}
	}

	// A deferral that completes at once would make the second handler's GetDeferral throw, and its Cancel would come too late
	[Test]
	public async Task OnNavigating_FirstHandlerIsDoneAtOnce_SecondCanStillCancel()
	{
		// Arrange
		var answerSource = new TaskCompletionSource();
		var shell = CreateShell()
			.OnNavigating(static () => Task.CompletedTask)
			.OnNavigating(async e =>
			{
				await answerSource.Task;
				e.Cancel();
			});

		// Act
		var navigationTask = shell.GoToAsync("//list");
		answerSource.SetResult();
		await navigationTask.WaitAsync(navigationTimeout);

		// Assert
		Assert.That(GetLocation(shell), Is.EqualTo("//edit"));
	}

	// The first handler's work can end while .NET MAUI still raises the event. The moment is short, so it takes many navigations to hit it.
	[Test]
	public void OnNavigating_FirstHandlerEndsWhileTheEventIsRaised_SecondCanStillCancel()
	{
		// Arrange
		const int navigationCount = 3000;
		var shell = CreateShell()
			.OnNavigating(static () => Task.Run(static () => { }))
			.OnNavigating(static async e =>
			{
				await Task.Yield();
				e.Cancel();
			});

		// Act
		SingleThreadSynchronizationContext.Run(async () =>
		{
			for (var i = 0; i < navigationCount; i++)
			{
				await shell.GoToAsync("//list").WaitAsync(navigationTimeout);
			}
		});

		// Assert
		Assert.That(GetLocation(shell), Is.EqualTo("//edit"));
	}

	[Test]
	public async Task OnNavigating_HandlerCancelsAndOpensAnotherPage_ShellShowsThatPage()
	{
		// Arrange
		var answerSource = new TaskCompletionSource();
		var openedSource = new TaskCompletionSource();
		var shell = CreateShell();
		shell.Items.Add(new ShellContent { Route = "login", Content = new ContentPage() });
		shell.OnNavigating(async e =>
		{
			if (e.Target.Location.OriginalString is "//list")
			{
				await answerSource.Task;
				e.Cancel();
				await shell.GoToAsync("//login");
				openedSource.SetResult();
			}
		});

		// Act
		var navigationTask = shell.GoToAsync("//list");
		answerSource.SetResult();
		await Task.WhenAll(navigationTask, openedSource.Task).WaitAsync(navigationTimeout);

		// Assert
		Assert.That(GetLocation(shell), Is.EqualTo("//login"));
	}

	[TestCase(true, "edit")]
	[TestCase(false, "list")]
	public void OnNavigating_TabTapped_ShellWaitsForTheAnswer(bool isCanceled, string expectedRoute)
	{
		// Arrange
		using var context = new RecordingSynchronizationContext();
		var answerSource = new TaskCompletionSource<bool>();
		var handledCount = 0;
		var tabBar = new TabBar { Route = "tabs", Items = { CreateTab("edit"), CreateTab("list") } };
		var shell = new Shell { Items = { tabBar } }.OnNavigating(async e =>
		{
			handledCount++;
			if (await answerSource.Task)
			{
				e.Cancel();
			}
		});
		_ = new Window(shell);

		// Act
		var isAcceptedAtOnce = ((IShellItemController)tabBar).ProposeSection(tabBar.Items[1]);
		var routeBeforeTheAnswer = tabBar.CurrentItem.Route;
		answerSource.SetResult(isCanceled);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(isAcceptedAtOnce, Is.False);
			Assert.That(routeBeforeTheAnswer, Is.EqualTo("edit"));
			Assert.That(tabBar.CurrentItem.Route, Is.EqualTo(expectedRoute));
			Assert.That(handledCount, Is.EqualTo(1));
			Assert.That(context.Exceptions, Is.Empty);
		}

		static Tab CreateTab(string route) => new() { Route = route, Items = { new ShellContent { Route = $"{route}Content", Content = new ContentPage() } } };
	}

	[Test]
	public async Task OnNavigating_AsyncHandlerThrows_ExceptionSurfacesAndShellNavigates()
	{
		// Arrange
		using var context = new RecordingSynchronizationContext();
		var answerSource = new TaskCompletionSource();
		var shell = CreateShell().OnNavigating(async e =>
		{
			await answerSource.Task;
			throw new InvalidOperationException("no answer");
		});

		// Act
		var navigationTask = shell.GoToAsync("//list");
		answerSource.SetResult();
		await navigationTask.WaitAsync(navigationTimeout);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(context.Exceptions.Select(static exception => exception.Message), Is.EqualTo(new[] { "no answer" }));
			Assert.That(GetLocation(shell), Is.EqualTo("//list"));
		}
	}

	[Test]
	public void OnNavigating_SyncHandlerCancels_ShellStays()
	{
		// Arrange
		var shell = CreateShell().OnNavigating(static e => { e.Cancel(); });

		// Act
		var navigationTask = shell.GoToAsync("//list");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(navigationTask.IsCompletedSuccessfully, Is.True);
			Assert.That(GetLocation(shell), Is.EqualTo("//edit"));
		}
	}

	[Test]
	public void Items_EveryKindOfItem_IsAddedInOrder()
	{
		// Arrange
		var flyoutItem = new FlyoutItem().Title("flyout item").Items(CreateContent("inside"));
		string[] titles = ["listed", "also listed"];

		// Act
		var shell = new DerivedShell()
			.Items(new ContentPage { Title = "page" }, CreateContent("content"))
			.Items(flyoutItem, new TabBar().Title("tab bar"), new Tab().Title("tab").Items(CreateContent("inside tab")), new MenuItem { Text = "menu item" })
			.Items([.. titles.Select(CreateContent)]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(shell, Is.InstanceOf<DerivedShell>());
			Assert.That(shell.Items.Select(static item => item.Title), Is.EqualTo(new[] { "page", "content", "flyout item", "tab bar", "tab", "menu item", "listed", "also listed" }));
		}
	}

	[Test]
	public void Items_ListThatDependsOnTheUser_MixesPagesTabsAndMenuItems([Values] bool isAdmin)
	{
		// Arrange
		var (home, admin) = (CreateContent("home"), CreateContent("admin"));

		// Act
		var shell = new Shell().Items(isAdmin ? [new ContentPage(), new Tab().Items(CreateContent("tab")), new MenuItem(), new FlyoutItem()] : [new ContentPage()]);
		var tabBar = new TabBar().Items(isAdmin ? [home, admin, new ContentPage()] : [home]);
		var tab = new Tab().Items(isAdmin ? [new ContentPage(), CreateContent("content")] : [new ContentPage()]);
		var content = new ShellContent().MenuItems(isAdmin ? [new MenuItem(), new MenuItem()] : []);

		// Assert
		Assert.That((shell.Items.Count, tabBar.Items.Count, tab.Items.Count, content.MenuItems.Count), Is.EqualTo(isAdmin ? (4, 3, 2, 2) : (1, 1, 1, 0)));
	}

	[Test]
	public void CurrentItem_AfterItems_ShowsTheItem()
	{
		// Arrange
		var second = CreateContent("second");
		var shell = new Shell().Items(CreateContent("first"), second);

		// Act
		shell.CurrentItem(second);

		// Assert
		Assert.That(shell.CurrentPage.Title, Is.EqualTo("second page"));
	}

	[Test]
	public void CurrentItem_TabInsideATabBar_ShowsThatTab()
	{
		// Arrange
		var second = new Tab().Items(CreateContent("second"));
		var shell = new Shell().Items(CreateContent("start"), new TabBar().Items(CreateContent("first"), second));

		// Act
		shell.CurrentItem(second);

		// Assert
		Assert.That(shell.CurrentPage.Title, Is.EqualTo("second page"));
	}

	[Test]
	public void CurrentItem_Null_ThrowsArgumentNullException()
	{
		// Act & Assert
		var exception = Assert.Throws<ArgumentNullException>(static () => new Shell().CurrentItem(null!));
		Assert.That(exception.ParamName, Is.EqualTo("currentItem"));
	}

	[Test]
	public async Task RegisterRoute_SamePageTwice_OpensThePageWithItsService()
	{
		// Arrange
		var builder = MauiApp.CreateBuilder();
		builder.Services.AddSingleton<PageService>();
		var handler = new ShellHandlerStub();
		handler.SetMauiContext(new HandlersContextStub(builder.Build().Services));
		var shell = new Shell { Handler = handler }.Items(CreateContent("start"));

		// Act
		shell.RegisterRoute<PageWithService>(registeredRoute).RegisterRoute<PageWithService>(registeredRoute);
		await shell.GoToAsync(registeredRoute);

		// Assert
		Assert.That(shell.CurrentPage, Is.InstanceOf<PageWithService>().With.Property(nameof(PageWithService.Service)).Not.Null);
	}

	[Test]
	public void RegisterRoute_RouteOfAnotherPage_ThrowsArgumentException()
	{
		// Arrange
		var shell = new Shell().RegisterRoute<PageWithService>(registeredRoute);

		// Act & Assert
		Assert.Throws<ArgumentException>(() => shell.RegisterRoute<ContentPage>(registeredRoute));
	}

	[TearDown]
	public void UnregisterRoute() => Routing.UnRegisterRoute(registeredRoute);

	[Test]
	public void ShellBackgroundColor_NullOnAPage_ShowsTheColorOfTheShell()
	{
		// Arrange
		var page = new ContentPage().ShellBackgroundColor(Colors.Black);
		var shell = new Shell().ShellBackgroundColor(Colors.Navy).Items(new TabBar().Items(page));

		// Act
		page.ShellBackgroundColor(null);

		// Assert
		Assert.That(GetAppearance(shell).BackgroundColor, Is.EqualTo(Colors.Navy));
	}

	[Test]
	public void ShellTabBarIsVisible_OnTheShellBeforeItIsShown_WinsOverThePage([Values] bool isSetBeforeItems, [Values] bool isVisible)
	{
		// Arrange
		var tabBar = new TabBar();
		var page = new ContentPage().ShellTabBarIsVisible(!isVisible);
		var shell = new Shell();

		// Act
		if (isSetBeforeItems)
		{
			shell.ShellTabBarIsVisible(isVisible).Items(tabBar.Items(page));
		}
		else
		{
			shell.Items(tabBar.Items(page)).ShellTabBarIsVisible(isVisible);
		}

		// .NET MAUI copies the Shell's value to the items when the Shell gets its Window
		_ = new Window(shell);

		// Assert
		Assert.That(((IShellItemController)tabBar).ShowTabs, Is.EqualTo(isVisible));
	}

	[Test]
	public void ShellMenuItemTemplate_OnAShellContent_WinsOverTheMenuItemsOwn()
	{
		// Arrange
		var (contentTemplate, menuItemTemplate) = (new DataTemplate(), new DataTemplate());
		var menuItem = new MenuItem().ShellMenuItemTemplate(menuItemTemplate);
		var shell = new Shell().Items(new ShellContent().Content(new ContentPage()).MenuItems(menuItem).ShellMenuItemTemplate(contentTemplate));

		// Act
		var template = ((IShellController)shell).GetFlyoutItemDataTemplate(menuItem);

		// Assert
		Assert.That(template, Is.SameAs(contentTemplate));
	}

	// .NET MAUI wraps the menu item in a ShellItem of its own, so a getter that takes a MenuItem would throw
	[Test]
	public void MenuItemTemplate_MenuItemInTheShell_BindsToTheTitleOfABaseShellItem()
	{
		// Arrange
		var shell = new Shell()
			.MenuItemTemplate(new DataTemplate(static () => new Label().Bind(Label.TextProperty, static (BaseShellItem item) => item.Title)))
			.Items(CreateContent("start"), new MenuItem().Text("Help"));

		// Act
		var row = CreateLastFlyoutRow(shell);

		// Assert
		Assert.That(row.Text, Is.EqualTo("Help"));
	}

	[Test]
	public void MenuItemTemplate_MenuItemOfAShellContent_BindsToTheMenuItem()
	{
		// Arrange
		var shell = new Shell()
			.MenuItemTemplate(new DataTemplate(static () => new Label().Bind(Label.TextProperty, static (MenuItem item) => item.Text)))
			.Items(CreateContent("start").MenuItems(new MenuItem().Text("Help")));

		// Act
		var row = CreateLastFlyoutRow(shell);

		// Assert
		Assert.That(row.Text, Is.EqualTo("Help"));
	}

	static Label CreateLastFlyoutRow(Shell shell)
	{
		var shellController = (IShellController)shell;
		var item = shellController.GenerateFlyoutGrouping().SelectMany(static group => group).Last();
		var row = (Label)shellController.GetFlyoutItemDataTemplate(item).CreateContent();
		row.BindingContext = item;

		return row;
	}

	static ShellContent CreateContent(string title) => new ShellContent().Title(title).Content(new ContentPage { Title = $"{title} page" });

	static ShellAppearance GetAppearance(Shell shell)
	{
		var observer = new AppearanceObserver();
		((IShellController)shell).AddAppearanceObserver(observer, shell.CurrentItem.CurrentItem);

		return observer.Appearance ?? throw new InvalidOperationException("The Shell has no appearance");
	}

	static Shell CreateShell()
	{
		var shell = new Shell { Items = { CreateContent("edit"), CreateContent("list") } };
		_ = new Window(shell);

		return shell;

		static ShellContent CreateContent(string route) => new() { Route = route, Content = new ContentPage() };
	}

	static string GetLocation(Shell shell) => shell.CurrentState.Location.OriginalString;

	sealed class DerivedShell : Shell;

	sealed class PageService;

	sealed class PageWithService(PageService service) : ContentPage
	{
		public PageService Service { get; } = service;
	}

	sealed class AppearanceObserver : IAppearanceObserver
	{
		public ShellAppearance? Appearance { get; private set; }

		public void OnAppearanceChanged(ShellAppearance appearance) => Appearance = appearance;
	}
}