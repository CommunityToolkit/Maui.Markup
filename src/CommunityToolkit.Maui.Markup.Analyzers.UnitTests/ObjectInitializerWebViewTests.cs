using System.Reflection;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>MCTM007 and its fix for <see cref="WebView"/>, its sources and <see cref="HybridWebView"/>.</summary>
[TestFixture]
public class ObjectInitializerWebViewTests
{
	const string controls =
		"""
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		[assembly: GenerateMarkupExtensions(typeof(Player))]

		public class Browser : WebView;

		public class AddressBrowser : WebView
		{
			public new string Source { get; set; } = "";
		}

		public class Player : ContentView
		{
			public string Source { get; set; } = "";
		}
		""";

	const string webViews =
		"""
		using System;
		using System.Net;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		public static class Views
		{
			static readonly CookieContainer cookies = new();

			public static WebView Account() => new WebView
			{
				Source = "https://example.com/account",
				UserAgent = "MyApp/1.0",
				Cookies = cookies
			};

			public static WebView Help() => new WebView
			{
				Source = new HtmlWebViewSource { Html = "<h1>Help</h1>", BaseUrl = "https://example.com" }
			};

			public static HybridWebView Tools() => new HybridWebView { DefaultFile = "app.html", HybridRoot = "web" };
		}
		""";

	[TestCase("new WebView { Source = \"https://example.com\" }", "new WebView().Source(\"https://example.com\")")]
	[TestCase("new WebView { Source = new System.Uri(\"https://example.com\") }", "new WebView().Source(new System.Uri(\"https://example.com\"))")]
	[TestCase("new Browser { Source = \"https://example.com\" }", "new Browser().Source(\"https://example.com\")")]
	[TestCase("new AddressBrowser { Source = \"https://example.com\" }", "new AddressBrowser { Source = \"https://example.com\" }")]
	[TestCase("new Player { Source = \"song.mp3\" }", "new Player().Source(\"song.mp3\")")]
	public async Task FixAll_SourceProperty_CallsOnlyTheMethodThatSetsIt(string creation, string expectedCreation)
	{
		// Arrange
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From($"{controls}\npublic class Views {{ public object Create() => {creation}; public Label CreateLabel() => new Label {{ Text = \"b\" }}; }}"));
		await ObjectInitializerWorkspace.AddGeneratedDocumentsAsync(workspace, new GenerateMarkupExtensionsGenerator());

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		// Assert
		var compilation = await workspace.CurrentSolution.Projects.Single().GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
		using (Assert.EnterMultipleScope())
		{
			Assert.That(compilation.SyntaxTrees.First().ToString(), Does.EndWith($"public object Create() => {expectedCreation}; public Label CreateLabel() => new Label().Text(\"b\"); }}"));
			Assert.That(compilation.GetDiagnostics(TestContext.CurrentContext.CancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
		}
	}

	[Test]
	public async Task Fix_WebViewInitializers_CompilesAndSetsTheSameState()
	{
		// Arrange
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From(webViews));
		var initialized = await CreateViews(workspace);

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);
		var converted = await CreateViews(workspace);
		var fixedSource = (await workspace.CurrentSolution.Projects.Single().Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(fixedSource, Does.Contain(".Source(\"https://example.com/account\")").And.Contain(".UserAgent(\"MyApp/1.0\")").And.Contain(".Cookies(cookies)"));
			Assert.That(fixedSource, Does.Contain("new HtmlWebViewSource().Html(\"<h1>Help</h1>\").BaseUrl(\"https://example.com\")"));
			Assert.That(fixedSource, Does.Contain("new HybridWebView().DefaultFile(\"app.html\").HybridRoot(\"web\")"));
			Assert.That(fixedSource, Does.Not.Contain("new WebView\n").And.Not.Contain("HybridWebView {"));
			Assert.That(converted, Is.EqualTo(initialized));
		}
	}

	[TestCase("DefaultFile")]
	[TestCase("HybridRoot")]
	public async Task HybridWebViewPath_ValueMayBeNull_KeepsTheInitializer(string propertyName)
	{
		// Arrange
		// The method doesn't take null, so its call would warn
		var code = $$"""
			class V { HybridWebView A(string? path) => new HybridWebView { {{propertyName}} = path }; }
			""";

		// Act & Assert
		await ObjectInitializerVerifier.VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task BoundHtmlSource_InAChain_ReportsNothing()
	{
		// Arrange
		const string code = """
			class ViewModel
			{
				public string Html { get; set; } = "";
			}

			class V
			{
				WebView A() => new WebView().Source(new HtmlWebViewSource().Bind(HtmlWebViewSource.HtmlProperty, static (ViewModel vm) => vm.Html));
			}
			""";

		// Act & Assert
		await ObjectInitializerVerifier.VerifyNoDiagnosticAsync(code);
		await CSharpCodeFixVerifier<TypedBindingContextTypeAnalyzer, TypedBindingContextTypeCodeFixProvider>.VerifyAnalyzerAsync($"using CommunityToolkit.Maui.Markup;\nusing Microsoft.Maui.Controls;\n{code}");
	}

	static async Task<string[]> CreateViews(Workspace workspace)
	{
		var compilation = await workspace.CurrentSolution.Projects.Single().GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream, cancellationToken: TestContext.CurrentContext.CancellationToken);
		Assert.That(result.Diagnostics.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		var views = Assembly.Load(stream.ToArray()).GetType("Views") ?? throw new InvalidOperationException("No Views");
		var account = (WebView)Create("Account");
		var help = (WebView)Create("Help");
		var tools = (HybridWebView)Create("Tools");
		var url = (UrlWebViewSource)account.Source;
		var html = (HtmlWebViewSource)help.Source;

		return
		[
			url.Url,
			account.UserAgent,
			$"{ReferenceEquals(account.Cookies, views.GetField("cookies", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null))}",
			html.Html,
			html.BaseUrl,
			$"{tools.DefaultFile}",
			$"{tools.HybridRoot}"
		];

		object Create(string name) => views.GetMethod(name)?.Invoke(null, null) ?? throw new InvalidOperationException($"No {name}");
	}
}
