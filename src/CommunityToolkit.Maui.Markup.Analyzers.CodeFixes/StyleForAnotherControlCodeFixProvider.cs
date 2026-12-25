using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers one fix for MCTM017. A style that is written in the call becomes a style for the control. A shared style never changes, because other controls use it: the control gets a copy next to it, or the one that is there already.
/// The fix is offered only when the changed code compiles and the call is no longer reported.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StyleForAnotherControlCodeFixProvider)), Shared]
public sealed class StyleForAnotherControlCodeFixProvider : CodeFixProvider
{
	public const string EquivalenceKeyPrefix = "UseStyleFor_";

	const string styleSuffix = "Style";

	static readonly SyntaxAnnotation changedCodeAnnotation = new(nameof(changedCodeAnnotation));

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [StyleForAnotherControlAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var cancellationToken = context.CancellationToken;
		var root = await context.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await context.Document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return;
		}

		foreach (var diagnostic in context.Diagnostics)
		{
			if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is { Parent.Parent: InvocationExpressionSyntax call }
				&& new StyleForAnotherControlFinder(semanticModel, symbols, cancellationToken).FindInCall(call) is StyleForAnotherControl style
				&& await CreateFixAsync(context.Document, style, semanticModel, symbols, cancellationToken).ConfigureAwait(false) is var (title, changedSolution)
				&& await IsFixedAsync(changedSolution, context.Document.Project.Solution, cancellationToken).ConfigureAwait(false))
			{
				// Fix All changes only the calls with the same key at once. Copies of one style for two controls would go to the same place, and it would drop one of them.
				var equivalenceKey = EquivalenceKeyPrefix + style.ControlType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
				context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(changedSolution), equivalenceKey), diagnostic);
			}
		}
	}

	static async Task<(string Title, Solution ChangedSolution)?> CreateFixAsync(Document document, StyleForAnotherControl style, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		var editor = new SolutionEditor(document.Project.Solution);
		var callEditor = await editor.GetDocumentEditorAsync(document.Id, cancellationToken).ConfigureAwait(false);

		if (GetMemberName(style.Style) is not SimpleNameSyntax styleName)
		{
			var inlineRewriter = new StyleRewriter(semanticModel, symbols, style.TargetType, style.ControlType, style.Style.SpanStart, cancellationToken);
			if (!inlineRewriter.TryRewrite(style.Style, out var newStyle))
			{
				return null;
			}

			callEditor.ReplaceNode(style.Style, newStyle.WithAdditionalAnnotations(changedCodeAnnotation));
			return (CreateTitle(inlineRewriter.LeftOutPropertyNames, CodeFixResources.ChangeStyleTitle, MarkupSymbols.GetDisplayName(style.ControlType)), editor.GetChangedSolution());
		}

		if (semanticModel.GetSymbolInfo(styleName, cancellationToken).Symbol is not { DeclaringSyntaxReferences: [SyntaxReference reference] } sharedStyle
			|| document.Project.GetDocument(reference.SyntaxTree) is not Document declaringDocument
			|| await declaringDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is not SemanticModel declaringModel)
		{
			return null;
		}

		var newName = CreateName(sharedStyle.Name, style.TargetType.Name, style.ControlType.Name);
		callEditor.ReplaceNode(styleName, SyntaxFactory.IdentifierName(newName).WithTriviaFrom(styleName).WithAdditionalAnnotations(changedCodeAnnotation));

		// An earlier fix can have created it
		if (!declaringModel.LookupSymbols(reference.Span.Start, sharedStyle is ILocalSymbol ? null : sharedStyle.ContainingType, newName).IsEmpty)
		{
			return (CreateTitle([], CodeFixResources.UseStyleTitle, newName), editor.GetChangedSolution());
		}

		var rewriter = new StyleRewriter(declaringModel, symbols, style.TargetType, style.ControlType, reference.Span.Start, cancellationToken);
		if (await reference.GetSyntaxAsync(cancellationToken).ConfigureAwait(false) is not SyntaxNode declaration || CreateCopy(declaration, newName, rewriter) is not var (sharedDeclaration, copy))
		{
			return null;
		}

		var declaringEditor = await editor.GetDocumentEditorAsync(declaringDocument.Id, cancellationToken).ConfigureAwait(false);
		declaringEditor.InsertAfter(sharedDeclaration, copy.WithAdditionalAnnotations(changedCodeAnnotation));

		return (CreateTitle(rewriter.LeftOutPropertyNames, CodeFixResources.CreateStyleTitle, newName, sharedStyle.Name), editor.GetChangedSolution());
	}

	static SimpleNameSyntax? GetMemberName(ExpressionSyntax style) => style switch
	{
		SimpleNameSyntax name => name,
		MemberAccessExpressionSyntax member => member.Name,
		_ => null
	};

	static (SyntaxNode SharedDeclaration, SyntaxNode Copy)? CreateCopy(SyntaxNode declaration, string newName, StyleRewriter rewriter)
	{
		var (sharedDeclaration, type, name) = declaration switch
		{
			PropertyDeclarationSyntax property => (property, property.Type, property.Identifier),
			VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: FieldDeclarationSyntax or LocalDeclarationStatementSyntax } variables } variable => (variables.Parent, variables.Type, variable.Identifier),
			_ => ((SyntaxNode?)null, (TypeSyntax?)null, default(SyntaxToken))
		};

		if (sharedDeclaration is null || type is null || StyleForAnotherControlFinder.GetInitialValue(declaration) is not ExpressionSyntax value || !rewriter.TryRewrite(value, out var newValue))
		{
			return null;
		}

		var copy = sharedDeclaration.ReplaceSyntax(
			[type, value], (original, _) => original == value ? newValue : rewriter.RewriteType(type),
			[name], (original, _) => SyntaxFactory.Identifier(newName).WithTriviaFrom(original),
			[], static (original, _) => original);

		// A comment or #region above the shared style isn't about the copy
		var leadingTrivia = sharedDeclaration.GetLeadingTrivia();
		var blankLine = leadingTrivia.Take(1).Where(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
		var indentation = leadingTrivia.Reverse().Take(1).Where(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));

		return (sharedDeclaration, copy.WithLeadingTrivia(blankLine.Concat(indentation)));
	}

	/// <summary>Names the copy after its control: SpanStyle for LabelStyle, spanStyle for labelStyle, TitleSpanStyle for TitleStyle, and TitleSpan for Title.</summary>
	static string CreateName(string styleName, string targetName, string controlName)
	{
		var camelCaseTargetName = ToCamelCase(targetName);

		return styleName switch
		{
			_ when styleName.Contains(targetName) => styleName.Replace(targetName, controlName),
			_ when styleName.StartsWith(camelCaseTargetName, StringComparison.Ordinal) => ToCamelCase(controlName) + styleName.Substring(camelCaseTargetName.Length),
			_ when styleName.EndsWith(styleSuffix, StringComparison.Ordinal) => styleName.Insert(styleName.Length - styleSuffix.Length, controlName),
			_ => styleName + controlName
		};

		static string ToCamelCase(string name) => char.ToLowerInvariant(name[0]) + name.Substring(1);
	}

	static string CreateTitle(IReadOnlyList<string> leftOutPropertyNames, string format, params object[] names)
	{
		var title = string.Format(CultureInfo.InvariantCulture, format, names);

		return leftOutPropertyNames.Count is 0
			? title
			: string.Format(CultureInfo.InvariantCulture, CodeFixResources.WithoutPropertiesTitle, title, string.Join(", ", leftOutPropertyNames));
	}

	/// <summary>Whether the changed code compiles and the call is no longer reported. A public <c>Style&lt;LinkSpan&gt;</c>, for example, can't name an app's internal LinkSpan.</summary>
	static async Task<bool> IsFixedAsync(Solution changedSolution, Solution originalSolution, CancellationToken cancellationToken)
	{
		foreach (var documentId in changedSolution.GetChanges(originalSolution).GetProjectChanges().SelectMany(static project => project.GetChangedDocuments()))
		{
			var document = changedSolution.GetDocument(documentId);
			if (document is null
				|| await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is not SyntaxNode root
				|| await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is not SemanticModel semanticModel
				|| !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols)
				|| root.GetAnnotatedNodes(changedCodeAnnotation).Any(node => HasError(node, semanticModel, symbols, cancellationToken)))
			{
				return false;
			}
		}

		return true;
	}

	static bool HasError(SyntaxNode changedNode, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		var call = changedNode is ExpressionSyntax ? changedNode.FirstAncestorOrSelf<ArgumentSyntax>()?.Parent?.Parent as InvocationExpressionSyntax : null;

		return semanticModel.GetDiagnostics((call ?? changedNode).Span, cancellationToken).Any(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
			|| (call is not null && new StyleForAnotherControlFinder(semanticModel, symbols, cancellationToken).FindInCall(call) is not null);
	}
}
