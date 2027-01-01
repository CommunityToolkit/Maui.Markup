using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Makes the changes of all fixes of one kind at once. The batch fixer merges file by file: of a value that moves from a page to the Shell's file, it can keep the removal and lose the new call.</summary>
sealed class CallFixAllProvider(string title, Func<Document, Diagnostic, CancellationToken, Task<ImmutableArray<CallFix>>> findFixesAsync) : FixAllProvider
{
	public override Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
		=> Task.FromResult<CodeAction?>(CodeAction.Create(title, cancellationToken => FixAsync(fixAllContext, cancellationToken), fixAllContext.CodeActionEquivalenceKey));

	async Task<Solution> FixAsync(FixAllContext context, CancellationToken cancellationToken)
	{
		var solution = context.Solution;
		var documents = context switch
		{
			{ Scope: FixAllScope.Document, Document: Document document } => [document],
			{ Scope: FixAllScope.Project } => context.Project.Documents,
			_ => solution.Projects.SelectMany(static project => project.Documents)
		};

		// In an app for several platforms, each file is in one project per platform, and each project reports only its own platform's calls.
		// Roslyn writes conflict markers when their texts differ, so ApplyAsync gives every project the changes of all of them.
		var reports = new List<(Document Document, Diagnostic Diagnostic)>();
		foreach (var document in documents.SelectMany(document => FindLinkedDocuments(document.Id)).Distinct().Select(documentId => solution.GetDocument(documentId)!))
		{
			reports.AddRange((await context.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false)).Select(diagnostic => (document, diagnostic)));
		}

		var changes = new List<(DocumentId DocumentId, TextChange Change)>();
		foreach (var (document, diagnostic) in reports.OrderBy(static report => report.Diagnostic.Location.SourceSpan.Start))
		{
			var fixes = await findFixesAsync(document, diagnostic, cancellationToken).ConfigureAwait(false);
			if (fixes.FirstOrDefault(fix => string.Equals(fix.EquivalenceKey, context.CodeActionEquivalenceKey, StringComparison.Ordinal)) is CallFix fix
				&& await CallFix.ApplyAsync(solution, fix.Changes, cancellationToken).ConfigureAwait(false) is not null)
			{
				changes.AddRange(fix.Changes);
			}
		}

		return await CallFix.ApplyAsync(solution, changes, cancellationToken).ConfigureAwait(false) ?? solution;

		IEnumerable<DocumentId> FindLinkedDocuments(DocumentId documentId) => solution.GetDocument(documentId)!.GetLinkedDocumentIds().Add(documentId);
	}
}