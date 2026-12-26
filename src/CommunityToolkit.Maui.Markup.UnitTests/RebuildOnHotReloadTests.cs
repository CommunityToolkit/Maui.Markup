using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Text;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class RebuildOnHotReloadTests : BaseTestFixture
{
	readonly List<MauiApp> mauiApps = [];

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

		foreach (var mauiApp in mauiApps)
		{
			mauiApp.Dispose();
		}

		mauiApps.Clear();
		base.TearDown();
	}

	[Test]
	public void EveryPageAndViewInAWindow_IsRebuiltOnce()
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
		navigationPage.Navigation.PushAsync(pushedPage, false);
		window.Navigation.PushModalAsync(modalPage, false);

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
	}

	[Test]
	public void ChildThatBuildReplaces_IsNotRebuilt_AndItsReplacementIsNotBuiltAgain()
	{
		// Arrange
		var oldChild = new RebuildableView();
		var newChild = new RebuildableView();
		var page = new RebuildablePage { Content = oldChild };
		page.OnBuild = () => page.Content = newChild;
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

	[Test]
	public void ChildThatBuildUsesAgain_IsRebuiltOnce()
	{
		// Arrange
		var child = new RebuildableView();
		var page = new RebuildablePage { Content = new Grid { Children = { child } } };
		page.OnBuild = () =>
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
		((IPageController)page).SendAppearing();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountWhileClosed, Is.EqualTo(1));
			Assert.That(page.BuildCount, Is.EqualTo(2));
			Assert.That(buildCountWhenAppearing, Is.EqualTo(2));
		});
	}

	[Test]
	public void PageCreatedAfterTheEdit_IsNotRebuilt()
	{
		// Arrange
		var window = OpenWindow(new ContentPage());
		ApplyHotReload();
		var page = new RebuildablePage();

		// Act
		window.Page = page;

		// Assert
		Assert.That(page.BuildCount, Is.Zero);
	}

	[Test]
	public void ShellPages_CurrentPushedAndOpenedTabs_AreRebuilt_AndATabNeverOpenedIsNotCreated()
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
		var firstShownPage = ShowTab(shell, firstTab);
		var secondShownPage = ShowTab(shell, secondTab);
		shell.Navigation.PushAsync(pushedPage, false);
		Assume.That(firstShownPage, Is.SameAs(firstTabPage));
		Assume.That(secondShownPage, Is.SameAs(secondTabPage));
		Assume.That(shell.CurrentPage, Is.SameAs(pushedPage));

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
	public void PageThatDoesNotImplementTheInterface_KeepsItsContent_WhileItsViewIsRebuilt()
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
	public void WindowThatImplementsTheInterface_IsRebuilt()
	{
		// Arrange
		var window = new RebuildableWindow(new ContentPage());
		OpenWindow(window);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(window.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void ShellThatImplementsTheInterface_IsRebuilt()
	{
		// Arrange
		var shell = new RebuildableShell();
		shell.Items.Add(new ShellContent { Content = new ContentPage() });
		OpenWindow(shell);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(shell.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void ApplicationThatImplementsTheInterface_IsRebuilt()
	{
		// Arrange
		var application = new RebuildableApplication();
		Application.Current = application;

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(application.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void ExplicitImplementationInAnAbstractBasePage_IsRebuilt()
	{
		// Arrange
		var page = new ExplicitlyRebuildablePage();
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void ViewThatAReturningPageUsesAgain_IsRebuiltOnce()
	{
		// Arrange
		var view = new RebuildableView();
		var page = new RebuildablePage { Content = new Grid { Children = { view } } };
		page.OnBuild = () =>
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
		StartApplicationWith(hotReloadHandler);
		OpenWindow(new ContentPage { Content = new VerticalStackLayout { Children = { throwingView, nextView } } });
		using var log = new RecordingTraceListener();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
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
		var hotReloadHandler = new RecordingHotReloadHandler { OnReload = static () => throw new InvalidOperationException(exceptionMessage) };
		StartApplicationWith(hotReloadHandler);
		using var log = new RecordingTraceListener();

		// Act & Assert
		Assert.That(() => ApplyHotReload(), Throws.Nothing);
		Assert.Multiple(() =>
		{
			Assert.That(log.Text, Does.Contain($"{typeof(RecordingHotReloadHandler)} threw an exception after a Hot Reload"));
			Assert.That(log.Text, Does.Contain(exceptionMessage));
		});
	}

	[Test]
	public void OnHotReload_RunsAfterTheRebuilds_AndGetsTheChangedTypes()
	{
		// Arrange
		var page = new RebuildablePage();
		var buildCountWhenReloading = 0;
		var hotReloadHandler = new RecordingHotReloadHandler { OnReload = () => buildCountWhenReloading = page.BuildCount };
		StartApplicationWith(hotReloadHandler);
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
		StartApplicationWith(hotReloadHandler);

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
		var hotReloadHandler = new RecordingHotReloadHandler();
		StartApplicationWith(hotReloadHandler);
		var view = new RebuildableView();
		var page = new RebuildablePage { Content = view };
		OpenWindow(page);
		dispatcher.QueuedActions.Clear();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(dispatcher.QueuedActions, Has.Count.EqualTo(1));
			Assert.That(page.BuildCount, Is.Zero);
			Assert.That(view.BuildCount, Is.Zero);
			Assert.That(hotReloadHandler.ReceivedTypes, Is.Empty);
		});

		// Act
		dispatcher.QueuedActions.Dequeue().Invoke();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.BuildCount, Is.EqualTo(1));
			Assert.That(view.BuildCount, Is.EqualTo(1));
			Assert.That(hotReloadHandler.ReceivedTypes, Has.Count.EqualTo(1));
		});
	}

	[Test]
	public void EditBeforeThereIsAnApplication_DoesNothing()
	{
		// Arrange
		var hotReloadHandler = new RecordingHotReloadHandler();
		StartApplicationWith(hotReloadHandler);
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
		var handlerType = typeof(IRebuildOnHotReload).Assembly.GetCustomAttribute<MetadataUpdateHandlerAttribute>()?.HandlerType;
		var updateApplication = handlerType?.GetMethod("UpdateApplication", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public, [typeof(Type[])]);
		Assume.That(updateApplication, Is.Not.Null);
		updateApplication?.Invoke(null, [types]);
	}

	// The handler is resolved from the services of the running application, so the application is built again with it registered
	void StartApplicationWith(ICommunityToolkitHotReloadHandler hotReloadHandler)
	{
		var appBuilder = MauiApp.CreateBuilder()
			.UseMauiCommunityToolkit()
			.UseMauiApp<MockApplication>();
		appBuilder.Services.AddSingleton(hotReloadHandler);

		var mauiApp = appBuilder.Build();
		mauiApps.Add(mauiApp);

		var application = (MockApplication)mauiApp.Services.GetRequiredService<IApplication>();
		var applicationHandler = new ApplicationHandlerStub();
		application.Handler = applicationHandler;
		applicationHandler.SetMauiContext(new HandlersContextStub(mauiApp.Services));

		IPlatformApplication.Current = application;
	}

	static Page? ShowTab(Shell shell, ShellContent tab)
	{
		shell.CurrentItem = tab;
		// The platform renderer creates the page of a tab when it shows it
		((IShellContentController)tab).GetOrCreateContent();
		return shell.CurrentPage;
	}

	sealed class RebuildablePage : ContentPage, IRebuildOnHotReload
	{
		public Action OnBuild { get; set; } = static () => { };

		public int BuildCount { get; private set; }

		public void Build()
		{
			BuildCount++;
			OnBuild();
		}
	}

	sealed class RebuildableView : ContentView, IRebuildOnHotReload
	{
		public int BuildCount { get; private set; }

		public void Build() => BuildCount++;
	}

	sealed class ThrowingView : ContentView, IRebuildOnHotReload
	{
		public const string ExceptionMessage = "Build failed";

		public void Build() => throw new InvalidOperationException(ExceptionMessage);
	}

	sealed class RebuildableWindow(Page page) : Window(page), IRebuildOnHotReload
	{
		public int BuildCount { get; private set; }

		public void Build() => BuildCount++;
	}

	sealed class RebuildableShell : Shell, IRebuildOnHotReload
	{
		public int BuildCount { get; private set; }

		public void Build() => BuildCount++;
	}

	sealed class RebuildableApplication : Application, IRebuildOnHotReload
	{
		public int BuildCount { get; private set; }

		public void Build() => BuildCount++;
	}

	abstract class ExplicitlyRebuildableBasePage : ContentPage, IRebuildOnHotReload
	{
		void IRebuildOnHotReload.Build() => CreateContent();

		protected abstract void CreateContent();
	}

	sealed class ExplicitlyRebuildablePage : ExplicitlyRebuildableBasePage
	{
		public int BuildCount { get; private set; }

		protected override void CreateContent() => BuildCount++;
	}

	sealed class RecordingHotReloadHandler : ICommunityToolkitHotReloadHandler
	{
		public Action OnReload { get; init; } = static () => { };

		public List<IReadOnlyList<Type>> ReceivedTypes { get; } = [];

		public void OnHotReload(IReadOnlyList<Type> types)
		{
			ReceivedTypes.Add(types);
			OnReload();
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

	sealed class QueueingDispatcher : IDispatcherProvider, IDispatcher
	{
		public Queue<Action> QueuedActions { get; } = new();

		public bool IsDispatchRequired => true;

		public IDispatcher GetForCurrentThread() => this;

		public bool Dispatch(Action action)
		{
			QueuedActions.Enqueue(action);
			return true;
		}

		public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();

		public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
	}
}
