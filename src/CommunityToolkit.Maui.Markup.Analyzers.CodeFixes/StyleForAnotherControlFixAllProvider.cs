using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Makes the changes of all MCTM017 fixes with the same equivalence key at once. Calls that share a style need the same copy of it: the batch fixer can add that copy twice, or leave a call as it is.</summary>
sealed class StyleForAnotherControlFixAllProvider : FixAllProvider
{
	public override Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
		=> Task.FromResult<CodeAction?>(CodeAction.Create(CodeFixResources.FixAllStylesTitle, cancellationToken => FixAsync(fixAllContext, cancellationToken), fixAllContext.CodeActionEquivalenceKey));

	static async Task<Solution> FixAsync(FixAllContext context, CancellationToken cancellationToken)
	{
		var documents = context switch
		{
			{ Scope: FixAllScope.Document, Document: Document document } => [document],
			{ Scope: FixAllScope.Project } => context.Project.Documents,
			_ => context.Solution.Projects.SelectMany(static project => project.Documents)
		};

		var changes = new List<(DocumentId DocumentId, TextChange Change)>();
		foreach (var document in documents)
		{
			foreach (var diagnostic in await context.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false))
			{
				if (await StyleForAnotherControlCodeFixProvider.FindFixAsync(document, diagnostic, cancellationToken).ConfigureAwait(false) is StyleFix fix
					&& string.Equals(fix.EquivalenceKey, context.CodeActionEquivalenceKey, StringComparison.Ordinal))
				{
					changes.AddRange(fix.Changes);
				}
			}
		}

		// In an app for several platforms, each file is in one project per platform. Roslyn writes conflict markers when their texts differ, so all get the longest one: it has the namespace that one of them needs.
		var changesOnEveryPlatform = changes
			.SelectMany(change => context.Solution.GetDocument(change.DocumentId)!.GetLinkedDocumentIds().Add(change.DocumentId), static (change, documentId) => (DocumentId: documentId, change.Change))
			.GroupBy(static change => (change.DocumentId, change.Change.Span))
			.Select(static samePlace => samePlace.OrderByDescending(static change => change.Change.NewText?.Length).First());

		return await StyleFix.ApplyAsync(context.Solution, changesOnEveryPlatform, cancellationToken).ConfigureAwait(false);
	}
}