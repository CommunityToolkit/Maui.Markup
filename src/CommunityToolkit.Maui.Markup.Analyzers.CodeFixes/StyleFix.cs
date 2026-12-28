using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The fix of one MCTM017 error.</summary>
/// <param name="EquivalenceKey">Names the control and the shared style, so that Fix All makes only the change that its title describes.</param>
/// <param name="Changes">The exact changes of the text. Fix All compares them to add a copy that several calls need only once.</param>
/// <param name="StyleContainerName">The type or method that declares the style that the call must mean after the fix, or <see langword="null"/> when the style is written in the call.</param>
sealed record StyleFix(string Title, string EquivalenceKey, IReadOnlyList<(DocumentId DocumentId, TextChange Change)> Changes, string? StyleContainerName = null)
{
	public static async Task<Solution> ApplyAsync(Solution solution, IEnumerable<(DocumentId DocumentId, TextChange Change)> changes, CancellationToken cancellationToken)
	{
		foreach (var documentChanges in changes.GroupBy(static change => change.DocumentId, static change => change.Change))
		{
			var text = await solution.GetDocument(documentChanges.Key)!.GetTextAsync(cancellationToken).ConfigureAwait(false);
			solution = solution.WithDocumentText(documentChanges.Key, text.WithChanges(documentChanges.OrderBy(static change => change.Span.Start)));
		}

		return solution;
	}
}