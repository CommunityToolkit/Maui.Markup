using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Fixes MCTM012 for a private or protected setter in the same solution by removing that modifier.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeSetterAccessibleCodeFixProvider)), Shared]
public sealed class MakeSetterAccessibleCodeFixProvider : CodeFixProvider
{
	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [TypedBindingWriteBackAnalyzer.UnwritableSourceDiagnosticId];

	// Fix All would edit files other than the one it is run on.
	public override FixAllProvider? GetFixAllProvider() => null;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var cancellationToken = context.CancellationToken;

		foreach (var diagnostic in context.Diagnostics)
		{
			foreach (var (invocation, problem) in await TypedBindingWriteBackCodeFixProvider.FindProblemsAsync(context.Document, [diagnostic], cancellationToken).ConfigureAwait(false))
			{
				if (problem.Fixes.HasFlag(BindingFixes.MakeSetterAccessible)
					&& await MakeSetterAccessibleAsync(context.Document, invocation, problem, cancellationToken).ConfigureAwait(false) is Solution fixedSolution)
				{
					var title = string.Format(CultureInfo.InvariantCulture, CodeFixResources.MakeSetterAccessibleTitle, problem.UnwritableProperty!.Name);
					context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(fixedSolution), nameof(BindingFixes.MakeSetterAccessible)), diagnostic);
				}
			}
		}
	}

	// Removing the modifier from one declaration alone would break the build: an override (CS0507) and a hand-written partial part (CS8799) repeat it.
	static async Task<bool> MustChangeAnotherDeclarationAsync(IPropertySymbol property, Solution solution, CancellationToken cancellationToken)
	{
		var overrides = await SymbolFinder.FindOverridesAsync(property, solution, cancellationToken: cancellationToken).ConfigureAwait(false);
		if (overrides.OfType<IPropertySymbol>().Any(static overridingProperty => overridingProperty.SetMethod is not null))
		{
			return true;
		}

		// A source generator, such as the one for [ObservableProperty], writes its part again to match.
		return property.PartialImplementationPart?.SetMethod?.DeclaringSyntaxReferences is [SyntaxReference otherPart]
			&& solution.GetDocument(otherPart.SyntaxTree) is Document and not SourceGeneratedDocument;
	}

	// The setter can be in another file, or in another project of the solution.
	static async Task<Solution?> MakeSetterAccessibleAsync(Document document, InvocationExpressionSyntax invocation, BindingProblem problem, CancellationToken cancellationToken)
	{
		if (problem.UnwritableProperty?.SetMethod?.DeclaringSyntaxReferences is not [SyntaxReference reference]
			|| await reference.GetSyntaxAsync(cancellationToken).ConfigureAwait(false) is not AccessorDeclarationSyntax accessor
			|| document.Project.Solution.GetDocument(reference.SyntaxTree) is not Document declaringDocument
			|| await MustChangeAnotherDeclarationAsync(problem.UnwritableProperty, document.Project.Solution, cancellationToken).ConfigureAwait(false)
			|| await declaringDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is not SyntaxNode declaringRoot)
		{
			return null;
		}

		var accessible = accessor.WithModifiers(default).WithLeadingTrivia(accessor.GetLeadingTrivia());
		var declaration = accessor.FirstAncestorOrSelf<BasePropertyDeclarationSyntax>()!;
		var annotation = new SyntaxAnnotation();
		var solution = declaringDocument.WithSyntaxRoot(declaringRoot.ReplaceNode(declaration, declaration.ReplaceNode(accessor, accessible).WithAdditionalAnnotations(annotation))).Project.Solution;

		var semanticModel = await declaringDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var changedDeclaringDocument = solution.GetDocument(declaringDocument.Id)!;
		var changedSemanticModel = await changedDeclaringDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var changedRoot = await changedDeclaringDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		if (semanticModel is null
			|| changedSemanticModel is null
			|| changedRoot?.GetAnnotatedNodes(annotation).FirstOrDefault() is not SyntaxNode changedDeclaration
			|| TypedBindingWriteBackCodeFixProvider.HasNewWarnings(semanticModel, declaration, changedSemanticModel, changedDeclaration, cancellationToken))
		{
			return null;
		}

		var callDocument = solution.GetDocument(document.Id)!;
		var callSemanticModel = await callDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var callRoot = await callDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var movedBy = document.Id == declaringDocument.Id && declaration.SpanStart < invocation.SpanStart ? accessible.FullSpan.Length - accessor.FullSpan.Length : 0;

		return callSemanticModel is not null
			&& callRoot?.FindNode(new(invocation.SpanStart + movedBy, invocation.Span.Length), getInnermostNodeForTie: true) is InvocationExpressionSyntax changedInvocation
			&& MarkupSymbols.TryCreate(callSemanticModel.Compilation, out var symbols)
			&& TypedBindingWriteBack.Find(changedInvocation, callSemanticModel, symbols, new AppDefaultPropertyRegistrations(callSemanticModel.Compilation), cancellationToken).Count is 0
				? solution
				: null;
	}
}