using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ShellExtensionsTests : BaseMarkupTestFixture
{
	// A deferral that never completes must fail its test, not stop the whole run
	static readonly TimeSpan navigationTimeout = TimeSpan.FromSeconds(10);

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

	static IEnumerable<TestCaseData<Func<Shell, Task, Shell>>> AsyncOverloads =>
	[
		new TestCaseData<Func<Shell, Task, Shell>>(static (shell, handledTask) => shell.OnNavigating(() => handledTask)).SetArgDisplayNames("no parameters"),
		new TestCaseData<Func<Shell, Task, Shell>>(static (shell, handledTask) => shell.OnNavigating(e => handledTask)).SetArgDisplayNames("args"),
		new TestCaseData<Func<Shell, Task, Shell>>(static (shell, handledTask) => shell.OnNavigating((navigatingShell, e) => navigatingShell == shell ? handledTask : Task.CompletedTask)).SetArgDisplayNames("sender and args")
	];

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

	static Shell CreateShell()
	{
		var shell = new Shell { Items = { CreateContent("edit"), CreateContent("list") } };
		_ = new Window(shell);

		return shell;

		static ShellContent CreateContent(string route) => new() { Route = route, Content = new ContentPage() };
	}

	static string GetLocation(Shell shell) => shell.CurrentState.Location.OriginalString;
}