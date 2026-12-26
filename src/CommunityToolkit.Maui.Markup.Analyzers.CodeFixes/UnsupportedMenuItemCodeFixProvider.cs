using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers one fix for MCTM023: create a MenuFlyoutItem instead, and keep everything else.
/// It offers none when the changed code wouldn't compile or would do something else without saying so, such as bind another property.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnsupportedMenuItemCodeFixProvider)), Shared]
public sealed class UnsupportedMenuItemCodeFixProvider : CodeFixProvider
{
	public const string UseMenuFlyoutItemEquivalenceKey = "UseMenuFlyoutItem";

	const string menuFlyoutItemName = "MenuFlyoutItem";
	const string rootNamespaceName = "Microsoft";
	const string qualifiedMenuFlyoutItemName = rootNamespaceName + ".Maui.Controls." + menuFlyoutItemName;

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [UnsupportedMenuItemAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => DocumentBasedFixAllProvider.Create(FixAllInDocumentAsync);

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
		if (root is null)
		{
			return;
		}

		foreach (var diagnostic in context.Diagnostics)
		{
			if (FindCreation(root, diagnostic) is BaseObjectCreationExpressionSyntax creation
				&& await TryChangeToMenuFlyoutItemAsync(context.Document, creation, context.CancellationToken).ConfigureAwait(false) is Document changedDocument)
			{
				context.RegisterCodeFix(CodeAction.Create(CodeFixResources.UseMenuFlyoutItemTitle, _ => Task.FromResult(changedDocument), UseMenuFlyoutItemEquivalenceKey), diagnostic);
			}
		}
	}

	static async Task<Document?> FixAllInDocumentAsync(FixAllContext context, Document document, ImmutableArray<Diagnostic> diagnostics)
	{
		var root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
		if (root is null)
		{
			return document;
		}

		// A variable that is passed to two calls has two diagnostics and one creation
		var creations = diagnostics.Select(diagnostic => FindCreation(root, diagnostic)).OfType<BaseObjectCreationExpressionSyntax>().Distinct().ToList();
		var annotations = creations.ToDictionary(static creation => (SyntaxNode)creation, static _ => new SyntaxAnnotation());
		document = document.WithSyntaxRoot(root.ReplaceNodes(annotations.Keys, (creation, changed) => changed.WithAdditionalAnnotations(annotations[creation])));

		foreach (var creation in creations)
		{
			var currentRoot = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
			if (currentRoot?.GetAnnotatedNodes(annotations[creation]).FirstOrDefault() is BaseObjectCreationExpressionSyntax currentCreation
				&& await TryChangeToMenuFlyoutItemAsync(document, currentCreation, context.CancellationToken).ConfigureAwait(false) is Document changedDocument)
			{
				document = changedDocument;
			}
		}

		return document;
	}

	static BaseObjectCreationExpressionSyntax? FindCreation(SyntaxNode root, Diagnostic diagnostic)
		=> diagnostic.AdditionalLocations is [Location location, ..]
			? root.FindNode(location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<BaseObjectCreationExpressionSyntax>()
			: null;

	static async Task<Document?> TryChangeToMenuFlyoutItemAsync(Document document, BaseObjectCreationExpressionSyntax creation, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null
			|| !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols)
			|| symbols is not { MenuFlyoutItem: INamedTypeSymbol menuFlyoutItem, MenuItem: INamedTypeSymbol menuItem }
			|| semanticModel.GetTypeInfo(creation, cancellationToken).Type is not INamedTypeSymbol createdType)
		{
			return null;
		}

		var member = FindContainingMember(creation);
		if (IsUsedByAnotherPlatform(creation, member)
			|| WouldChangeSilently(member, createdType, menuFlyoutItem, menuItem, semanticModel, symbols, cancellationToken))
		{
			return null;
		}

		var changedCreation = new SyntaxAnnotation();
		var declaredType = FindDeclaredType(creation) is TypeSyntax type
			&& semanticModel.GetTypeInfo(type, cancellationToken).Type is ITypeSymbol declared
			&& !semanticModel.Compilation.ClassifyCommonConversion(menuFlyoutItem, declared).IsImplicit
				? type
				: null;

		SyntaxNode[] changedNodes = declaredType is null ? [creation] : [creation, declaredType];
		var changedRoot = root.ReplaceNodes(changedNodes, (original, _) => original == creation
			? CreateMenuFlyoutItem(creation, semanticModel, menuFlyoutItem).WithAdditionalAnnotations(changedCreation)
			: GetMenuFlyoutItemName((TypeSyntax)original, semanticModel, menuFlyoutItem));

