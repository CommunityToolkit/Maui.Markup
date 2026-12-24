using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.AsyncEventHandlerSources;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.AsyncEventHandlerAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.AsyncEventHandlerCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class AsyncEventHandlerCodeFixTests
{
	static readonly string[] navigating = ["OnNavigating", "WebView.Navigating", "webView", "Navigating"];
	static readonly string[] backgrounding = ["OnBackgrounding", "Window.Backgrounding", "window", "Backgrounding"];
	static readonly string[] modalPopping = ["OnModalPopping", "Window.ModalPopping", "window", "ModalPopping"];

	[TestCase("this.webView.OnNavigating({|#0:async|} e => { e.Cancel = true; });", "this.webView.OnNavigating(e => { e.Cancel = true; });")]
	[TestCase("webView.OnNavigating(static {|#0:async|} (_, e) => e.Cancel = true);", "webView.OnNavigating(static (_, e) => e.Cancel = true);")]
	[TestCase("Task? save = null; webView.OnNavigating({|#0:async|} () => save = SaveAsync());", "Task? save = null; webView.OnNavigating(() => save = SaveAsync());")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} e => { e.Cancel = true; await SaveAsync(); }).Height(200);", "Content = new WebView().Invoke(webView => webView.Navigating += async (_, e) => { e.Cancel = true; await SaveAsync(); }).Height(200);")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} (e) => { e.Cancel = true; await ConfirmAsync(e.Url); Title = e.Url; });", "Content = new WebView().Invoke(webView => webView.Navigating += async (_, e) => { e.Cancel = true; await ConfirmAsync(e.Url); Title = e.Url; });")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} (view, e) => { e.Cancel = true; await view.EvaluateJavaScriptAsync(e.Url); });", "Content = new WebView().Invoke(view => view.Navigating += async (_, e) => { e.Cancel = true; await view.EvaluateJavaScriptAsync(e.Url); });")]
	[TestCase("Content = new WebView().OnNavigating(static {|#0:async|} (view, _) => await view.EvaluateJavaScriptAsync(\"stop()\"));", "Content = new WebView().Invoke(static view => view.Navigating += async (_, _) => await view.EvaluateJavaScriptAsync(\"stop()\"));")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} () => await webView.EvaluateJavaScriptAsync(\"stop()\"));", "Content = new WebView().Invoke(webView1 => webView1.Navigating += async (_, _) => await webView.EvaluateJavaScriptAsync(\"stop()\"));")]
	[TestCase("Content = new WebView().OnNavigating(() => {|#0:SaveAsync()|});", "Content = new WebView().Invoke(webView => webView.Navigating += async (_, _) => await SaveAsync());")]
	[TestCase("Content = new WebView().OnNavigating(e => {|#0:ConfirmAsync(e.Url)|});", "Content = new WebView().Invoke(webView => webView.Navigating += async (_, e) => await ConfirmAsync(e.Url));")]
	[TestCase("Content = new WebView().OnNavigating({|#0:HandleNavigating|});", "Content = new WebView().Invoke(webView => webView.Navigating += HandleNavigating);")]
	[TestCase("Content = new WebView().OnNavigating({|#0:RefreshLater|});", "Content = new WebView().Invoke(webView => webView.Navigating += (_, _) => RefreshLater());")]
	[TestCase("Content = new WebView().OnNavigating({|#0:HandleLocal|}); async void HandleLocal(WebView view, WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }", "Content = new WebView().Invoke(webView => webView.Navigating += (_, e) => HandleLocal(webView, e)); async void HandleLocal(WebView view, WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }")]
	[TestCase("Content = new WebView().OnNavigating({|#0:HandleForSender|}); async void HandleForSender(object sender, WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }", "Content = new WebView().Invoke(webView => webView.Navigating += (_, e) => HandleForSender(webView, e)); async void HandleForSender(object sender, WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} e => { e.Cancel = true; foreach (var _ in Navigation.ModalStack) { await ConfirmAsync(e.Url); } });", "Content = new WebView().Invoke(webView => webView.Navigating += async (sender, e) => { e.Cancel = true; foreach (var _ in Navigation.ModalStack) { await ConfirmAsync(e.Url); } });")]
	[TestCase("optionalView?.OnNavigating({|#0:async|} e => await SaveAsync());", "optionalView?.Invoke(webView => webView.Navigating += async (_, e) => await SaveAsync());")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} e => { e.Cancel = !Uri.TryCreate(e.Url, UriKind.Absolute, out _); await SaveAsync(); });", "Content = new WebView().Invoke(webView => webView.Navigating += async (sender, e) => { e.Cancel = !Uri.TryCreate(e.Url, UriKind.Absolute, out _); await SaveAsync(); });")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} () => { await SaveAsync(); _ = ConfirmAsync(Title); });", "Content = new WebView().Invoke(webView => webView.Navigating += async (_, _) => { await SaveAsync(); _ = ConfirmAsync(Title); });")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} e => { var uri = new Uri(e.Url); e.Cancel = true; await ConfirmAsync(uri.ToString()); });", "Content = new WebView().Invoke(webView => webView.Navigating += async (_, e) => { var uri = new Uri(e.Url); e.Cancel = true; await ConfirmAsync(uri.ToString()); });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { e.Cancel = true; Dispatcher.Dispatch(async () => await ConfirmAsync(e.Url)); });", "webView.OnNavigating(e => { e.Cancel = true; Dispatcher.Dispatch(async () => await ConfirmAsync(e.Url)); });")]
	[TestCase("webView.OnNavigating({|#0:async|} (_, _) => Dispatcher.Dispatch(() => _ = SaveAsync()));", "webView.OnNavigating((_, _) => Dispatcher.Dispatch(() => _ = SaveAsync()));")]
	public async Task Fix_HandlerThatSetsItsValueInTime_KeepsWhatItDoes(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments(navigating), CreatePage(fixedCall));
	}

	[TestCase("webView.OnNavigating({|#0:async|} e => e.Cancel = !await ConfirmAsync(e.Url));")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { if (!await ConfirmAsync(e.Url)) { e.Cancel = true; } });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { await SaveAsync(); Cancel(e); });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => await Dispatcher.DispatchAsync(() => e.Cancel = true));")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { void Decide() => e.Cancel = true; await SaveAsync(); Decide(); });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { var decideTask = DecideAsync(e); await SaveAsync(); await decideTask; });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { var decideTask = DecideValueAsync(e); await SaveAsync(); await decideTask; });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { foreach (var page in Navigation.ModalStack) { if (page.IsBusy) { e.Cancel = true; } await SaveAsync(); } });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { do { e.Cancel = IsBusy; } while (await ConfirmAsync(e.Url)); });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { Dispatcher.Dispatch(async () => { if (!await ConfirmAsync(e.Url)) { e.Cancel = true; } }); });")]
	[TestCase("webView.OnNavigating(e => {|#0:DecideAsync(e)|});")]
	[TestCase("webView.OnNavigating({|#0:DecideLate|});")]
	[TestCase("webView.OnNavigating({|#0:DecideLateForEvent|});")]
	[TestCase("webView.OnNavigating(() => {|#0:Shell.Current?.GoToAsync(\"//login\")|});")]
	[TestCase("WebViewExtensions.OnNavigating(webView, {|#0:async|} e => await SaveAsync());")]
	public async Task Fix_WouldLoseTheValueOrThrow_IsNotOffered(string call)
	{
		// Arrange
		const string members = """
			async Task DecideAsync(WebNavigatingEventArgs e) => e.Cancel = !await ConfirmAsync(e.Url);
			async ValueTask DecideValueAsync(WebNavigatingEventArgs e) => e.Cancel = !await ConfirmAsync(e.Url);
			async void DecideLate(object? sender, WebNavigatingEventArgs e) => e.Cancel = !await ConfirmAsync(e.Url);
			async void DecideLateForEvent(WebNavigatingEventArgs @event) => @event.Cancel = !await ConfirmAsync(@event.Url);
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreatePage(call, members), Diagnostic().WithLocation(0).WithArguments(navigating));
	}

	[TestCase("hybridWebView.OnWebResourceRequested({|#0:async|} e => { if (Array.Exists(new[] { \"/api\", \"/images\" }, route => e.Uri.AbsolutePath.StartsWith(route, StringComparison.Ordinal))) { e.Handled = true; e.SetResponse(404, \"Not Found\"); } });", "hybridWebView.OnWebResourceRequested(e => { if (Array.Exists(new[] { \"/api\", \"/images\" }, route => e.Uri.AbsolutePath.StartsWith(route, StringComparison.Ordinal))) { e.Handled = true; e.SetResponse(404, \"Not Found\"); } });")]
	[TestCase("hybridWebView.OnWebResourceRequested({|#0:async|} e => { e.Handled = true; e.SetResponse(404, \"Not Found\"); Dispatcher.Dispatch(() => Title = e.Uri.ToString()); });", "hybridWebView.OnWebResourceRequested(e => { e.Handled = true; e.SetResponse(404, \"Not Found\"); Dispatcher.Dispatch(() => Title = e.Uri.ToString()); });")]
	public async Task Fix_NestedFunctionThatOnlyReadsTheUri_RemovesAsync(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments("OnWebResourceRequested", "HybridWebView.WebResourceRequested", "hybridWebView", "WebResourceRequested"), CreatePage(fixedCall));
	}

	[TestCase("window.OnBackgrounding({|#0:async|} e => { await SaveAsync(); e.State[\"title\"] = Title; });")]
	[TestCase("window.OnBackgrounding({|#0:async|} e => { var state = e.State; await SaveAsync(); state[\"title\"] = Title; });")]
	public async Task Fix_WouldLoseTheState_IsNotOffered(string call)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments(backgrounding));
	}

	[Test]
	public async Task Fix_StateIsSavedBeforeTheAwait_KeepsWhatItDoes()
	{
		// Arrange
		const string call = "window.OnBackgrounding({|#0:async|} e => { var state = e.State; state[\"title\"] = Title; await SaveAsync(); });";
		const string fixedCall = "window.Invoke(window => window.Backgrounding += async (_, e) => { var state = e.State; state[\"title\"] = Title; await SaveAsync(); });";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments(backgrounding), CreatePage(fixedCall));
	}

	[TestCase("var page = e.Modal; e.Cancel = true; if (await page.DisplayAlertAsync(\"Discard changes?\", \"\", \"Discard\", \"Stay\")) { await page.Navigation.PopModalAsync(); }")]
	[TestCase("e.Cancel = true; if (await ConfirmAsync(\"Discard changes?\")) { await e.Modal.Navigation.PopModalAsync(); }")]
	public async Task Fix_ModalPageIsUsedAfterTheAwait_KeepsWhatItDoes(string body)
	{
		// Arrange
		var call = $"window.OnModalPopping({{|#0:async|}} e => {{ {body} }});";
		var fixedCall = $"window.Invoke(window => window.ModalPopping += async (_, e) => {{ {body} }});";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments(modalPopping), CreatePage(fixedCall));
	}

	// On another platform the hidden code can await, or set the value after the await
	[TestCase("webView.OnNavigating({|#0:async|} e =>\n{\n\te.Cancel = true;\n#if ANDROID\n\tawait SaveAsync();\n#endif\n});")]
	[TestCase("webView.OnNavigating({|#0:async|} e =>\n{\n\tawait SaveAsync();\n#if ANDROID\n\te.Cancel = true;\n#endif\n});")]
	[TestCase("webView.OnNavigating({|#0:HandleForPlatform|});")]
	[TestCase("webView.OnNavigating(\n#if ANDROID\n\te => e.Cancel = true\n#else\n\t{|#0:async|} e => await SaveAsync()\n#endif\n);")]
	public async Task Fix_HandlerWithCodeForAnotherPlatform_IsNotOffered(string call)
	{
		// Arrange
		const string members = "async void HandleForPlatform(WebNavigatingEventArgs e)\n{\n\tawait SaveAsync();\n#if ANDROID\n\te.Cancel = true;\n#endif\n}";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreatePage(call, members), Diagnostic().WithLocation(0).WithArguments(navigating));
	}

	[TestCase("webView.OnNavigating({|#0:async|} e =>\n{\n#pragma warning disable CS0618\n\te.Cancel = IsBusy;\n#pragma warning restore CS0618\n\tawait SaveAsync();\n});", "webView.Invoke(webView => webView.Navigating += async (_, e) =>\n{\n#pragma warning disable CS0618\n\te.Cancel = IsBusy;\n#pragma warning restore CS0618\n\tawait SaveAsync();\n});")]
	[TestCase("webView.OnNavigating({|#0:HandleInRegion|});", "webView.Invoke(webView => webView.Navigating += HandleInRegion);")]
	[TestCase("webView.OnNavigating({|#0:HandleBelowPlatformCode|});", "webView.Invoke(webView => webView.Navigating += HandleBelowPlatformCode);")]
	public async Task Fix_HandlerWithoutCodeForAnotherPlatform_KeepsWhatItDoes(string call, string fixedCall)
	{
		// Arrange
		const string members = """
			#region Event handlers
			async void HandleInRegion(object? sender, WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }
			#endregion
			#if ANDROID
			void ShowToast() { }
			#endif
			async void HandleBelowPlatformCode(object? sender, WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(call, members), Diagnostic().WithLocation(0).WithArguments(navigating), CreatePage(fixedCall, members));
	}

	[TestCase("webView.OnNavigating({|#0:OpenAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await OpenAsync(e));")]
	[TestCase("webView.OnNavigating({|#0:this.OpenInViewAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await this.OpenInViewAsync(webView, e));")]
	[TestCase("webView.OnNavigating({|#0:StoreAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, _) => await StoreAsync());")]
	[TestCase("webView.OnNavigating({|#0:LogAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, _) => await LogAsync());")]
	[TestCase("webView.OnNavigating({|#0:OpenOrCloseAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await OpenOrCloseAsync(e));")]
	[TestCase("var e = this; webView.OnNavigating({|#0:e.OpenAsync|});", "var e = this; webView.Invoke(webView => webView.Navigating += async (_, e1) => await e.OpenAsync(e1));")]
	[TestCase("webView.OnNavigating({|#0:OpenOutsideAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await OpenOutsideAsync(e));")]
	[TestCase("webView.OnNavigating({|#0:SaveDraftAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, _) => await SaveDraftAsync());")]
	[TestCase("webView.OnNavigating({|#0:BlockAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await BlockAsync(e));")]
	[TestCase("webView.OnNavigating({|#0:OpenForSenderAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await OpenForSenderAsync(webView, e));")]
	public async Task Fix_MethodGroupThatReturnsTask_AwaitsIt(string call, string fixedCall)
	{
		// Arrange
		const string members = """
			async Task OpenAsync(WebNavigatingEventArgs e) { e.Cancel = true; await ConfirmAsync(e.Url); }
			async Task OpenForSenderAsync(object? sender, WebNavigatingEventArgs e) { e.Cancel = true; await ConfirmAsync(e.Url); }
			async Task OpenInViewAsync(WebView view, WebNavigatingEventArgs e) { e.Cancel = true; await ConfirmAsync(e.Url); }
			async Task OpenOrCloseAsync(WebNavigatingEventArgs? e = null) { if (e is not null) { e.Cancel = true; } await SaveAsync(); }
			Task StoreAsync(System.Threading.CancellationToken token = default) => SaveAsync();
			Task LogAsync(object? parameter = null, bool isDetailed = false) => SaveAsync();
			Task OpenOutsideAsync(WebNavigatingEventArgs e) { if (e.Url is "") { return Task.CompletedTask; } e.Cancel = true; return ConfirmAsync(e.Url); }
			Task SaveDraftAsync(string draft) => SaveAsync();
			Task SaveDraftAsync() => SaveAsync();
			Task BlockAsync() => SaveAsync();
			async Task BlockAsync(WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }
			""";
		var test = new Test
		{
			TestCode = CreatePage(call, members),
			FixedCode = CreatePage(fixedCall, members),
			// The testing library expects the compiler's error, which the fix also removes, in the fixed code too
			CompilerDiagnostics = CompilerDiagnostics.None
		};
		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithArguments(navigating));

		// Act & Assert
		await test.RunAsync();
		await VerifyAnalyzerAsync(CreatePage(fixedCall, members));
	}

	[TestCase("webView.OnNavigating({|#0:ReloadAsync|});")]
	[TestCase("webView.OnNavigating({|#0:navigationRules.DecideAsync|});")]
	[TestCase("webView.OnNavigating({|#0:DecideOutsideAsync|});")]
	[TestCase("webView.OnNavigating({|#0:DecideOrSaveAsync|});")]
	public async Task Fix_MethodGroupWithoutASafeFix_IsNotOffered(string call)
	{
		// Arrange
		const string members = """
			readonly INavigationRules navigationRules = null!;
			interface INavigationRules { Task DecideAsync(WebNavigatingEventArgs e); }
			Task ReloadAsync(WebView view) => SaveAsync();
			Task DecideOutsideAsync(WebNavigatingEventArgs e) { Title = e.Url; return e.Url switch { "" => SaveAsync(), _ => navigationRules.DecideAsync(e) }; }
			Task DecideOrSaveAsync() => SaveAsync();
			async Task DecideOrSaveAsync(WebNavigatingEventArgs e) => e.Cancel = !await ConfirmAsync(e.Url);
			""";
		var test = new Test
		{
			TestCode = CreatePage(call, members),
			FixedCode = CreatePage(call, members),
			CompilerDiagnostics = CompilerDiagnostics.None
		};
		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithArguments(navigating));

		// Act & Assert
		await test.RunAsync();
	}

	[Test]
	public async Task Fix_HandlerInAnotherFile_ReadsItThere()
	{
		// Arrange
		const string members = "readonly BrowserViewModel viewModel = new();";
		const string viewModel = """
			using System.Threading.Tasks;
			using Microsoft.Maui.Controls;

			class BrowserViewModel
			{
				public string Url { get; private set; } = "";
				public async void HandleNavigating(WebNavigatingEventArgs e) { e.Cancel = true; await Task.Yield(); Url = e.Url; }
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(
			CreatePage("webView.OnNavigating({|#0:viewModel.HandleNavigating|});", members), viewModel,
			Diagnostic().WithLocation(0).WithArguments(navigating),
			CreatePage("webView.Invoke(webView => webView.Navigating += (_, e) => viewModel.HandleNavigating(e));", members));
	}

	// An editor has the code of a project reference, but the page's compilation can't read it
	[Test]
	public async Task FixAll_HandlersInAnotherProject_FixesTheOthers()
	{
		// Arrange
		const string projectName = "ViewModels";
		const string members = "readonly BrowserViewModel viewModel = new();";
		const string viewModel = """
			using System.Threading;
			using System.Threading.Tasks;
			using Microsoft.Maui.Controls;

			public class BrowserViewModel
			{
				public Task SaveAsync(CancellationToken token = default) => Task.CompletedTask;
				public async Task DecideAsync(WebNavigatingEventArgs e) { await Task.Yield(); e.Cancel = true; }
			}
			""";
		var test = new Test
		{
			TestCode = CreatePage("webView.OnNavigating({|#0:viewModel.DecideAsync|}).OnNavigating({|#1:viewModel.SaveAsync|}).OnNavigating({|#2:async|} () => await SaveAsync());", members),
			FixedCode = CreatePage("webView.OnNavigating({|#0:viewModel.DecideAsync|}).Invoke(webView => webView.Navigating += async (_, _) => await viewModel.SaveAsync()).Invoke(webView => webView.Navigating += async (_, _) => await SaveAsync());", members),
			CompilerDiagnostics = CompilerDiagnostics.None
		};
		foreach (var state in new[] { test.TestState, test.FixedState })
		{
			var project = state.AdditionalProjects[projectName];
			project.Sources.Add(viewModel);
			project.AdditionalReferences.AddRange(test.TestState.AdditionalReferences);
			state.AdditionalProjectReferences.Add(projectName);
		}

		test.ExpectedDiagnostics.AddRange(Enumerable.Range(0, 3).Select(static index => Diagnostic().WithLocation(index).WithArguments(navigating)));
		test.FixedState.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithArguments(navigating));

		// Act & Assert
		await test.RunAsync();
	}

	[TestCase("window.OnBackgrounding(() => {|#0:optionalView?.EvaluateJavaScriptAsync(\"save()\") ?? Task.CompletedTask|});", "window.Invoke(window => window.Backgrounding += async (_, _) => await (optionalView?.EvaluateJavaScriptAsync(\"save()\") ?? Task.CompletedTask));")]
	[TestCase("window.OnBackgrounding(() => {|#0:IsBusy ? Task.CompletedTask : SaveAsync()|});", "window.Invoke(window => window.Backgrounding += async (_, _) => await (IsBusy ? Task.CompletedTask : SaveAsync()));")]
	[TestCase("window.OnBackgrounding(() => {|#0:Title switch { \"\" => Task.CompletedTask, _ => SaveAsync() }|});", "window.Invoke(window => window.Backgrounding += async (_, _) => await (Title switch { \"\" => Task.CompletedTask, _ => SaveAsync() }));")]
	public async Task Fix_LambdaThatChoosesATask_AwaitsTheChosenOne(string call, string fixedCall)
	{
		// Arrange
		var expected = Diagnostic().WithLocation(0).WithArguments(backgrounding);
		var test = new Test
		{
			TestCode = CreatePage(call),
			FixedCode = CreatePage(fixedCall),
			// The testing library expects the compiler's error, which the fix also removes, in the fixed code too
			CompilerDiagnostics = CompilerDiagnostics.None
		};
		test.ExpectedDiagnostics.Add(expected);

		// Act & Assert
		await test.RunAsync();
		await VerifyAnalyzerAsync(CreatePage(fixedCall));
	}

	[Test]
	public async Task Fix_AsyncLambdaWithoutItsAwait_AddsTheAwait()
	{
		// Arrange
		const string call = "webView.OnNavigating({|#0:async|} e => ConfirmAsync(e.Url));";
		const string fixedCall = "webView.Invoke(webView => webView.Navigating += async (_, e) => await ConfirmAsync(e.Url));";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments(navigating), CreatePage(fixedCall));
	}

	[Test]
	public async Task Fix_HandlerOverSeveralLines_KeepsItsLayoutAndComments()
	{
		// Arrange
		var page = CreatePage("""
			Content = new WebView()
						.Height(200)
						.OnNavigating({|#0:async|} e =>
						{
							// The store opens in its own app
							e.Cancel = true;
							await SaveAsync();
						})
						.Width(200); // px
			""");
		var fixedPage = CreatePage("""
			Content = new WebView()
						.Height(200)
						.Invoke(webView => webView.Navigating += async (_, e) =>
						{
							// The store opens in its own app
							e.Cancel = true;
							await SaveAsync();
						})
						.Width(200); // px
			""");

		// Act & Assert
		await VerifyCodeFixAsync(page, Diagnostic().WithLocation(0).WithArguments(navigating), fixedPage);
	}

	[Test]
	public async Task FixAll_SeveralHandlers_FixesEach()
	{
		// Arrange
		var page = CreatePage("new WebView().OnNavigating({|#0:async|} e => await SaveAsync()).OnNavigating({|#1:HandleNavigating|}); webView.OnNavigating({|#2:async|} () => await SaveAsync());");
		var fixedPage = CreatePage("new WebView().Invoke(webView => webView.Navigating += async (_, e) => await SaveAsync()).Invoke(webView => webView.Navigating += HandleNavigating); webView.Invoke(webView => webView.Navigating += async (_, _) => await SaveAsync());");

		// Act & Assert
		// The testing library skips its Fix All check when there is no provider
		Assert.That(new AsyncEventHandlerCodeFixProvider().GetFixAllProvider(), Is.Not.Null);
		await VerifyCodeFixAsync(page, [.. Enumerable.Range(0, 3).Select(static index => Diagnostic().WithLocation(index).WithArguments(navigating))], fixedPage);
	}
}