using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>One fix of a diagnostic about a call: MCTM019, MCTM020 or MCTM022.</summary>
/// <param name="Changes">The exact changes of the text. Fix All needs them from every platform's project before it changes a file.</param>
sealed record CallFix(string Title, string EquivalenceKey, ImmutableArray<(DocumentId DocumentId, TextChange Change)> Changes)
{
	/// <summary>Offers each fix of each diagnostic that leaves code that compiles.</summary>
	public static async Task RegisterAsync(CodeFixContext context, Func<Document, Diagnostic, CancellationToken, Task<ImmutableArray<CallFix>>> findFixesAsync)
	{
		foreach (var diagnostic in context.Diagnostics)
		{
			foreach (var fix in await findFixesAsync(context.Document, diagnostic, context.CancellationToken).ConfigureAwait(false))
			{
				if (await ApplyAsync(context.Document.Project.Solution, fix.Changes, context.CancellationToken).ConfigureAwait(false) is Solution changedSolution)
				{
					context.RegisterCodeFix(CodeAction.Create(fix.Title, _ => Task.FromResult(changedSolution), fix.EquivalenceKey), diagnostic);
				}
			}
		}
	}

	/// <returns><see langword="null"/> when the changed code wouldn't compile, for example because a moved value uses something that only its own class has, or when two changes overlap.</returns>
	public static async Task<Solution?> ApplyAsync(Solution solution, IEnumerable<(DocumentId DocumentId, TextChange Change)> changes, CancellationToken cancellationToken)
	{
		var changedSolution = solution;
		// In an app for several platforms, each file is in one project per platform, and the changed file has to compile in all of them
		var changedDocuments = changes
			.SelectMany(change => solution.GetDocument(change.DocumentId)!.GetLinkedDocumentIds().Add(change.DocumentId).Select(documentId => (DocumentId: documentId, change.Change)))
			.Distinct()
			.ToLookup(static change => change.DocumentId, static change => change.Change);
		foreach (var documentChanges in changedDocuments)
		{
			TextChange[] orderedChanges = [.. documentChanges.OrderBy(static change => change.Span.Start).ThenBy(static change => change.Span.End)];
			// The value of a removed call can hold another reported call
			if (orderedChanges.Zip(orderedChanges.Skip(1), static (change, nextChange) => change.Span.End > nextChange.Span.Start).Contains(true))
			{
				return null;
			}

			var text = await solution.GetDocument(documentChanges.Key)!.GetTextAsync(cancellationToken).ConfigureAwait(false);
			changedSolution = changedSolution.WithDocumentText(documentChanges.Key, text.WithChanges(orderedChanges));
		}

		foreach (var documentId in changedDocuments.Select(static documentChanges => documentChanges.Key))
		{
			if (await CountErrorsAsync(changedSolution, documentId).ConfigureAwait(false) > await CountErrorsAsync(solution, documentId).ConfigureAwait(false))
			{
				return null;
			}
		}

		return changedSolution;

		async Task<int> CountErrorsAsync(Solution state, DocumentId documentId)
			=> (await state.GetDocument(documentId)!.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false))!.GetDiagnostics(cancellationToken: cancellationToken).Count(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error);
	}
}