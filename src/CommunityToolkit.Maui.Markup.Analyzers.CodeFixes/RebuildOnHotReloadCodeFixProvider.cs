using System.Collections.Immutable;
using System.Composition;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Offers the fix for MCTM024 that fits its reason. A fix is offered only when its result compiles and gets past that reason.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RebuildOnHotReloadCodeFixProvider)), Shared]
public sealed class RebuildOnHotReloadCodeFixProvider : CodeFixProvider
{
	public const string AddPartialEquivalenceKey = "AddPartial";
	public const string RemoveFileEquivalenceKey = "RemoveFile";
	public const string KeepInFieldEquivalenceKey = "KeepInField";
	public const string KeepViewInFieldEquivalenceKey = "KeepViewInField";
	public const string AddAttributeToBaseClassEquivalenceKey = "AddAttributeToBaseClass";
	public const string MoveIntoMethodEquivalenceKey = "MoveContentIntoMethod";

	static readonly FixAllProvider fixAllProvider = new RebuildFixAllProvider();

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [RebuildOnHotReloadAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => fixAllProvider;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var cancellationToken = context.CancellationToken;
		if (await FindClassIdAsync(context.Document, context.Diagnostics[0], cancellationToken).ConfigureAwait(false) is not string classId)
		{
			return;
		}

		if (await RebuildFix.TryCreateAsync(context.Document.Project, classId, cancellationToken).ConfigureAwait(false) is RebuildFix fix)
		{
			context.RegisterCodeFix(CodeAction.Create(fix.Title, _ => Task.FromResult(fix.ChangedSolution), fix.EquivalenceKey), context.Diagnostics);
		}
	}

	// Every location of the diagnostic is inside a declaration of its class
	static async Task<string?> FindClassIdAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

		return root?.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ClassDeclarationSyntax>() is ClassDeclarationSyntax declaration
			&& model?.GetDeclaredSymbol(declaration, cancellationToken) is INamedTypeSymbol type
				? DocumentationCommentId.CreateDeclarationId(type)
				: null;
	}

	// One class after the other, each analyzed again, because a fix can change the code that the next one needs
	sealed class RebuildFixAllProvider : FixAllProvider
	{
		public override async Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
		{
			var cancellationToken = fixAllContext.CancellationToken;
			var classes = new List<(ProjectId ProjectId, string ClassId)>();
			foreach (var diagnostic in await GetDiagnosticsAsync(fixAllContext).ConfigureAwait(false))
			{
				if (diagnostic.Location.SourceTree is SyntaxTree tree
					&& fixAllContext.Solution.GetDocument(tree) is Document document
					&& await FindClassIdAsync(document, diagnostic, cancellationToken).ConfigureAwait(false) is string classId)
				{
					classes.Add((document.Project.Id, classId));
				}
			}

			var solution = fixAllContext.Solution;
			var title = "";
			foreach (var (projectId, classId) in classes.Distinct())
			{
				if (solution.GetProject(projectId) is Project project
					&& await RebuildFix.TryCreateAsync(project, classId, cancellationToken).ConfigureAwait(false) is RebuildFix fix
					&& string.Equals(fix.EquivalenceKey, fixAllContext.CodeActionEquivalenceKey, StringComparison.Ordinal))
				{
					solution = fix.ChangedSolution;
					title = fix.Title;
				}
			}

			return title.Length is 0 ? null : CodeAction.Create(title, _ => Task.FromResult(solution), fixAllContext.CodeActionEquivalenceKey);
		}

		static async Task<IEnumerable<Diagnostic>> GetDiagnosticsAsync(FixAllContext context)
		{
			if (context is { Scope: FixAllScope.Document, Document: Document document })
			{
				return await context.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false);
			}

			var projects = context.Scope is FixAllScope.Solution ? context.Solution.Projects : [context.Project];
			var diagnostics = new List<Diagnostic>();
			foreach (var project in projects)
			{
				diagnostics.AddRange(await context.GetAllDiagnosticsAsync(project).ConfigureAwait(false));
			}

			return diagnostics;
		}
	}
}