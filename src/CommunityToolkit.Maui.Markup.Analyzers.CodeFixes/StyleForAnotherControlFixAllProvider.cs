using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Makes the changes of all fixes of MCTM017 at once. Calls that share a style need the same copy of it: the batch fixer can add that copy twice, or leave a call as it is.</summary>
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

		return await StyleFix.ApplyAsync(context.Solution, changes.Distinct(), cancellationToken).ConfigureAwait(false);
	}
}
