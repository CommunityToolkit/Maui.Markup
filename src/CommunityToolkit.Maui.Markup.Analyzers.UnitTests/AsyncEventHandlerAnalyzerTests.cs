using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.Maui.Controls;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.AsyncEventHandlerSources;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.AsyncEventHandlerAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.AsyncEventHandlerCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class AsyncEventHandlerAnalyzerTests
{
	// .NET MAUI ignores what such a handler sets, and nothing shows that while the app runs
	[Test]
	public void SupportedDiagnostics_AsyncEventHandler_IsAnErrorThatIsOnByDefault()
	{
		// Act
		var diagnostics = new AsyncEventHandlerAnalyzer().SupportedDiagnostics;

		// Assert
		Assert.That(diagnostics, Has.Length.EqualTo(1));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(diagnostics[0].Id, Is.EqualTo("MCTM011"));
			Assert.That(diagnostics[0].DefaultSeverity, Is.EqualTo(DiagnosticSeverity.Error));
			Assert.That(diagnostics[0].Category, Is.EqualTo("Usage"));
			Assert.That(diagnostics[0].IsEnabledByDefault, Is.True);
			// The error has to show up in the editor while the developer types, not only at the end of a build
			Assert.That(diagnostics[0].CustomTags, Does.Not.Contain(WellKnownDiagnosticTags.CompilationEnd));
			Assert.That(diagnostics[0].HelpLinkUri, Is.EqualTo("https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm011"));
		}
	}

	[Test]
	public async Task Analyze_AsyncHandler_MessageSaysWhyAndWhatToDo()
	{
		// Act & Assert
		await VerifyAnalyzerAsync(
			CreatePage("webView.OnNavigating({|#0:async|} e => e.Cancel = !await ConfirmAsync(e.Url));"),
			Diagnostic().WithLocation(0).WithMessage("Pass OnNavigating a handler that isn't async. .NET MAUI uses what a 'WebView.Navigating' handler sets as soon as the handler returns, and an async handler returns at its first await. If yours sets nothing after that, use '.Invoke(webView => webView.Navigating += ...)' instead."));
	}

	[TestCase("webView.OnNavigating({|#0:async|} e => { e.Cancel = true; await SaveAsync(); });")]
	[TestCase("webView.OnNavigating({|#0:async|} (e) => await SaveAsync());")]
	[TestCase("webView.OnNavigating({|#0:async|} () => await SaveAsync());")]
	[TestCase("webView.OnNavigating({|#0:async|} (view, e) => { e.Cancel = !await ConfirmAsync(e.Url); });")]
	[TestCase("webView.OnNavigating(static {|#0:async|} (_, _) => await Task.Delay(1));")]
	[TestCase("webView.OnNavigating((({|#0:async|} e => await SaveAsync())));")]
	[TestCase("webView.OnNavigating(handleNavigating: {|#0:async|} e => await SaveAsync());")]
	[TestCase("webView.OnNavigating({|#0:async|} e => e.Cancel = true);")]
	[TestCase("webView.OnNavigating(e => {|#0:ConfirmAsync(e.Url)|});")]
	[TestCase("webView.OnNavigating(() => {|#0:SaveValueAsync()|});")]
	[TestCase("webView.OnNavigating(() => {|#0:(Parent as BrowserPage)?.SaveValueAsync()|});")]
	[TestCase("webView.OnNavigating(() => {|#0:SaveAsync().ConfigureAwait(false)|});")]
	[TestCase("webView.OnNavigating(() => {|#0:Shell.Current?.GoToAsync(\"//login\")|});")]
	[TestCase("webView.OnNavigating({|#0:HandleNavigating|});")]
	[TestCase("webView.OnNavigating({|#0:this.RefreshLater|});")]
	[TestCase("webView.OnNavigating({|#0:HandleLocal|}); async void HandleLocal() => await SaveAsync();")]
	[TestCase("WebViewExtensions.OnNavigating(webView, {|#0:async|} e => await SaveAsync());")]
	[TestCase("optionalView?.OnNavigating({|#0:async|} e => await SaveAsync());")]
	[TestCase("Content = new WebView().Height(200).OnNavigating({|#0:async|} e => await SaveAsync()).Width(200);")]
	public async Task Analyze_AsyncHandlerForWebViewNavigating_Reports(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments("OnNavigating", "WebView.Navigating", "webView", "Navigating"));
	}

	// These methods await their handler
	[TestCase("shell.OnNavigating(async e => { var deferral = e.GetDeferral(); await SaveAsync(); deferral?.Complete(); });")]
	[TestCase("shell.OnNavigating(async () => await SaveAsync());")]
	[TestCase("shell.OnNavigated(async e => await SaveAsync());")]
	[TestCase("new SearchHandler().OnQueryChanged(async () => await SaveAsync());")]
	[TestCase("new SearchHandler().OnQueryChanged(async query => await ConfirmAsync(query ?? string.Empty));")]
	[TestCase("new SearchHandler().OnQueryChanged(query => ConfirmAsync(query ?? string.Empty));")]
	[TestCase("new SearchHandler().OnQueryChanged(async (searchHandler, query) => { await SaveAsync(); searchHandler.ItemsSource = new[] { query }; });")]
	[TestCase("new SearchHandler().OnQueryChanged(SaveAsync);")]
	[TestCase("new SearchHandler().OnQueryChanged(query => { }).OnFocused(async () => await SaveAsync());")]
	[TestCase("new Tab().OnAppearing(async () => await SaveAsync());")]
	public async Task Analyze_AsyncHandlerForShell_ReportsNothing(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call));
	}

	[TestCase("hybridWebView.OnWebResourceRequested({|#0:async|} e => await SaveAsync());", "OnWebResourceRequested", "HybridWebView.WebResourceRequested", "hybridWebView", "WebResourceRequested")]
	[TestCase("hybridWebView.OnWebViewInitializing({|#0:async|} e => await SaveAsync());", "OnWebViewInitializing", "HybridWebView.WebViewInitializing", "hybridWebView", "WebViewInitializing")]
	[TestCase("window.OnModalPopping({|#0:async|} e => await SaveAsync());", "OnModalPopping", "Window.ModalPopping", "window", "ModalPopping")]
	[TestCase("window.OnBackgrounding({|#0:async|} e => await SaveAsync());", "OnBackgrounding", "Window.Backgrounding", "window", "Backgrounding")]
	[TestCase("application.OnModalPopping({|#0:async|} e => await SaveAsync());", "OnModalPopping", "Application.ModalPopping", "application", "ModalPopping")]
	public async Task Analyze_AsyncHandlerForOtherEvent_NamesTheEvent(string call, params string[] arguments)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call), Diagnostic().WithLocation(0).WithArguments(arguments));
	}

	// The compiler reports these too, but it names Shell's method or says only that it can't convert a method group to Action
	[TestCase("webView.{|#1:OnNavigating|}({|#0:SaveAsync|});", "CS0311", 1)]
	[TestCase("webView.OnNavigating({|#0:DecideAsync|});", "CS1503", 0)]
	[TestCase("webView.OnNavigating({|#0:DecideForViewAsync|});", "CS1503", 0)]
	public async Task Analyze_MethodGroupThatReturnsTask_ExplainsTheCompilerError(string call, string compilerError, int compilerErrorLocation)
	{
		// Arrange
		const string members = """
			Task DecideAsync(WebNavigatingEventArgs e) => SaveAsync();
			async Task DecideForViewAsync(WebView view, WebNavigatingEventArgs e) => await SaveAsync();
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call, members), Diagnostic().WithLocation(0).WithArguments("OnNavigating", "WebView.Navigating", "webView", "Navigating"), DiagnosticResult.CompilerError(compilerError).WithLocation(compilerErrorLocation));
	}

	[TestCase("webView.OnNavigating(e => e.Cancel = true);")]
	[TestCase("webView.OnNavigating(e => { e.Cancel = true; RefreshLater(); });")]
	[TestCase("webView.OnNavigating(e => { e.Cancel = true; Dispatcher.Dispatch(async () => await SaveAsync()); });")]
	[TestCase("webView.OnNavigating(e => RefreshLater());")]
	[TestCase("Task? save = null; webView.OnNavigating(() => save = SaveAsync());")]
	[TestCase("webView.OnNavigating(Cancel);")]
	[TestCase("webView.OnNavigating(() => ConfirmAsync(\"\").Wait());")]
	[TestCase("webView.OnNavigated(async e => await SaveAsync());")]
	[TestCase("webView.OnNavigated(HandleNavigated); async void HandleNavigated() => await SaveAsync();")]
	[TestCase("shell.OnNavigating(async e => { if (!await ConfirmAsync(\"\")) e.Cancel(); });")]
	[TestCase("shell.OnNavigating(RefreshLater);")]
	[TestCase("button.OnClicked(async () => await SaveAsync()).OnClicked(SaveAsync).OnClicked(() => SaveAsync());")]
	[TestCase("webView.Invoke(webView => webView.Navigating += async (_, e) => { e.Cancel = true; await SaveAsync(); });")]
	[TestCase("webView.Navigating += HandleNavigating;")]
	[TestCase("new Switch().OnColor(null);")]
	public async Task Analyze_HandlerThatIsNotLate_ReportsNothing(string call)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(call));
	}

	[Test]
	public async Task Analyze_OnMethodOfTheApp_ReportsNothing()
	{
		// Arrange
		const string appExtensions = """

			static class AppExtensions
			{
				public static WebView OnNavigating(this WebView webView, Action<WebNavigatingEventArgs> handleNavigating) => webView;
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage("webView.OnNavigating(async e => await SaveAsync());") + appExtensions);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Analyze_TurkishCulture_ReportsTheSame(string culture)
	{
		// Arrange
		using var _ = new CultureScope(culture);

		// Act & Assert
		await VerifyCodeFixAsync(
			CreatePage("hybridWebView.OnWebViewInitializing({|#0:async|} () => await SaveAsync());"),
			Diagnostic().WithLocation(0).WithArguments("OnWebViewInitializing", "HybridWebView.WebViewInitializing", "hybridWebView", "WebViewInitializing"),
			CreatePage("hybridWebView.Invoke(hybridWebView => hybridWebView.WebViewInitializing += async (_, _) => await SaveAsync());"));
	}

	// The analyzer knows these events only by their missing async overloads, so a forgotten one would become a build error in apps
	[Test]
	public void OnEventMethods_WithoutAsyncOverload_AreTheEventsThatNeedTheirAnswerAtOnce()
	{
		// Act
		var events = typeof(ObjectExtensions).Assembly.GetExportedTypes()
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static method => method.Name.StartsWith("On", StringComparison.Ordinal) && method.GetParameters()[^1].ParameterType.IsSubclassOf(typeof(Delegate)))
			.GroupBy(static method => $"{method.DeclaringType!.Name}.{method.Name}")
			.Where(static overloads => overloads.All(static method => method.GetParameters()[^1].ParameterType.GetMethod("Invoke")!.ReturnType == typeof(void)))
			.Select(static overloads => overloads.Key);

		// Assert
		Assert.That(events, Is.EquivalentTo(new[]
		{
			"WebViewExtensions.OnNavigating",
			"HybridWebViewExtensions.OnWebResourceRequested",
			"HybridWebViewExtensions.OnWebViewInitializing",
			"WindowExtensions.OnModalPopping",
			"WindowExtensions.OnBackgrounding",
			"ApplicationExtensions.OnModalPopping"
		}));
	}

	sealed class CultureScope : IDisposable
	{
		readonly System.Globalization.CultureInfo previous = System.Globalization.CultureInfo.CurrentCulture, previousUI = System.Globalization.CultureInfo.CurrentUICulture;
		public CultureScope(string name) => System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = new(name);
		public void Dispose() { System.Globalization.CultureInfo.CurrentCulture = previous; System.Globalization.CultureInfo.CurrentUICulture = previousUI; }
	}
}