		var changedDocument = document.WithSyntaxRoot(changedRoot);
		changedRoot = await changedDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var changedModel = await changedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (changedRoot is null || changedModel is null
			|| changedRoot.GetAnnotatedNodes(changedCreation).FirstOrDefault() is not SyntaxNode checkedCreation)
		{
			return null;
		}

		var changedMember = FindContainingMember(checkedCreation);

		return HasNewError(semanticModel, member, changedModel, changedMember, cancellationToken)
			|| !GetCalledMethods(semanticModel, member, cancellationToken).SequenceEqual(GetCalledMethods(changedModel, changedMember, cancellationToken), StringComparer.Ordinal)
				? null
				: changedDocument;
	}

	static ObjectCreationExpressionSyntax CreateMenuFlyoutItem(BaseObjectCreationExpressionSyntax creation, SemanticModel semanticModel, INamedTypeSymbol menuFlyoutItem)
		=> creation is ObjectCreationExpressionSyntax explicitCreation
			? explicitCreation.WithType(GetMenuFlyoutItemName(explicitCreation.Type, semanticModel, menuFlyoutItem))
			: SyntaxFactory.ObjectCreationExpression(
				creation.NewKeyword.TrailingTrivia.Count is 0 ? creation.NewKeyword.WithTrailingTrivia(SyntaxFactory.Space) : creation.NewKeyword,
				CreateName(creation.SpanStart, semanticModel, menuFlyoutItem),
				creation.ArgumentList,
				creation.Initializer);

	// A name that already says the namespace keeps it, with the comments inside it
	static TypeSyntax GetMenuFlyoutItemName(TypeSyntax name, SemanticModel semanticModel, INamedTypeSymbol menuFlyoutItem) => name switch
	{
		NullableTypeSyntax nullable => nullable.WithElementType(GetMenuFlyoutItemName(nullable.ElementType, semanticModel, menuFlyoutItem)),
		QualifiedNameSyntax { Right: IdentifierNameSyntax right } qualified => qualified.WithRight(Rename(right)),
		AliasQualifiedNameSyntax { Name: IdentifierNameSyntax right } qualified => qualified.WithName(Rename(right)),
		_ => CreateName(name.SpanStart, semanticModel, menuFlyoutItem).WithTriviaFrom(name)
	};

	/// <summary>Writes the shortest name that means .NET MAUI's MenuFlyoutItem at this position, also when the app has a class of that name.</summary>
	static TypeSyntax CreateName(int position, SemanticModel semanticModel, INamedTypeSymbol menuFlyoutItem)
	{
		if (IsOnlyMeaning(position, semanticModel, menuFlyoutItemName, menuFlyoutItem))
		{
			return SyntaxFactory.IdentifierName(menuFlyoutItemName);
		}

		var rootNamespace = semanticModel.Compilation.GlobalNamespace.GetNamespaceMembers().Single(static member => member.Name is rootNamespaceName);

		return SyntaxFactory.ParseTypeName(IsOnlyMeaning(position, semanticModel, rootNamespaceName, rootNamespace)
			? qualifiedMenuFlyoutItemName
			: "global::" + qualifiedMenuFlyoutItemName);
	}

	static bool IsOnlyMeaning(int position, SemanticModel semanticModel, string name, ISymbol symbol)
		=> semanticModel.LookupNamespacesAndTypes(position, name: name) is [ISymbol found] && SymbolEqualityComparer.Default.Equals(found, symbol);

	static IdentifierNameSyntax Rename(IdentifierNameSyntax name)
		=> name.WithIdentifier(SyntaxFactory.Identifier(menuFlyoutItemName).WithTriviaFrom(name.Identifier));

	/// <summary>Finds the type of the local whose value starts with this creation, when the declaration names it.</summary>
	static TypeSyntax? FindDeclaredType(ExpressionSyntax creation)
	{
		var value = creation;
		while (true)
		{
			switch (value.Parent)
			{
				case ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax or SwitchExpressionSyntax or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression }:
				case ConditionalExpressionSyntax conditional when conditional.Condition != value:
					value = (ExpressionSyntax)value.Parent;
					break;

				case SwitchExpressionArmSyntax { Parent: SwitchExpressionSyntax switchExpression }:
					value = switchExpression;
					break;

				case MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax call } memberAccess when memberAccess.Expression == value:
					value = call;
					break;

				case EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type: { IsVar: false } type } } }:
					return type;

				default:
					return null;
			}
		}
	}

	static SyntaxNode FindContainingMember(SyntaxNode node)
		=> node.Ancestors().FirstOrDefault(static ancestor => ancestor is MemberDeclarationSyntax and not GlobalStatementSyntax) ?? node.SyntaxTree.GetRoot();

	/// <summary>Whether the code would still compile and then do something else.</summary>
	static bool WouldChangeSilently(SyntaxNode member, INamedTypeSymbol createdType, INamedTypeSymbol menuFlyoutItem, INamedTypeSymbol menuItem, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		// Bind without a property binds Command on a ToolbarItem or SwipeItem, and Text on a MenuFlyoutItem
		if (!SymbolEqualityComparer.Default.Equals(createdType, menuItem)
			&& member.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(call => IsBindToDefaultProperty(call, createdType, semanticModel, symbols, cancellationToken)))
		{
			return true;
		}

		// `(ToolbarItem)sender` still compiles in a handler, and throws for a MenuFlyoutItem
		if (member.DescendantNodes()
			.OfType<ExpressionSyntax>()
			.Any(expression => IsTypeTest(expression)
				&& semanticModel.GetTypeInfo(expression, cancellationToken).Type is INamedTypeSymbol testedType
				&& symbols.DerivesFrom(createdType, testedType)
				&& !symbols.DerivesFrom(menuFlyoutItem, testedType)))
		{
			return true;
		}

		// `SwipeItem.IsVisibleProperty` still compiles for a MenuFlyoutItem, which doesn't have that property
		return member.DescendantNodes()
			.OfType<SimpleNameSyntax>()
			.Any(name => semanticModel.GetSymbolInfo(name, cancellationToken).Symbol is IFieldSymbol { IsStatic: true } field
				&& field.Name.EndsWith("Property", StringComparison.Ordinal)
				&& symbols.DerivesFrom(createdType, field.ContainingType)
				&& !symbols.DerivesFrom(menuFlyoutItem, field.ContainingType));
	}

	// The parser reads the type in `is not ToolbarItem`, `case ToolbarItem:` and a switch arm as a constant
	static bool IsTypeTest(ExpressionSyntax expression) => expression.Parent switch
	{
		CastExpressionSyntax cast => cast.Type == expression,
		DeclarationPatternSyntax or RecursivePatternSyntax or ConstantPatternSyntax or CaseSwitchLabelSyntax => true,
		BinaryExpressionSyntax binary => binary.Right == expression && binary.Kind() is SyntaxKind.IsExpression or SyntaxKind.AsExpression,
		_ => false
	};

	// Code for another platform isn't in this syntax tree, so whether it still compiles can't be seen
	static bool IsUsedByAnotherPlatform(BaseObjectCreationExpressionSyntax creation, SyntaxNode member)
	{
		var statement = creation.FirstAncestorOrSelf<StatementSyntax>() ?? member;

		return GetCodeForOtherPlatforms(statement).Any()
			|| (creation.FirstAncestorOrSelf<VariableDeclaratorSyntax>() is VariableDeclaratorSyntax declarator
				&& GetCodeForOtherPlatforms(member).Any(code => code.Contains(declarator.Identifier.ValueText, StringComparison.Ordinal)));

		static IEnumerable<string> GetCodeForOtherPlatforms(SyntaxNode node)
			=> node.DescendantTrivia(node.Span).Where(static trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia)).Select(static trivia => trivia.ToString());
	}

	static bool IsBindToDefaultProperty(InvocationExpressionSyntax call, INamedTypeSymbol createdType, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
		=> semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { Name: "Bind", ReducedFrom: IMethodSymbol, ReceiverType: INamedTypeSymbol receiverType } method
			&& symbols.IsMarkupFluentMethod(method)
			&& !method.Parameters.Any(static parameter => parameter.Type.Name is "BindableProperty")
			&& (symbols.DerivesFrom(receiverType, createdType) || symbols.DerivesFrom(createdType, receiverType));

	static bool HasNewError(SemanticModel semanticModel, SyntaxNode member, SemanticModel changedModel, SyntaxNode changedMember, CancellationToken cancellationToken)
	{
		var errors = GetErrors(semanticModel, member, cancellationToken).ToList();

		return GetErrors(changedModel, changedMember, cancellationToken).Any(error => !errors.Remove(error));
	}

	static IEnumerable<string> GetErrors(SemanticModel semanticModel, SyntaxNode member, CancellationToken cancellationToken)
		=> semanticModel.GetDiagnostics(member.Span, cancellationToken)
			.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
			.Select(static diagnostic => $"{diagnostic.Id} {diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)}");

	static IEnumerable<string> GetCalledMethods(SemanticModel semanticModel, SyntaxNode member, CancellationToken cancellationToken)
		=> member.DescendantNodes()
			.OfType<InvocationExpressionSyntax>()
			.Select(call => semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
				? (method.ReducedFrom ?? method).OriginalDefinition.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat)
				: string.Empty);
}