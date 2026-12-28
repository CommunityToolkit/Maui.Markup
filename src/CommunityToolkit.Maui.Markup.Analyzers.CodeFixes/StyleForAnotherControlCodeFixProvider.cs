using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers one fix for MCTM017. A style that is written in the call becomes a style for the control. A shared style never changes, because other controls use it: the control gets a copy next to it, or the one that is there already. A style that the code changes after its declaration gets no copy, which would lose the change.
/// The fix is offered only when the changed code compiles, the call means the style that the title names and it is no longer reported.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StyleForAnotherControlCodeFixProvider)), Shared]
public sealed class StyleForAnotherControlCodeFixProvider : CodeFixProvider
{
	public const string EquivalenceKeyPrefix = "UseStyleFor_";

	const string styleSuffix = "Style";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [StyleForAnotherControlAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => new StyleForAnotherControlFixAllProvider();

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		foreach (var diagnostic in context.Diagnostics)
		{
			if (await FindFixAsync(context.Document, diagnostic, context.CancellationToken).ConfigureAwait(false) is StyleFix fix)
			{
				context.RegisterCodeFix(CodeAction.Create(fix.Title, cancellationToken => StyleFix.ApplyAsync(context.Document.Project.Solution, fix.Changes, cancellationToken), fix.EquivalenceKey), diagnostic);
			}
		}
	}

	internal static async Task<StyleFix?> FindFixAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

