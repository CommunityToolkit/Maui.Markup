using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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

		var fixes = new List<CallFix>();
		foreach (var (document, diagnostic) in reports.OrderBy(static report => report.Diagnostic.Location.SourceSpan.Start))
		{
			var offeredFixes = await findFixesAsync(document, diagnostic, cancellationToken).ConfigureAwait(false);
			if (offeredFixes.FirstOrDefault(fix => string.Equals(fix.EquivalenceKey, context.CodeActionEquivalenceKey, StringComparison.Ordinal)) is CallFix fix
				&& await CallFix.ApplyAsync(solution, fix.Changes, cancellationToken).ConfigureAwait(false) is not null)
			{
				fixes.Add(fix);
			}
		}

		return await ApplyTogetherAsync(solution, fixes, cancellationToken).ConfigureAwait(false) ?? await ApplyOneByOneAsync(solution, fixes, cancellationToken).ConfigureAwait(false);

		IEnumerable<DocumentId> FindLinkedDocuments(DocumentId documentId) => solution.GetDocument(documentId)!.GetLinkedDocumentIds().Add(documentId);
	}

	static async Task<Solution?> ApplyTogetherAsync(Solution solution, IEnumerable<CallFix> fixes, CancellationToken cancellationToken)
	{
		var changes = await RemoveEmptiedStatementsAsync(solution, [.. fixes.SelectMany(static fix => fix.Changes)], cancellationToken).ConfigureAwait(false);

		return await CallFix.ApplyAsync(solution, changes, cancellationToken).ConfigureAwait(false);
	}

	// Two fixes can each compile alone and not together, such as both calls of `=> this.A().B()`. Only the later one is left out then.
	static async Task<Solution> ApplyOneByOneAsync(Solution solution, IEnumerable<CallFix> fixes, CancellationToken cancellationToken)
	{
		var changedSolution = solution;
		var keptFixes = new List<CallFix>();
		foreach (var fix in fixes)
		{
			if (await ApplyTogetherAsync(solution, keptFixes.Append(fix), cancellationToken).ConfigureAwait(false) is Solution nextSolution)
			{
				keptFixes.Add(fix);
				changedSolution = nextSolution;
			}
		}

		return changedSolution;
	}

	/// <summary>Replaces the removals of all calls of a statement such as <c>this.A().B();</c> with the removal of the statement, because <c>this;</c> doesn't compile.</summary>
	static async Task<List<(DocumentId DocumentId, TextChange Change)>> RemoveEmptiedStatementsAsync(Solution solution, List<(DocumentId DocumentId, TextChange Change)> changes, CancellationToken cancellationToken)
	{
		// Each platform's project reports its own calls, and only all of them together can empty a statement
		var removals = changes
			.Where(static change => change.Change.NewText is "")
			.SelectMany(change => solution.GetDocument(change.DocumentId)!.GetLinkedDocumentIds().Add(change.DocumentId).Select(documentId => (DocumentId: documentId, change.Change.Span)))
			.ToLookup(static removal => removal.DocumentId, static removal => removal.Span);

		foreach (var documentRemovals in removals)
		{
			var document = solution.GetDocument(documentRemovals.Key)!;
			var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
			var emptiedStatements = documentRemovals
				.Select(span => root!.FindNode(span).FirstAncestorOrSelf<ExpressionStatementSyntax>())
				.OfType<ExpressionStatementSyntax>()
				.Distinct()
				.Where(statement => IsEmptied(statement, documentRemovals));

			foreach (var statement in emptiedStatements)
			{
				var linkedDocumentIds = document.GetLinkedDocumentIds().Add(document.Id);
				changes.RemoveAll(change => linkedDocumentIds.Contains(change.DocumentId) && statement.FullSpan.Contains(change.Change.Span));
				changes.Add((document.Id, new TextChange(statement.FullSpan, string.Empty)));
			}
		}

		return changes;
	}

	/// <summary>Whether the removals leave only a variable of a statement, and nothing else of it would be lost with the whole statement.</summary>
	static bool IsEmptied(ExpressionStatementSyntax statement, IEnumerable<TextSpan> removals)
	{
		var expression = statement.Expression;
		while (expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call && IsRemoved(TextSpan.FromBounds(access.OperatorToken.SpanStart, call.Span.End)))
		{
			expression = access.Expression;
		}

		// Without braces, the next statement would take its place after an `if`
		return expression != statement.Expression && statement.Parent is BlockSyntax && CallLimiter.IsVariable(expression)
			// Trivia that no fix removes is a comment, an #if or the code of another platform
			&& statement.DescendantTrivia().All(trivia => ShellCallCodeFixProvider.IsSpace(trivia) || IsRemoved(trivia.Span));

		bool IsRemoved(TextSpan span) => removals.Any(removal => removal.Contains(span));
	}
}
