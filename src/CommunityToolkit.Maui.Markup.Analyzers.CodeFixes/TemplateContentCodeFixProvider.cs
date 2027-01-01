using System.Collections.Immutable;
using System.Composition;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers one fix for MCTM014, when what the template creates tells what was meant: leave out a page or cell around a view, put a view in the page that is needed,
/// use a template that was created inside another one, give a layout its DataTemplateSelector as its ItemTemplateSelector, give a Header the view instead of a function that creates it, or give a template to HeaderTemplate instead of Header.
/// It offers none for a type with content of its own, such as <c>() => new PersonPage()</c> in a CollectionView.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(TemplateContentCodeFixProvider)), Shared]
public sealed class TemplateContentCodeFixProvider : CodeFixProvider
{
	public const string UseItemTemplateSelectorEquivalenceKey = "UseItemTemplateSelector";
	public const string UseInnerTemplateEquivalenceKey = "UseInnerTemplate";
	public const string LeaveOutParentEquivalenceKey = "LeaveOutParent";
	public const string AddPageEquivalenceKey = "AddPage";
	public const string PassCreatedContentEquivalenceKey = "PassCreatedContent";
	public const string UseTemplatePropertyEquivalenceKey = "UseTemplateProperty";

	const string itemTemplate = "ItemTemplate";
	const string itemTemplateSelector = "ItemTemplateSelector";
	const string templateSuffix = "Template";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [TemplateContentAnalyzer.DiagnosticId];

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
			var span = diagnostic.Location.SourceSpan;
			foreach (var node in root.FindNode(span, getInnermostNodeForTie: true).AncestorsAndSelf())
			{
				if (TemplateContentAnalyzer.TryGetTemplateValue(node, semanticModel, symbols, cancellationToken, out var value) && value.Expression.Span.Contains(span))
				{
					RegisterFix(node, value, diagnostic);
					break;
				}
			}
		}

		void RegisterFix(SyntaxNode place, TemplateValue value, Diagnostic diagnostic)
		{
			if (value.IsSelectorForItemTemplateOfLayout(semanticModel, symbols, cancellationToken))
			{
				if (TryRename(place, value, static name => name.Replace(itemTemplate, itemTemplateSelector), out var oldName, out var newName))
				{
					Register(CodeFixResources.UseItemTemplateSelectorTitle, UseItemTemplateSelectorEquivalenceKey, oldName, newName);
				}

				return;
			}

			if (value.IsFunctionForValueProperty(semanticModel, cancellationToken))
			{
				if (TryGetCreatedContent(value.Expression, semanticModel, cancellationToken, out var createdContent))
				{
					Register(CodeFixResources.PassCreatedContentTitle, PassCreatedContentEquivalenceKey, value.Expression, createdContent);
				}

				return;
			}

			if (value.IsTemplateForValueProperty(semanticModel, symbols, cancellationToken))
			{
				// .NET MAUI's template properties don't all choose from a selector, so only a template moves
				if (!symbols.DerivesFrom(semanticModel.GetTypeInfo(value.Expression, cancellationToken).Type, symbols.DataTemplateSelector)
					&& TryRename(place, value, static name => name + templateSuffix, out var oldName, out var newName)
					&& !IsAlreadySet(place, newName.Identifier.ValueText))
				{
					Register(string.Format(CultureInfo.InvariantCulture, CodeFixResources.UseTemplatePropertyTitle, value.Property.Name + templateSuffix), UseTemplatePropertyEquivalenceKey, oldName, newName);
				}

				return;
			}

			var content = value.FindWrongContent(semanticModel, symbols, cancellationToken).FirstOrDefault(content => TemplateContentAnalyzer.GetTypeName(content.Creator).Span == diagnostic.Location.SourceSpan);
			// Set and Bind on a template change what it creates, so these fixes would give them to another object or drop them
			if (content.Creator is null || content.Template is InvocationExpressionSyntax)
			{
				return;
			}

			if (TryGetInnerTemplate(content, value, semanticModel, symbols, out var innerTemplate))
			{
				Register(CodeFixResources.UseInnerTemplateTitle, UseInnerTemplateEquivalenceKey, content.Template, innerTemplate);
			}
			else if (TryGetOnlyChild(content, value, semanticModel, symbols, cancellationToken, out var child))
			{
				Register(string.Format(CultureInfo.InvariantCulture, CodeFixResources.LeaveOutParentTitle, MarkupSymbols.GetDisplayName(content.Type)), LeaveOutParentEquivalenceKey, content.Creator, child);
			}
			else if (TryPutInPage(content, value, semanticModel, symbols, out var page))
			{
				Register(CodeFixResources.AddPageTitle, AddPageEquivalenceKey, content.Creator, page);
			}

			void Register(string title, string equivalenceKey, SyntaxNode oldNode, SyntaxNode newNode)
			{
				var replacement = newNode.WithTriviaFrom(oldNode);
				// This project sees only its own platform's branch of an #if, so the fix would drop or break the others
				if (!HasConditionalCode(oldNode.DescendantTrivia(oldNode.Span)) && !FluentChain.IsContinuedByCallOfAnotherPlatform(oldNode) && CountComments(replacement) >= CountComments(oldNode))
				{
					context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(oldNode, replacement))), equivalenceKey), diagnostic);
				}
			}
		}
	}

	static bool HasConditionalCode(IEnumerable<SyntaxTrivia> trivia) => trivia.Any(static trivia => trivia.Kind()
		is SyntaxKind.IfDirectiveTrivia or SyntaxKind.ElifDirectiveTrivia or SyntaxKind.ElseDirectiveTrivia or SyntaxKind.EndIfDirectiveTrivia or SyntaxKind.DisabledTextTrivia);

	static int CountComments(SyntaxNode node) => node.DescendantTrivia().Count(static trivia => trivia.Kind()
		is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
		or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia);

	static bool TryRename(SyntaxNode place, TemplateValue value, Func<string, string> getNewName, [NotNullWhen(true)] out SimpleNameSyntax? oldName, [NotNullWhen(true)] out SimpleNameSyntax? newName)
	{
		var member = place switch
		{
			// The parameter of the other method has another name
			InvocationExpressionSyntax call when call.ArgumentList.Arguments.All(static argument => argument.NameColon is null) => call.Expression,
			AssignmentExpressionSyntax assignment => assignment.Left,
			_ => null
		};

		oldName = member switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
			MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
			_ => member as SimpleNameSyntax
		};
		newName = oldName?.WithIdentifier(SyntaxFactory.Identifier(getNewName(oldName.Identifier.ValueText)));

		// An #if around the value can give another platform a value that needs the old name
		return newName is not null && !HasConditionalCode(value.Expression.GetLeadingTrivia());
	}

	/// <summary>Whether the same object initializer or chain of calls sets this member too, so that a second one would replace it.</summary>
	static bool IsAlreadySet(SyntaxNode place, string memberName)
	{
		var chain = place switch
		{
			InvocationExpressionSyntax call => FluentChain.FromCall(call),
			{ Parent: InitializerExpressionSyntax { Parent: BaseObjectCreationExpressionSyntax creation } } => FluentChain.FromRoot(creation),
			_ => null
		};

		return chain is not null
			&& (chain.Calls.Any(call => call.Expression is MemberAccessExpressionSyntax memberAccess && memberAccess.Name.Identifier.ValueText == memberName)
				|| (chain.Root is BaseObjectCreationExpressionSyntax { Initializer: InitializerExpressionSyntax initializer }
					&& initializer.Expressions.OfType<AssignmentExpressionSyntax>().Any(assignment => assignment.Left is IdentifierNameSyntax property && property.Identifier.ValueText == memberName)));
	}

	static bool TryGetCreatedContent(ExpressionSyntax function, SemanticModel semanticModel, CancellationToken cancellationToken, [NotNullWhen(true)] out ExpressionSyntax? createdContent)
	{
		createdContent = FluentChain.StripParentheses(function) switch
		{
			ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 0, ExpressionBody: ExpressionSyntax body } lambda when lambda.AsyncKeyword.IsKind(SyntaxKind.None)
				=> Alignment.MoveTo(body, function),
			AnonymousFunctionExpressionSyntax => null,
			ExpressionSyntax methodName => semanticModel.GetMemberGroup(methodName, cancellationToken).OfType<IMethodSymbol>()
				.Any(static method => method.Parameters.All(static parameter => parameter.IsOptional || parameter.IsParams))
					? SyntaxFactory.InvocationExpression(methodName.WithoutTrivia())
					: null
		};

		return createdContent is not null;
	}

	/// <summary>Finds the template that <c>.ItemTemplate(() => new DataTemplate(...))</c> and <c>.ItemTemplate(CreateTemplate)</c> were meant to use.</summary>
	static bool TryGetInnerTemplate(CreatedContent content, TemplateValue value, SemanticModel semanticModel, MarkupSymbols symbols, [NotNullWhen(true)] out ExpressionSyntax? innerTemplate)
	{
		innerTemplate = null;

		var neededTemplateType = value.Property.Name is "ControlTemplate" ? symbols.ControlTemplate : symbols.DataTemplate;
		if (neededTemplateType is null
			|| !semanticModel.Compilation.ClassifyConversion(content.Type, neededTemplateType).IsImplicit
			|| symbols.DerivesFrom(content.Type, symbols.DataTemplateSelector))
		{
			return false;
		}

		innerTemplate = content switch
		{
			{ Creator: SimpleNameSyntax or MemberAccessExpressionSyntax } when semanticModel.GetSymbolInfo(content.Creator).Symbol is IMethodSymbol => SyntaxFactory.InvocationExpression(content.Creator.WithoutTrivia()),
			_ when FluentChain.GetContainingNode(content.Creator, out _) is LambdaExpressionSyntax => Alignment.MoveTo(content.Creator, content.Template),
			_ => null
		};

		return innerTemplate is not null;
	}

	/// <summary>Finds the view in a page or cell that holds nothing else, as in <c>new ViewCell { View = new Grid() }</c>, which a ListView needs and a CollectionView can't show.</summary>
	static bool TryGetOnlyChild(CreatedContent content, TemplateValue value, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken, [NotNullWhen(true)] out ExpressionSyntax? child)
	{
		child = null;

		if (content.Creator is not BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 }, Initializer.Expressions: [AssignmentExpressionSyntax assignment] }
			|| semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is not IPropertySymbol property
			|| !symbols.IsChildContentProperty(property)
			// A subclass, such as an app's own cell, can add more in its constructor
			|| !SymbolEqualityComparer.Default.Equals(content.Type, property.ContainingType)
			|| !CanCreate(semanticModel.GetTypeInfo(assignment.Right, cancellationToken).Type, value, semanticModel, symbols))
		{
			return false;
		}

		child = Alignment.MoveTo(assignment.Right, content.Creator);
		return true;
	}

	static bool TryPutInPage(CreatedContent content, TemplateValue value, SemanticModel semanticModel, MarkupSymbols symbols, [NotNullWhen(true)] out ExpressionSyntax? page)
	{
		page = null;

		if (value.Property.ContentTypeName is not "Page"
			|| symbols.ContentPage is null
			|| !symbols.DerivesFrom(content.Type, symbols.FindControlsType("View"))
			|| FluentChain.GetContainingNode(content.Creator, out _) is not (LambdaExpressionSyntax or ReturnStatementSyntax))
		{
			return false;
		}

		page = SyntaxFactory.ParseExpression(WritePage(content.Creator, symbols.ContentPage.ToMinimalDisplayString(semanticModel, content.Creator.SpanStart)), options: content.Creator.SyntaxTree.Options);
		return true;
	}

	static string WritePage(ExpressionSyntax view, string pageType)
	{
		var text = view.WithoutTrivia().ToFullString();
		var lineBreak = text.IndexOf('\n');
		if (lineBreak < 0)
		{
			return $"new {pageType} {{ Content = {text} }}";
		}

		var newLine = lineBreak > 0 && text[lineBreak - 1] is '\r' ? "\r\n" : "\n";
		var indentation = Alignment.GetLineIndentation(view);
		var contentIndentation = indentation + Alignment.GetIndentationStep(indentation);
		var movedView = new Alignment(indentation, contentIndentation, StartsLine: false).MoveLinesOf(view).WithoutTrivia().ToFullString();

		return $"new {pageType}{newLine}{indentation}{{{newLine}{contentIndentation}Content = {movedView}{newLine}{indentation}}}";
	}

	static bool CanCreate(ITypeSymbol? type, TemplateValue value, SemanticModel semanticModel, MarkupSymbols symbols)
		=> type is not null && value.Property.ContentTypeName is string contentTypeName && symbols.FindControlsType(contentTypeName) is INamedTypeSymbol neededType && semanticModel.Compilation.ClassifyConversion(type, neededType).IsImplicit;
}