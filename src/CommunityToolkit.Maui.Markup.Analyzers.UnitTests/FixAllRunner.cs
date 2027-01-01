using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Runs a Fix All over a whole solution, as an editor does.</summary>
static class FixAllRunner
{
	public static async Task FixAllAsync(AdhocWorkspace workspace, string equivalenceKey, CodeFixProvider fixer, DiagnosticAnalyzer analyzer)
	{
		var context = new FixAllContext(workspace.CurrentSolution.Projects.First().Documents.First(), fixer, FixAllScope.Solution, equivalenceKey, fixer.FixableDiagnosticIds, new AnalyzerDiagnosticProvider(analyzer), TestContext.CurrentContext.CancellationToken);
		var fixAllProvider = fixer.GetFixAllProvider() ?? throw new InvalidOperationException("No Fix All");
		var fixAll = await fixAllProvider.GetFixAsync(context) ?? throw new InvalidOperationException("Nothing to fix");
		var operations = await fixAll.GetOperationsAsync(workspace.CurrentSolution, new Progress<CodeAnalysisProgress>(), TestContext.CurrentContext.CancellationToken);

		Assert.That(workspace.TryApplyChanges(operations.OfType<ApplyChangesOperation>().Single().ChangedSolution), Is.True);
	}

	sealed class AnalyzerDiagnosticProvider(DiagnosticAnalyzer analyzer) : FixAllContext.DiagnosticProvider
	{
		public override async Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken)
		{
			var compilation = await project.GetCompilationAsync(cancellationToken) ?? throw new InvalidOperationException($"{project.Name} has no compilation");
			return await compilation.WithAnalyzers([analyzer]).GetAnalyzerDiagnosticsAsync(cancellationToken);
		}

		public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
		{
			var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
			return (await GetAllDiagnosticsAsync(document.Project, cancellationToken)).Where(diagnostic => diagnostic.Location.SourceTree == syntaxTree);
		}

		public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Diagnostic>>([]);
	}
}