		return root is not null
			&& semanticModel is not null
			&& MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols)
			&& root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is { Parent.Parent: InvocationExpressionSyntax call }
			&& new StyleForAnotherControlFinder(semanticModel, symbols, cancellationToken).FindInCall(call) is StyleForAnotherControl style
			&& await CreateFixAsync(document, style, semanticModel, symbols, cancellationToken).ConfigureAwait(false) is StyleFix fix
			&& await IsFixedAsync(document.Project.Solution, fix, cancellationToken).ConfigureAwait(false)
				? fix
				: null;
	}

	static async Task<StyleFix?> CreateFixAsync(Document document, StyleForAnotherControl style, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		var equivalenceKey = EquivalenceKeyPrefix + style.ControlType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

		if (GetMemberName(style.Style) is not SimpleNameSyntax styleName)
		{
			var inlineRewriter = new StyleRewriter(semanticModel, symbols, style.TargetType, style.ControlType, style.Style.SpanStart, cancellationToken);

			return inlineRewriter.TryRewrite(style.Style, out var newStyle)
				? new(CreateTitle(inlineRewriter.LeftOutPropertyNames, CodeFixResources.ChangeStyleTitle, MarkupSymbols.GetDisplayName(style.ControlType)), equivalenceKey, [(document.Id, new TextChange(style.Style.FullSpan, newStyle.ToFullString()))])
				: null;
		}

		if (semanticModel.GetSymbolInfo(styleName, cancellationToken).Symbol is not { DeclaringSyntaxReferences: [SyntaxReference reference] } sharedStyle
			|| document.Project.GetDocument(reference.SyntaxTree) is not Document declaringDocument
			|| await declaringDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is not SemanticModel declaringModel)
		{
			return null;
		}

		equivalenceKey += "_" + sharedStyle.ToDisplayString();
		var newName = CreateName(sharedStyle.Name, style.TargetType.Name, style.ControlType.Name);
		var callChange = (document.Id, new TextChange(styleName.Span, newName));

		// An earlier fix can have created it
		if (declaringModel.LookupSymbols(reference.Span.Start, sharedStyle is ILocalSymbol ? null : sharedStyle.ContainingType, newName) is [ISymbol existingStyle, ..])
		{
			return new(CreateTitle([], CodeFixResources.UseStyleTitle, newName), equivalenceKey, [callChange], existingStyle.ContainingSymbol.ToDisplayString());
		}

		if (await IsChangedAfterDeclarationAsync(sharedStyle, document.Project.Solution, cancellationToken).ConfigureAwait(false))
		{
			return null;
		}

		var rewriter = new StyleRewriter(declaringModel, symbols, style.TargetType, style.ControlType, reference.Span.Start, cancellationToken);

		return await reference.GetSyntaxAsync(cancellationToken).ConfigureAwait(false) is SyntaxNode declaration && CreateCopy(declaration, newName, rewriter) is var (sharedDeclaration, copy)
			? new(CreateTitle(rewriter.LeftOutPropertyNames, CodeFixResources.CreateStyleTitle, newName, sharedStyle.Name), equivalenceKey, [callChange, (declaringDocument.Id, new TextChange(new TextSpan(sharedDeclaration.FullSpan.End, 0), copy.ToFullString()))], sharedStyle.ContainingSymbol.ToDisplayString())
			: null;
	}

	static async Task<bool> IsChangedAfterDeclarationAsync(ISymbol style, Solution solution, CancellationToken cancellationToken)
	{
		foreach (var referencedSymbol in await SymbolFinder.FindReferencesAsync(style, solution, cancellationToken).ConfigureAwait(false))
		{
			foreach (var location in referencedSymbol.Locations)
			{
				if (await location.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is SyntaxNode root
					&& IsChanged(root.FindNode(location.Location.SourceSpan, getInnermostNodeForTie: true)))
				{
					return true;
				}
			}
		}

		return false;
	}

	// Add, BasedOn and the other methods of a style change it and return it, so any call on the style counts
	static bool IsChanged(SyntaxNode styleReference)
	{
		var expression = styleReference;
		while (expression.Parent is MemberAccessExpressionSyntax qualified && qualified.Name == expression)
		{
			expression = qualified;
		}

		var isCalled = false;
		while (true)
		{
			switch (expression.Parent)
			{
				case AssignmentExpressionSyntax assignment:
					return isCalled || assignment.Left == expression;
				case ConditionalAccessExpressionSyntax conditionalAccess when conditionalAccess.Expression == expression:
					return true;
				case InvocationExpressionSyntax invocation when invocation.Expression == expression:
					isCalled = true;
					break;
				case MemberAccessExpressionSyntax member when member.Expression == expression:
				case ElementAccessExpressionSyntax element when element.Expression == expression:
				case ParenthesizedExpressionSyntax:
				case PostfixUnaryExpressionSyntax:
					break;
				default:
					return isCalled;
			}

			expression = expression.Parent;
		}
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

		if (sharedDeclaration is null || type is null || IsInsideIfDirective(sharedDeclaration) || StyleForAnotherControlFinder.GetInitialValue(declaration) is not ExpressionSyntax value || !rewriter.TryRewrite(value, out var newValue))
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

	// The call names the copy on every platform, and a copy inside #if would be missing on the others
	static bool IsInsideIfDirective(SyntaxNode declaration)
		=> declaration.SyntaxTree.GetRoot().DescendantTrivia()
			.TakeWhile(trivia => trivia.SpanStart < declaration.SpanStart)
			.Sum(static trivia => trivia.Kind() switch { SyntaxKind.IfDirectiveTrivia => 1, SyntaxKind.EndIfDirectiveTrivia => -1, _ => 0 }) > 0;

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

	/// <summary>Whether the changed code compiles, and the call means the new style and is no longer reported. A public <c>Style&lt;LinkSpan&gt;</c>, for example, can't name an app's internal LinkSpan.</summary>
	static async Task<bool> IsFixedAsync(Solution solution, StyleFix fix, CancellationToken cancellationToken)
	{
		var changedSolution = await StyleFix.ApplyAsync(solution, fix.Changes, cancellationToken).ConfigureAwait(false);

		foreach (var documentChanges in fix.Changes.GroupBy(static change => change.DocumentId, static change => change.Change))
		{
			var document = changedSolution.GetDocument(documentChanges.Key);
			if (document is null
				|| await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is not SyntaxNode root
				|| await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is not SemanticModel semanticModel
				|| solution.GetDocument(documentChanges.Key) is not Document originalDocument
				|| await originalDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is not SemanticModel originalModel
				|| !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols)
				|| HasNewErrors(originalModel, semanticModel, cancellationToken))
			{
				return false;
			}

			var addedLength = 0;
			foreach (var change in documentChanges.OrderBy(static change => change.Span.Start))
			{
				var newLength = change.NewText?.Length ?? 0;
				var changedSpan = new TextSpan(change.Span.Start + addedLength, newLength);
				addedLength += newLength - change.Span.Length;

				// Only the copy of a shared style replaces nothing
				if (change.Span.IsEmpty)
				{
					continue;
				}

				var node = root.FindNode(changedSpan, getInnermostNodeForTie: true);

				// The call can have another style with the copy's name, such as one of its own class
				if ((fix.StyleContainerName is not null && semanticModel.GetSymbolInfo(node, cancellationToken).Symbol?.ContainingSymbol.ToDisplayString() != fix.StyleContainerName)
					|| (node.FirstAncestorOrSelf<ArgumentSyntax>()?.Parent?.Parent is InvocationExpressionSyntax call
						&& new StyleForAnotherControlFinder(semanticModel, symbols, cancellationToken).FindInCall(call) is not null))
				{
					return false;
				}
			}
		}

		return true;
	}

	static bool HasNewErrors(SemanticModel originalModel, SemanticModel changedModel, CancellationToken cancellationToken)
	{
		var originalErrorCounts = GetErrorIds(originalModel).GroupBy(static id => id).ToDictionary(static ids => ids.Key, static ids => ids.Count());

		return GetErrorIds(changedModel).GroupBy(static id => id)
			.Any(ids => ids.Count() > (originalErrorCounts.TryGetValue(ids.Key, out var originalCount) ? originalCount : 0));

		IEnumerable<string> GetErrorIds(SemanticModel model) => model.GetDiagnostics(cancellationToken: cancellationToken)
			.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
			.Select(static diagnostic => diagnostic.Id);
	}
}