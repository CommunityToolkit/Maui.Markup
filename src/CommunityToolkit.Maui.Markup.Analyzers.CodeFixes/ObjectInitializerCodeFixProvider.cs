using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Sets the properties of the reported object, and of every object inside it, with Markup methods.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ObjectInitializerCodeFixProvider)), Shared]
public sealed class ObjectInitializerCodeFixProvider : CodeFixProvider
{
	public const string UseMarkupMethodsEquivalenceKey = "UseMarkupMethods";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [ObjectInitializerAnalyzer.DiagnosticId];

	// The batch fixer drops a fix that overlaps another one, and a page's initializers are nested.
	public override FixAllProvider GetFixAllProvider() => FixAllProvider.Create(FixOnEveryPlatformAsync);

	// In an app for several platforms, each file is in one project per platform. Roslyn writes conflict markers when their fixes differ, so each project gets the changes of all of them.
	static async Task<Document?> FixOnEveryPlatformAsync(FixAllContext context, Document document, ImmutableArray<Diagnostic> diagnostics)
	{
		var changes = await GetChangesAsync(document, diagnostics, context.CancellationToken).ConfigureAwait(false);
		foreach (var linkedDocumentId in document.GetLinkedDocumentIds())
		{
			var linkedDocument = document.Project.Solution.GetDocument(linkedDocumentId)!;
			var linkedDiagnostics = await context.GetDocumentDiagnosticsAsync(linkedDocument).ConfigureAwait(false);
			changes = changes.AddRange(await GetChangesAsync(linkedDocument, linkedDiagnostics, context.CancellationToken).ConfigureAwait(false));
		}

		return await ChangeAsync(document, changes, context.CancellationToken).ConfigureAwait(false);
	}

	public override Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		context.RegisterCodeFix(
			CodeAction.Create(
				CodeFixResources.UseMarkupMethodsTitle,
				async cancellationToken => await ChangeAsync(context.Document, await GetChangesAsync(context.Document, context.Diagnostics, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false),
				UseMarkupMethodsEquivalenceKey),
			context.Diagnostics);

		return Task.CompletedTask;
	}

	static async Task<Document> ChangeAsync(Document document, ImmutableArray<TextChange> changes, CancellationToken cancellationToken)
	{
		var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
		// Two platforms report the same objects, and one of them may report only what is inside an object that the other one converts.
		// Where their texts differ, all must pick the same one. The longer one usually suits all: it has a namespace, or keeps a member, that one of them needs.
		var separateChanges = new List<TextChange>();
		foreach (var change in changes.OrderBy(static change => change.Span.Start).ThenByDescending(static change => change.Span.End).ThenByDescending(static change => change.NewText?.Length).ThenBy(static change => change.NewText, StringComparer.Ordinal))
		{
			if (separateChanges.Count is 0 || change.Span.Start >= separateChanges[separateChanges.Count - 1].Span.End)
			{
				separateChanges.Add(change);
			}
		}

		return document.WithText(text.WithChanges(separateChanges));
	}

	/// <summary>Gets one change for each outermost object with the calls that follow it.</summary>
	static async Task<ImmutableArray<TextChange>> GetChangesAsync(Document document, ImmutableArray<Diagnostic> diagnostics, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return [];
		}

		var finder = new InitializerConversionFinder(semanticModel, symbols, cancellationToken);
		var conversions = diagnostics
			.Select(diagnostic => root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<BaseObjectCreationExpressionSyntax>())
			.OfType<BaseObjectCreationExpressionSyntax>()
			.SelectMany(static creation => creation.DescendantNodesAndSelf().OfType<BaseObjectCreationExpressionSyntax>())
			.Distinct()
			.Select(creation => finder.TryFind(creation, out var conversion) ? conversion : null)
			.OfType<InitializerConversion>()
			.ToList();

		var rewriter = new ObjectInitializerRewriter(conversions, semanticModel, text);
		var chains = conversions.Select(static conversion => FluentChain.FromRoot(conversion.Creation).Outermost).ToImmutableHashSet();

		return
		[
			.. chains
				.Where(chain => !chain.Ancestors().OfType<ExpressionSyntax>().Any(chains.Contains))
				.Select(chain => new TextChange(
					TextSpan.FromBounds(chain.SpanStart, chain.FullSpan.End),
					rewriter.Visit(chain).ToFullString().Substring(chain.SpanStart - chain.FullSpan.Start)))
		];
	}
}