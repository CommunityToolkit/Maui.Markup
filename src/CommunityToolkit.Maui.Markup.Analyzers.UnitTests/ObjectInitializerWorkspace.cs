using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Projects that use MAUI and Markup in a real workspace, for what <c>Microsoft.CodeAnalysis.Testing</c> can't set up, such as files that two projects share.</summary>
static class ObjectInitializerWorkspace
{
	public static async Task<ProjectInfo> CreateProjectInfo(string name, params string[] preprocessorSymbols)
	{
		var references = await TestReferenceAssemblies.Current.ResolveAsync(LanguageNames.CSharp, TestContext.CurrentContext.CancellationToken);
		MetadataReference[] mauiReferences = [.. new[] { typeof(Microsoft.Maui.Controls.Application), typeof(Microsoft.Maui.IView), typeof(Microsoft.Maui.Graphics.Color), typeof(Microsoft.Maui.ApplicationModel.AppTheme), typeof(TypedBindingExtensions) }.Select(static type => MetadataReference.CreateFromFile(type.Assembly.Location))];

		return ProjectInfo.Create(ProjectId.CreateNewId(name), VersionStamp.Default, name, "App", LanguageNames.CSharp,
			compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable),
			parseOptions: new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: preprocessorSymbols),
			metadataReferences: [.. references, .. mauiReferences]);
	}

	/// <summary>Runs Fix All once over the whole solution, as an IDE does, and applies it to the workspace.</summary>
	public static Task FixAllAsync(Workspace workspace)
		=> FixAllAsync(workspace, new ObjectInitializerAnalyzer(), new ObjectInitializerCodeFixProvider(), ObjectInitializerCodeFixProvider.UseMarkupMethodsEquivalenceKey);

	public static Task FixAllAsync(Workspace workspace, DiagnosticAnalyzer analyzer, CodeFixProvider fixer, string equivalenceKey)
		=> ApplyFixAllAsync(workspace.CurrentSolution.Projects.First().Documents.First(), FixAllScope.Solution, workspace, analyzer, fixer, equivalenceKey);

	/// <summary>Runs Fix All over one document, and applies it to the workspace.</summary>
	public static async Task FixDocumentAsync(Document document, Workspace workspace)
		=> await ApplyFixAllAsync(document, FixAllScope.Document, workspace, new ObjectInitializerAnalyzer(), new ObjectInitializerCodeFixProvider(), ObjectInitializerCodeFixProvider.UseMarkupMethodsEquivalenceKey);

	public static async Task<AdhocWorkspace> CreateAsync(params SourceText[] files)
	{
		var workspace = new AdhocWorkspace();
		var projectInfo = await CreateProjectInfo("App");

		var solution = workspace.CurrentSolution.AddProject(projectInfo);
		for (var index = 0; index < files.Length; index++)
		{
			var fileName = $"File{index}.cs";
			solution = solution.AddDocument(DocumentId.CreateNewId(projectInfo.Id), fileName, files[index], filePath: fileName);
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);
		return workspace;
	}

	/// <summary>Adds what the generator emits for the workspace's only project, as a build does.</summary>
	public static async Task AddGeneratedDocumentsAsync(Workspace workspace, IIncrementalGenerator generator)
	{
		var project = workspace.CurrentSolution.Projects.Single();
		var compilation = await project.GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
		var generatorDriver = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], parseOptions: (CSharpParseOptions?)project.ParseOptions)
			.RunGenerators(compilation, TestContext.CurrentContext.CancellationToken);
		foreach (var generatedTree in generatorDriver.GetRunResult().GeneratedTrees)
		{
			project = project.AddDocument(Path.GetFileName(generatedTree.FilePath), await generatedTree.GetTextAsync(TestContext.CurrentContext.CancellationToken)).Project;
		}

		Assert.That(workspace.TryApplyChanges(project.Solution), Is.True);
	}

	public static Task<IEnumerable<Diagnostic>> GetObjectInitializerDiagnosticsAsync(Project project) => GetDiagnosticsAsync(project, new ObjectInitializerAnalyzer());

	static async Task<IEnumerable<Diagnostic>> GetDiagnosticsAsync(Project project, DiagnosticAnalyzer analyzer)
	{
		var compilation = await project.GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException($"{project.Name} has no compilation");

		return await compilation.WithAnalyzers([analyzer]).GetAnalyzerDiagnosticsAsync(TestContext.CurrentContext.CancellationToken);
	}

	static async Task ApplyFixAllAsync(Document document, FixAllScope scope, Workspace workspace, DiagnosticAnalyzer analyzer, CodeFixProvider fixer, string equivalenceKey)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;

		var fixAllContext = new FixAllContext(document, fixer, scope, equivalenceKey, fixer.FixableDiagnosticIds, new AnalyzerDiagnosticProvider(analyzer), cancellationToken);
		var fixAllProvider = fixer.GetFixAllProvider() ?? throw new InvalidOperationException("No Fix All");
		var fixAll = await fixAllProvider.GetFixAsync(fixAllContext) ?? throw new InvalidOperationException("Nothing to fix");
		var operations = await fixAll.GetOperationsAsync(document.Project.Solution, new Progress<CodeAnalysisProgress>(), cancellationToken);

		Assert.That(workspace.TryApplyChanges(operations.OfType<ApplyChangesOperation>().Single().ChangedSolution), Is.True);
	}

	sealed class AnalyzerDiagnosticProvider(DiagnosticAnalyzer analyzer) : FixAllContext.DiagnosticProvider
	{
		public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) => GetDiagnosticsAsync(project, analyzer);

		public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
		{
			var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
			return (await GetDiagnosticsAsync(document.Project, analyzer)).Where(diagnostic => diagnostic.Location.SourceTree == syntaxTree);
		}

		public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Diagnostic>>([]);
	}
}