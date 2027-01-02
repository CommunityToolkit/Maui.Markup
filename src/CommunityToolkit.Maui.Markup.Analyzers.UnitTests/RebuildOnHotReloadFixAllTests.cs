using System.Collections.Immutable;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Fix All over a solution, one kind of fix after the other, as a developer does in an IDE</summary>
[TestFixture]
public class RebuildOnHotReloadFixAllTests
{
	const string usings = """
		using System;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Demo;

		""";

	// Pages of the kind that need several fixes each
	static readonly (string Name, string Code)[] files =
	[
		("Base.cs", """
			public class BasePage<T> : ContentPage
			{
				public BasePage(T model) => Content = new Label().Text(model?.ToString() ?? "");
			}
			"""),
		("Trends.cs", """
			[RebuildOnHotReload]
			sealed class TrendsPage : BasePage<string>
			{
				public TrendsPage(string model, string info) : base(model)
				{
					((Label)Content).Text = info;
				}
			}
			"""),
		("Onboarding.cs", """
			public class OnboardingView(string info)
			{
				public string Info => info;

				[RebuildOnHotReload]
				sealed class BodyView : ContentView
				{
					public BodyView(in string info) => Content = new Label().Text(info);
				}

				[RebuildOnHotReload]
				sealed class ImageView : ContentView
				{
					public ImageView(string info, int size)
					{
						Content = new Label().Text(info + size);
					}
				}
			}
			"""),
		("Venues.cs", """
			[RebuildOnHotReload]
			class VenuesPage : ContentPage
			{
				public VenuesPage(Uri address, string title)
				{
					var model = new System.Collections.Generic.List<string>();
					BindingContext = model;
					Content = new Label().Text(model.Count + address.Host + title);
				}
			}
			"""),
		("Picker.cs", """
			[RebuildOnHotReload]
			class PickerView : ContentView
			{
				Label Header { get; }

				public PickerView(string title)
				{
					var picker = new DatePicker();
					SizeChanged += (_, _) => { picker.IsVisible = true; Console.WriteLine(); };
					Content = new VerticalStackLayout { Children = { (Header = new Label().Text(title)), picker } };
				}
			}
			"""),
		("Split.cs", """
			[RebuildOnHotReload]
			partial class SplitPage : ContentPage
			{
				int count;
			}
			"""),
		("Split.Constructor.cs", """
			class SplitPage
			{
				public SplitPage(string title, int size)
				{
					count = size;
					Content = new Label().Text(title + size);
				}
			}
			""")
	];

	[TestCase(false)]
	[TestCase(true)]
	public async Task FixAllOfEveryKind_InAnyOrder_LeavesEveryClassRebuilt(bool isReversed)
	{
		// Arrange
		using var workspace = await CreateWorkspaceAsync("App");

		// Act
		var solution = await FixEverythingAsync(workspace.CurrentSolution, isReversed);

		// Assert
		await AssertEveryClassGetsRebuildAsync(solution);
	}

	[Test]
	public async Task FixAll_ForTwoProjectsThatShareTheFiles_ChangesEachFileOnce()
	{
		// Arrange
		using var workspace = await CreateWorkspaceAsync("iOS", "Android");

		// Act
		var solution = await FixEverythingAsync(workspace.CurrentSolution, isReversed: false);

		// Assert
		var projects = solution.Projects.OrderBy(static project => project.Name, StringComparer.Ordinal).ToList();
		var texts = new List<string>();
		foreach (var project in projects)
		{
			texts.Add(string.Join("\n", await Task.WhenAll(project.Documents.OrderBy(static document => document.Name, StringComparer.Ordinal).Select(async static document => (await document.GetTextAsync()).ToString()))));
		}

		Assert.That(texts[0], Is.EqualTo(texts[1]));
		await AssertEveryClassGetsRebuildAsync(solution);
	}

