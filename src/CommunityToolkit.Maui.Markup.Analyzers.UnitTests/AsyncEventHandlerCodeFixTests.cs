using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.AsyncEventHandlerSources;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.AsyncEventHandlerAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.AsyncEventHandlerCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class AsyncEventHandlerCodeFixTests
{
	static readonly string[] navigating = ["OnNavigating", "WebView.Navigating", "webView", "Navigating"];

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
	[TestCase("optionalView?.OnNavigating({|#0:async|} e => await SaveAsync());", "optionalView?.Invoke(webView => webView.Navigating += async (_, e) => await SaveAsync());")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} e => { e.Cancel = !Uri.TryCreate(e.Url, UriKind.Absolute, out _); await SaveAsync(); });", "Content = new WebView().Invoke(webView => webView.Navigating += async (sender, e) => { e.Cancel = !Uri.TryCreate(e.Url, UriKind.Absolute, out _); await SaveAsync(); });")]
	[TestCase("Content = new WebView().OnNavigating({|#0:async|} () => { await SaveAsync(); _ = ConfirmAsync(Title); });", "Content = new WebView().Invoke(webView => webView.Navigating += async (_, _) => { await SaveAsync(); _ = ConfirmAsync(Title); });")]
	public async Task Fix_HandlerThatSetsItsValueInTime_KeepsWhatItDoes(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments(navigating), CreatePage(fixedCall));
	}

	[TestCase("webView.OnNavigating({|#0:async|} e => e.Cancel = !await ConfirmAsync(e.Url));")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { if (!await ConfirmAsync(e.Url)) { e.Cancel = true; } });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => { await SaveAsync(); Cancel(e); });")]
	[TestCase("webView.OnNavigating({|#0:async|} e => await Dispatcher.DispatchAsync(() => e.Cancel = true));")]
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
			async void DecideLate(object? sender, WebNavigatingEventArgs e) => e.Cancel = !await ConfirmAsync(e.Url);
			async void DecideLateForEvent(WebNavigatingEventArgs @event) => @event.Cancel = !await ConfirmAsync(@event.Url);
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreatePage(call, members), Diagnostic().WithLocation(0).WithArguments(navigating));
	}

	[TestCase("webView.OnNavigating({|#0:OpenAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await OpenAsync(e));")]
	[TestCase("webView.OnNavigating({|#0:this.OpenInViewAsync|});", "webView.Invoke(webView => webView.Navigating += async (_, e) => await this.OpenInViewAsync(webView, e));")]
	public async Task Fix_MethodGroupThatReturnsTask_AwaitsIt(string call, string fixedCall)
	{
		// Arrange
		const string members = """
			async Task OpenAsync(WebNavigatingEventArgs e) { e.Cancel = true; await ConfirmAsync(e.Url); }
			async Task OpenInViewAsync(WebView view, WebNavigatingEventArgs e) { e.Cancel = true; await ConfirmAsync(e.Url); }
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

	[TestCase("window.OnBackgrounding(() => {|#0:optionalView?.EvaluateJavaScriptAsync(\"save()\") ?? Task.CompletedTask|});", "window.Invoke(window => window.Backgrounding += async (_, _) => await (optionalView?.EvaluateJavaScriptAsync(\"save()\") ?? Task.CompletedTask));")]
	[TestCase("window.OnBackgrounding(() => {|#0:IsBusy ? Task.CompletedTask : SaveAsync()|});", "window.Invoke(window => window.Backgrounding += async (_, _) => await (IsBusy ? Task.CompletedTask : SaveAsync()));")]
	[TestCase("window.OnBackgrounding(() => {|#0:Title switch { \"\" => Task.CompletedTask, _ => SaveAsync() }|});", "window.Invoke(window => window.Backgrounding += async (_, _) => await (Title switch { \"\" => Task.CompletedTask, _ => SaveAsync() }));")]
	public async Task Fix_LambdaThatChoosesATask_AwaitsTheChosenOne(string call, string fixedCall)
	{
		// Arrange
		var expected = Diagnostic().WithLocation(0).WithArguments("OnBackgrounding", "Window.Backgrounding", "window", "Backgrounding");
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
		await VerifyCodeFixAsync(page, [.. Enumerable.Range(0, 3).Select(static index => Diagnostic().WithLocation(index).WithArguments(navigating))], fixedPage);
	}
}