	// An app for several platforms compiles the same file once for each, with other fields in its #if blocks
	[Test]
	public async Task FixAll_WithOtherFieldsForEachPlatform_DeclaresTheNewFieldForAllOfThem()
	{
		// Arrange
		using var workspace = new AdhocWorkspace();
		var solution = workspace.CurrentSolution;
		foreach (var platform in new[] { "IOS", "ANDROID" })
		{
			var project = await ObjectInitializerWorkspace.CreateProjectInfo(platform, "DEBUG", platform);
			solution = solution.AddProject(project).AddDocument(DocumentId.CreateNewId(project.Id), "Page.cs", usings + """
				[RebuildOnHotReload]
				partial class Page : ContentPage
				{
					public Page(string title) => Content = new Label().Text(title + buttonSize);

				#if IOS
					int buttonSize = 96;
				#else
					int buttonSize = 56;
				#endif
				}
				""", filePath: "/app/Page.cs");
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);

		// Act
		var fixedSolution = await FixEverythingAsync(workspace.CurrentSolution, isReversed: false);

		// Assert
		foreach (var project in fixedSolution.Projects)
		{
			var compilation = await project.GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
			var diagnostics = await GetDiagnosticsAsync(project);

			Assert.Multiple(() =>
			{
				Assert.That(diagnostics, Is.Empty);
				Assert.That(compilation.GetDiagnostics(TestContext.CurrentContext.CancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			});
		}
	}

	static async Task<AdhocWorkspace> CreateWorkspaceAsync(params string[] projectNames)
	{
		var workspace = new AdhocWorkspace();
		var solution = workspace.CurrentSolution;
		foreach (var name in projectNames)
		{
			var project = await ObjectInitializerWorkspace.CreateProjectInfo(name, "DEBUG");
			solution = solution.AddProject(project);
			foreach (var (fileName, code) in files)
			{
				solution = solution.AddDocument(DocumentId.CreateNewId(project.Id), fileName, usings + code, filePath: "/app/" + fileName);
			}
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);
		return workspace;
	}

	static async Task<Solution> FixEverythingAsync(Solution solution, bool isReversed)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var provider = new RebuildOnHotReloadCodeFixProvider();
		for (var round = 0; round < 10; round++)
		{
			var fixes = await FindFixesAsync(solution, provider);
			if (fixes.Count is 0)
			{
				return solution;
			}

			var keys = fixes.Select(static fix => fix.Key).Distinct().Order(StringComparer.Ordinal).ToList();
			if (isReversed)
			{
				keys.Reverse();
			}

			foreach (var key in keys)
			{
				var current = (await FindFixesAsync(solution, provider)).FirstOrDefault(fix => string.Equals(fix.Key, key, StringComparison.Ordinal));
				if (current.Document is not Document document)
				{
					continue;
				}

				var context = new FixAllContext(document, provider, FixAllScope.Solution, key, provider.FixableDiagnosticIds, new DiagnosticProvider(), cancellationToken);
				var action = await provider.GetFixAllProvider().GetFixAsync(context) ?? throw new InvalidOperationException($"Fix All of '{key}' returned nothing");
				var operations = await action.GetOperationsAsync(cancellationToken);
				solution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
			}
		}

		throw new InvalidOperationException("Fixes are still offered after 10 rounds");
	}

	static async Task<List<(string Key, Document Document)>> FindFixesAsync(Solution solution, RebuildOnHotReloadCodeFixProvider provider)
	{
		var fixes = new List<(string, Document)>();
		foreach (var project in solution.Projects)
		{
			foreach (var diagnostic in await GetDiagnosticsAsync(project))
			{
				if (diagnostic.Location.SourceTree is SyntaxTree tree && project.GetDocument(tree) is Document document)
				{
					await provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, _) => fixes.Add((action.EquivalenceKey ?? "", document)), TestContext.CurrentContext.CancellationToken));
				}
			}
		}

		return fixes;
	}

	static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(Project project)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var compilation = await project.GetCompilationAsync(cancellationToken) ?? throw new InvalidOperationException("No compilation");

		return await compilation.WithAnalyzers([new RebuildOnHotReloadAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);
	}

	static async Task AssertEveryClassGetsRebuildAsync(Solution solution)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		foreach (var project in solution.Projects)
		{
			var compilation = await project.GetCompilationAsync(cancellationToken) ?? throw new InvalidOperationException("No compilation");
			CSharpGeneratorDriver.Create([new RebuildOnHotReloadGenerator().AsSourceGenerator()], parseOptions: (CSharpParseOptions?)project.ParseOptions)
				.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, cancellationToken);
			var diagnostics = await GetDiagnosticsAsync(project);
			var classes = output.GetSymbolsWithName(static _ => true, SymbolFilter.Type, cancellationToken)
				.OfType<INamedTypeSymbol>()
				.Where(static type => type.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "RebuildOnHotReloadAttribute"))
				.ToList();

			Assert.Multiple(() =>
			{
				Assert.That(diagnostics, Is.Empty);
				Assert.That(output.GetDiagnostics(cancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
				Assert.That(classes, Has.Count.EqualTo(7));
				Assert.That(classes.Where(static type => !type.AllInterfaces.Any(static implemented => implemented.Name is "__IRebuildOnHotReload")).Select(static type => type.Name), Is.Empty);
			});
		}
	}

	sealed class DiagnosticProvider : FixAllContext.DiagnosticProvider
	{
		public override async Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
			await GetDiagnosticsAsync(project);

		public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
		{
			var tree = await document.GetSyntaxTreeAsync(cancellationToken);
			return (await GetDiagnosticsAsync(document.Project)).Where(diagnostic => diagnostic.Location.SourceTree == tree);
		}

		public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
			Task.FromResult(Enumerable.Empty<Diagnostic>());
	}
}