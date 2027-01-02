using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Where the code proves a BindingContext from: the message names it so the developer can find the context that doesn't match.</summary>
enum BindingContextOrigin
{
	SetOnObject,
	SetOnLocal,
	Constructor,
	BaseConstructor,
	Inherited,
	ItemsSourceItem,
	ItemsSourceGroup,
	ItemsViewProperty,
	SelectedItem
}

/// <summary>A BindingContext type that the code proves, the expression that provides it, and where the code sets it (<paramref name="OwnerName"/> is the object or type that does).</summary>
readonly record struct ProvenBindingContext(ITypeSymbol Type, Location Source, BindingContextOrigin Origin, string OwnerName);

/// <summary>
/// Finds the BindingContext type an object is certain to have when its typed binding runs.
/// Every rule answers "unknown" unless the code leaves no other possibility, because the diagnostic is an error by default.
/// </summary>
sealed partial class BindingContextResolver(SemanticModel semanticModel, MarkupSymbols symbols, BindingContextWriterCache writerCache, CancellationToken cancellationToken)
{
	const int maximumParentDepth = 64;
	const int oneWayToSourceMode = 3;

	static readonly HashSet<string> propertiesThatChangeTheTreeOrItsContext = new(StringComparer.Ordinal)
	{
		"BindingContext", "Content", "View", "Children", "ControlTemplate",
		"ItemsSource", "ItemTemplate", "ItemTemplateSelector", "IsGrouped", "IsGroupingEnabled"
	};

	/// <summary>
	/// The DataTemplate subclass constructors that build the bound view, when <see cref="TryGetBindingContext"/> stops at their template.
	/// Its items are known only where the app uses the template, so the binding is checked when the compilation ends.
	/// </summary>
	public ImmutableArray<IMethodSymbol> TemplateSubclassConstructors { get; private set; } = [];

	/// <summary>
	/// Whether to find the BindingContext that the code sets without checking that no other code could change it. That check only ever turns a found context into an unknown one,
	/// and it is slow, because it reads the app's other types. So a binding that fits the context found this way needs no check.
	/// </summary>
	public bool SkipsContextChanges { get; init; }

	public static bool IsProvableType(ITypeSymbol? type)
		=> type is not null
			&& type.SpecialType is not SpecialType.System_Object
			&& type.TypeKind is not (TypeKind.Error or TypeKind.Dynamic or TypeKind.TypeParameter or TypeKind.Pointer or TypeKind.FunctionPointer)
			&& !ContainsTypeParameter(type)
			&& !HasUnknownBaseType(type);

	/// <summary>Whether this syntax places a new template as an ItemTemplate. It skips the many object creations that aren't templates before any semantic work.</summary>
	public static bool IsItemTemplatePlacement(ObjectCreationExpressionSyntax creation)
		=> FluentChain.GetContainingNode(FluentChain.FromRoot(creation).Outermost, out _) is
			AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "ItemTemplate" } or MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ItemTemplate" } }
			or ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ItemTemplate" or "Case" or "When" or "Default" } } }
			// A selector's items aren't checked here, but its templates are placed too
			|| FindFunctionReturning(FluentChain.FromRoot(creation).Outermost)?.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ItemTemplateSelector" } } or BaseObjectCreationExpressionSyntax };

	public bool TryGetBindingContext(InvocationExpressionSyntax bindingCall, out ProvenBindingContext context)
	{
		context = default;

		var chain = FluentChain.FromCall(bindingCall);
		var bindingCallIndex = chain.IndexOf(bindingCall);
		if (bindingCallIndex < 0)
		{
			return false;
		}

		return chain.Root switch
		{
			BaseObjectCreationExpressionSyntax creation => TryGetContextOfCreatedObject(creation, chain, bindingCallIndex, depth: 0, out context),
			ThisExpressionSyntax or BaseExpressionSyntax => AreCallsSafe(chain.Calls) && TryGetContextOfThis(chain, out context),
			IdentifierNameSyntax identifier => TryGetContextOfLocal(identifier, chain, bindingCallIndex, out context),
			_ => false
		};
	}

	/// <summary>The constructor that this new DataTemplate subclass calls. A plain DataTemplate is checked in its own file, so it returns false.</summary>
	public bool TryGetPlacedTemplateSubclassConstructor(ObjectCreationExpressionSyntax templateCreation, [NotNullWhen(true)] out IMethodSymbol? constructor)
	{
		constructor = semanticModel.GetSymbolInfo(templateCreation, cancellationToken).Symbol as IMethodSymbol;
		return constructor is not null && !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, symbols.DataTemplate);
	}

	/// <summary>Finds the item type that a new DataTemplate subclass gets as the only ItemTemplate of an ItemsView or BindableLayout.</summary>
	public bool TryGetItemContextOfPlacedTemplateSubclass(ObjectCreationExpressionSyntax templateCreation, out ProvenBindingContext itemContext)
	{
		itemContext = default;

		// An object initializer can replace LoadTemplate.
		return templateCreation.Initializer is null && TryGetContextOfTemplateContent(templateCreation, depth: 0, out itemContext) && itemContext.Origin is BindingContextOrigin.ItemsSourceItem;
	}

	// While a package isn't restored yet, a page that derives from one of its pages looks like a type that isn't a page
	static bool HasUnknownBaseType(ITypeSymbol type)
	{
		var baseType = type.BaseType;
		while (baseType is not null && baseType.TypeKind is not TypeKind.Error)
		{
			baseType = baseType.BaseType;
		}

		return baseType is not null;
	}

	static bool ContainsTypeParameter(ITypeSymbol type)
		=> type switch
		{
			ITypeParameterSymbol => true,
			IArrayTypeSymbol array => ContainsTypeParameter(array.ElementType),
			INamedTypeSymbol named => named.TypeArguments.Any(ContainsTypeParameter) || (named.ContainingType is INamedTypeSymbol containing && ContainsTypeParameter(containing)),
			_ => false
		};

	static bool IsObjectInitializerMember(AssignmentExpressionSyntax assignment)
		=> assignment.Left is IdentifierNameSyntax && assignment.Parent is InitializerExpressionSyntax initializer && initializer.IsKind(SyntaxKind.ObjectInitializerExpression);

	static bool IsThisMember(ExpressionSyntax target)
		=> target switch
		{
			IdentifierNameSyntax => target.Parent is not AssignmentExpressionSyntax assignment || !IsObjectInitializerMember(assignment),
			MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax } => true,
			_ => false
		};

	// An expression-bodied constructor runs like a block with one statement.
	static SyntaxList<SyntaxNode> GetBodyStatements(ConstructorDeclarationSyntax constructor)
		=> constructor.ExpressionBody is ArrowExpressionClauseSyntax expressionBody ? new SyntaxList<SyntaxNode>(expressionBody) : constructor.Body?.Statements ?? default(SyntaxList<StatementSyntax>);

	static bool IsStatement(SyntaxNode? node)
		=> node is StatementSyntax or ArrowExpressionClauseSyntax { Parent: ConstructorDeclarationSyntax };

	static SyntaxNode? GetStatementRunningExpression(ExpressionSyntax expression)
	{
		for (SyntaxNode? node = expression.Parent; node is not null; node = node.Parent)
		{
			switch (node)
			{
				case AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax:
					return null;
				case SyntaxNode statement when IsStatement(statement):
					return statement;
			}
		}

		return null;
	}

	// With two returns, the constructor's arguments can decide which view the template creates, as in () => CreateView(isCompact).
	static bool AlwaysReturnsTheSameView(MethodDeclarationSyntax viewFactory)
		=> viewFactory.Body is null
			|| viewFactory.Body.DescendantNodes(static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<ReturnStatementSyntax>().Count() is 1;

	bool TryGetContextOfCreatedObject(BaseObjectCreationExpressionSyntax creation, FluentChain chain, int? bindingCallIndex, int depth, out ProvenBindingContext context, int? placingCallIndex = null)
	{
		context = default;
		if (depth > maximumParentDepth)
		{
			return false;
		}

		var createdType = semanticModel.GetTypeInfo(creation, cancellationToken).Type;
		var isParent = bindingCallIndex is null;

		// A parent passes its context to the child only if its type doesn't set BindingContexts itself.
		if ((isParent && !KeepsInheritedBindingContexts(createdType)) || CouldInitializerChangeContext(creation))
		{
			return false;
		}

		if (chain.Calls.FirstOrDefault(IsBindingContextCall) is InvocationExpressionSyntax contextCall)
		{
			return TryGetContextOfBindingContextCall(creation, chain, contextCall, createdType, isParent, placingCallIndex is int callIndex ? chain.Calls[callIndex].ArgumentList : creation, out context);
		}

		if (FindObjectInitializerAssignment(creation, "BindingContext") is AssignmentExpressionSyntax bindingContextAssignment)
		{
			if (!symbols.IsBindingContext(semanticModel.GetSymbolInfo(bindingContextAssignment.Left, cancellationToken).Symbol)
				|| HasMembersThatCouldChangeContext(createdType as INamedTypeSymbol))
			{
				return false;
			}

			// A BindingContext set in code is never replaced by a parent's, so the binding sees this value when it's created.
			// For a parent, its children get it while its object initializer runs, or in the call that places them.
			var callsBeforeBinding = (bindingCallIndex ?? placingCallIndex) is int index ? chain.Calls.Take(index) : [];
			var origin = isParent ? BindingContextOrigin.Inherited : BindingContextOrigin.SetOnObject;
			return AreCallsSafe(callsBeforeBinding)
				&& !(isParent && CouldChangeContext(placingCallIndex is int placingIndex ? chain.Calls[placingIndex].ArgumentList : creation, ContextChangeQuestion.ContextInContent))
				&& TryGetAssignedType(bindingContextAssignment.Right, origin, MarkupSymbols.GetDisplayName(createdType), out context);
		}

		// Every call in the chain runs before the object is placed in its parent and receives the parent's context.
		if (!AreCallsSafe(chain.Calls) || (!isParent && !KeepsInheritedBindingContexts(createdType)))
		{
			return false;
		}

		return TryGetInheritedContext(chain.Outermost, depth + 1, out context);
	}

	bool TryGetInheritedContext(ExpressionSyntax placedExpression, int depth, out ProvenBindingContext context)
	{
		context = default;

		switch (FluentChain.GetContainingNode(placedExpression, out var expression))
		{
			case AssignmentExpressionSyntax { Left: IdentifierNameSyntax propertyName } assignment
				when assignment.Right == expression && IsObjectInitializerMember(assignment)
					&& assignment.Parent?.Parent is BaseObjectCreationExpressionSyntax parentCreation:
				return IsChildContentProperty(propertyName)
					&& TryGetContextOfCreatedObject(parentCreation, FluentChain.FromRoot(parentCreation), null, depth, out context);

			case InitializerExpressionSyntax collectionInitializer when collectionInitializer.IsKind(SyntaxKind.CollectionInitializerExpression):
				return GetLayoutOfChildrenInitializer(collectionInitializer, expression) is BaseObjectCreationExpressionSyntax layoutCreation
					&& TryGetContextOfCreatedObject(layoutCreation, FluentChain.FromRoot(layoutCreation), null, depth, out context);

			case ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax placingCall } when IsPlacingCall(placingCall):
				var parentChain = FluentChain.FromCall(placingCall);
				var titleViewCall = placingCall.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ShellTitleView" } ? placingCall : null;
				return parentChain.Root switch
				{
					BaseObjectCreationExpressionSyntax parentOfChain => TryGetContextOfCreatedObject(parentOfChain, parentChain, null, depth, out context, parentChain.IndexOf(placingCall)),
					ThisExpressionSyntax => FluentChain.GetContainingNode(parentChain.Outermost, out _) is SyntaxNode placingStatement and (ExpressionStatementSyntax or ArrowExpressionClauseSyntax)
						&& (titleViewCall is null
							? parentChain.Calls.All(call => call == placingCall || (semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method && IsHarmlessMarkupCall(call, method, new ContextChangeSearch(IncludesContentChanges: true))))
							// The page's Content can't take a title view away
							: AreCallsSafe(parentChain.Calls.Where(call => call != placingCall)))
						&& TryGetConstructorContext(placingStatement, out context, titleViewCall),
					_ => false
				};

			case AssignmentExpressionSyntax { Parent: SyntaxNode statement and (ExpressionStatementSyntax or ArrowExpressionClauseSyntax) } assignment
				when assignment.Right == expression && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
					&& IsThisMember(assignment.Left) && IsChildContentProperty(assignment.Left):
				return TryGetConstructorContext(statement, out context);

			case LambdaExpressionSyntax lambda when lambda.ExpressionBody == expression:
				return TryGetTemplateItemContext(lambda, depth, out context);

			case ArrowExpressionClauseSyntax { Parent: MethodDeclarationSyntax method }:
				TemplateSubclassConstructors = GetTemplateSubclassConstructors(method);
				return false;

			case ReturnStatementSyntax { Parent: BlockSyntax { Parent: MethodDeclarationSyntax method } }:
				TemplateSubclassConstructors = GetTemplateSubclassConstructors(method);
				return false;

			default:
				return false;
		}
	}

	/// <summary>
	/// The constructors that pass this method to <c>DataTemplate(Func&lt;object&gt;)</c>, as in <c>class StoryDataTemplate() : DataTemplate(CreateGrid)</c> or <c>base(() => CreateGrid())</c>.
	/// Only those in the method's own class declaration count, because this file's semantic model can't bind a partial class's other files.
	/// </summary>
	ImmutableArray<IMethodSymbol> GetTemplateSubclassConstructors(MethodDeclarationSyntax viewFactory)
		=> writerCache.GetOrAddTemplateSubclassConstructors(viewFactory, FindTemplateSubclassConstructors);

	ImmutableArray<IMethodSymbol> FindTemplateSubclassConstructors(MethodDeclarationSyntax viewFactory)
	{
		if (viewFactory.Parent is not TypeDeclarationSyntax typeDeclaration
			|| !AlwaysReturnsTheSameView(viewFactory)
			|| semanticModel.GetDeclaredSymbol(viewFactory, cancellationToken) is not IMethodSymbol viewFactoryMethod)
		{
			return [];
		}

		var primaryConstructorBaseCalls = typeDeclaration.BaseList?.Types.OfType<PrimaryConstructorBaseTypeSyntax>() ?? [];
		var constructorBaseCalls = typeDeclaration.Members.OfType<ConstructorDeclarationSyntax>().Select(static constructor => constructor.Initializer).OfType<ConstructorInitializerSyntax>();

		return
		[
			.. primaryConstructorBaseCalls.Where(baseCall => PassesOnly(baseCall.ArgumentList, viewFactoryMethod)).Select(GetTemplateSubclassConstructor)
				.Concat(constructorBaseCalls.Where(baseCall => PassesOnly(baseCall.ArgumentList, viewFactoryMethod)).Select(GetTemplateSubclassConstructor))
				.OfType<IMethodSymbol>()
		];
	}

	bool PassesOnly(ArgumentListSyntax baseArguments, IMethodSymbol viewFactory)
	{
		if (baseArguments.Arguments is not [var templateArgument])
		{
			return false;
		}

		var viewFactoryReference = FluentChain.StripParentheses(templateArgument.Expression) switch
		{
			ParenthesizedLambdaExpressionSyntax { ExpressionBody: InvocationExpressionSyntax viewFactoryCall } => viewFactoryCall,
			var methodGroup => methodGroup
		};

		return SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(viewFactoryReference, cancellationToken).Symbol, viewFactory);
	}

	/// <summary>
	/// The constructor of a class that derives directly from DataTemplate, given its base call. Its body must be empty:
	/// the view factory can't reach the template, so only that body could replace LoadTemplate or set values on every view.
	/// </summary>
	IMethodSymbol? GetTemplateSubclassConstructor(SyntaxNode baseCall)
	{
		var constructor = baseCall switch
		{
			PrimaryConstructorBaseTypeSyntax { Parent.Parent: TypeDeclarationSyntax typeDeclaration } => GetPrimaryConstructor(typeDeclaration),
			ConstructorInitializerSyntax { RawKind: (int)SyntaxKind.BaseConstructorInitializer, Parent: ConstructorDeclarationSyntax { Body.Statements.Count: 0 } declaration } => semanticModel.GetDeclaredSymbol(declaration, cancellationToken),
			_ => null
		};

		return SymbolEqualityComparer.Default.Equals(constructor?.ContainingType.BaseType, symbols.DataTemplate) ? constructor : null;
	}

	IMethodSymbol? GetPrimaryConstructor(TypeDeclarationSyntax typeDeclaration)
		=> semanticModel.GetDeclaredSymbol(typeDeclaration, cancellationToken)?.InstanceConstructors
			.FirstOrDefault(constructor => constructor.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax(cancellationToken) == typeDeclaration));

	bool IsControlsProperty(ExpressionSyntax propertyReference)
		=> semanticModel.GetSymbolInfo(propertyReference, cancellationToken).Symbol is IPropertySymbol property && symbols.IsControlsType(property.ContainingType);

	bool IsChildContentProperty(ExpressionSyntax propertyReference)
		=> semanticModel.GetSymbolInfo(propertyReference, cancellationToken).Symbol is IPropertySymbol property && symbols.IsChildContentProperty(property);

	BaseObjectCreationExpressionSyntax? GetLayoutOfChildrenInitializer(InitializerExpressionSyntax collectionInitializer, ExpressionSyntax element)
	{
		if (collectionInitializer.Parent is AssignmentExpressionSyntax { Left: IdentifierNameSyntax childrenName } childrenAssignment
			&& IsObjectInitializerMember(childrenAssignment)
			&& childrenAssignment.Parent?.Parent is BaseObjectCreationExpressionSyntax layoutCreation
			&& semanticModel.GetSymbolInfo(childrenName, cancellationToken).Symbol is IPropertySymbol childrenProperty
			&& symbols.IsLayoutChildrenProperty(childrenProperty))
		{
			return layoutCreation;
		}

		if (collectionInitializer.Parent is BaseObjectCreationExpressionSyntax creation
			&& symbols.DerivesFrom(semanticModel.GetTypeInfo(creation, cancellationToken).Type, symbols.Layout)
			&& semanticModel.GetCollectionInitializerSymbolInfo(element, cancellationToken).Symbol is IMethodSymbol addMethod
			&& symbols.IsControlsType(addMethod.ContainingType))
		{
			return creation;
		}

		return null;
	}

	bool TryGetContextOfThis(FluentChain chain, out ProvenBindingContext context)
	{
		context = default;
		return GetStatementRunningExpression(chain.Outermost) is SyntaxNode statement
			&& TryGetConstructorContext(statement, out context);
	}

	/// <summary>
	/// The context of a page or view whose constructor sets <c>BindingContext</c> once, in a top-level statement,
	/// and binds or builds its Content in another top-level statement. Both statements run, so the binding sees that context.
	/// </summary>
	bool TryGetConstructorContext(SyntaxNode useStatement, out ProvenBindingContext context, InvocationExpressionSyntax? titleViewCall = null)
	{
		context = default;

		if ((useStatement is ArrowExpressionClauseSyntax ? useStatement.Parent : (useStatement.Parent as BlockSyntax)?.Parent) is not ConstructorDeclarationSyntax constructor
			|| constructor.Modifiers.Any(SyntaxKind.StaticKeyword))
		{
			return false;
		}

		var facts = writerCache.GetOrAddConstructorFacts(constructor, _ => ScanConstructorForBindingContextWrites(constructor));
		if (!facts.WritesBindingContextAtMostOnceInTopLevelStatement)
		{
			return false;
		}

		if (facts.BindingContextStatement is not SyntaxNode bindingContextStatement)
		{
			return TryGetBaseConstructorContext(constructor, useStatement, titleViewCall is not null, out context);
		}

		var pageType = semanticModel.GetDeclaredSymbol(constructor, cancellationToken)?.ContainingType;
		if (facts.BindingContextValue is not ExpressionSyntax bindingContextValue
			|| CouldChainedCallChangeContext(bindingContextStatement)
			|| writerCache.CanChangeBindingContextDuringConstructor(pageType, constructor, cancellationToken) || CouldCallbackChangeContext(pageType))
		{
			return false;
		}

		var statements = GetBodyStatements(constructor);
		var useIndex = statements.IndexOf(useStatement);
		var bindingContextIndex = statements.IndexOf(bindingContextStatement);
		var couldChangeContext = useIndex > bindingContextIndex
			? statements.Skip(bindingContextIndex + 1).Take(useIndex - bindingContextIndex - 1).Any(statement => CouldChangeContext(statement, titleViewCall is null ? ContextChangeQuestion.ContextOrContent : ContextChangeQuestion.ContextBeforeTitleView))
			: statements.Skip(useIndex + 1).Take(bindingContextIndex - useIndex - 1).Any(statement => CouldChangeContext(statement, titleViewCall is null ? ContextChangeQuestion.ContextOrBuiltContent : ContextChangeQuestion.ContextOrTitleView))
				// Replaced before the page has a context, the title view never gets it
				|| (titleViewCall is not null && IsTitleViewReplacedInChain(titleViewCall));

		if (couldChangeContext || CouldChangeContext(useStatement, ContextChangeQuestion.ContextInContent))
		{
			return false;
		}

		return TryGetAssignedType(bindingContextValue, BindingContextOrigin.Constructor, constructor.Identifier.ValueText, out context);
	}

	BindingContextWriterCache.ConstructorBindingContextFacts ScanConstructorForBindingContextWrites(ConstructorDeclarationSyntax constructor)
	{
		SyntaxNode? bindingContextStatement = null;
		ExpressionSyntax? bindingContextValue = null;
		foreach (var write in FindBindingContextWrites(constructor))
		{
			if (bindingContextStatement is not null
				|| !write.IsSimpleWriteOfThis
				|| write.Statement is not SyntaxNode statement
				|| statement.Parent != (constructor.Body ?? (SyntaxNode)constructor))
			{
				return new BindingContextWriterCache.ConstructorBindingContextFacts(false, null, null);
			}

			bindingContextStatement = statement;
			bindingContextValue = write.Value;
		}

		return new BindingContextWriterCache.ConstructorBindingContextFacts(true, bindingContextStatement, bindingContextValue);
	}

	/// <summary>
	/// The context that a base page's constructor sets from a parameter, as in <c>BaseContentPage&lt;TViewModel&gt;(TViewModel viewModel) { base.BindingContext = viewModel; }</c>, also when base pages in between pass it on.
	/// Base constructors finish before the derived one starts, so the derived constructor's Content sees the argument it passed, typed as that argument.
	/// </summary>
	bool TryGetBaseConstructorContext(ConstructorDeclarationSyntax constructor, SyntaxNode useStatement, bool isTitleView, out ProvenBindingContext context)
	{
		context = default;

		if (constructor.Initializer is not ConstructorInitializerSyntax baseCall
			|| !baseCall.IsKind(SyntaxKind.BaseConstructorInitializer)
			|| FindContextArgument(baseCall, baseCall.ArgumentList, depth: 0, out var contextParameter) is not ExpressionSyntax argument
			|| semanticModel.GetDeclaredSymbol(constructor, cancellationToken)?.ContainingType is not INamedTypeSymbol type
			|| writerCache.CanChangeBindingContextDuringConstructor(type, constructor, cancellationToken)
			|| CouldCallbackChangeContext(type))
		{
			return false;
		}

		var statements = GetBodyStatements(constructor);
		var useIndex = statements.IndexOf(useStatement);

		return useIndex >= 0
			&& !statements.Take(useIndex).Any(statement => CouldChangeContext(statement, isTitleView ? ContextChangeQuestion.ContextBeforeTitleView : ContextChangeQuestion.ContextOrContent))
			&& !CouldChangeContext(useStatement, ContextChangeQuestion.ContextInContent)
			&& TryGetAssignedType(argument, BindingContextOrigin.BaseConstructor, MarkupSymbols.GetDisplayName(FindBaseType(type, contextParameter.TypeThatSetsContext)), out context);
	}

	/// <summary>The argument of this constructor call that becomes the BindingContext, when the called constructor sets the context from it or passes it on.</summary>
	ExpressionSyntax? FindContextArgument(SyntaxNode constructorCall, ArgumentListSyntax argumentList, int depth, out ContextParameter contextParameter)
	{
		contextParameter = default;

		// Code that doesn't compile yet can have constructors that call each other in a circle.
		if (depth > maximumParentDepth
			|| semanticModel.GetSymbolInfo(constructorCall, cancellationToken).Symbol is not IMethodSymbol { OriginalDefinition: IMethodSymbol { DeclaringSyntaxReferences: [var reference] } } calledConstructor
			// In an IDE, a base page in another project has source too, but this compilation can't read its symbols.
			|| !semanticModel.Compilation.ContainsSyntaxTree(reference.SyntaxTree))
		{
			return null;
		}

		if (writerCache.GetOrAddContextParameter(calledConstructor.OriginalDefinition, SkipsContextChanges, _ => FindContextParameter(reference.GetSyntax(cancellationToken), depth + 1)) is not ContextParameter foundParameter)
		{
			return null;
		}

		contextParameter = foundParameter;
		var parameter = calledConstructor.Parameters[foundParameter.Ordinal];
		var argument = TypedBindingCall.FindArgument(argumentList, calledConstructor, parameter.Name);

		// A params parameter gets an array, and a user-defined conversion makes another object: the context isn't the argument then.
		return argument is null || parameter.IsParams || semanticModel.GetConversion(argument.Expression, cancellationToken).IsUserDefined ? null : argument.Expression;
	}

	/// <summary>The parameter of this constructor, or primary constructor, that becomes the BindingContext.</summary>
	ContextParameter? FindContextParameter(SyntaxNode constructorDeclaration, int depth)
	{
		var resolver = GetResolverForFileOf(constructorDeclaration);

		return constructorDeclaration switch
		{
			ConstructorDeclarationSyntax constructor => resolver.FindContextParameterOfConstructor(constructor, depth),
			TypeDeclarationSyntax { BaseList.Types: [PrimaryConstructorBaseTypeSyntax baseCall, ..] } type => resolver.FindPassedOnParameter(type, baseCall, baseCall.ArgumentList, depth),
			_ => null
		};
	}

	// Base pages and controls are usually in other files. The compiler keeps the semantic models of the files it is analyzing, and each answer is cached, so few files are bound twice.
#pragma warning disable RS1030
	BindingContextResolver GetResolverForFileOf(SyntaxNode node)
		=> node.SyntaxTree == semanticModel.SyntaxTree ? this : new(semanticModel.Compilation.GetSemanticModel(node.SyntaxTree), symbols, writerCache, cancellationToken) { SkipsContextChanges = SkipsContextChanges };
#pragma warning restore RS1030

	ContextParameter? FindContextParameterOfConstructor(ConstructorDeclarationSyntax constructor, int depth)
	{
		var statements = GetBodyStatements(constructor);
		var contextWrites = FindBindingContextWrites(constructor).ToList();

		if (contextWrites.Count is 0)
		{
			return constructor.Initializer is ConstructorInitializerSyntax nextCall
				&& !statements.Any(statement => CouldChangeContext(statement, ContextChangeQuestion.ContextInBaseConstructor))
					? FindPassedOnParameter(constructor, nextCall, nextCall.ArgumentList, depth)
					: null;
		}

		if (contextWrites is not [{ IsSimpleWriteOfThis: true, Value: ExpressionSyntax value } contextWrite]
			|| constructor.Initializer is ConstructorInitializerSyntax { RawKind: (int)SyntaxKind.ThisConstructorInitializer }
			|| (contextWrite.Expression is AssignmentExpressionSyntax assignment && !symbols.IsBindingContext(semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol))
			|| semanticModel.GetSymbolInfo(value, cancellationToken).Symbol is not IParameterSymbol parameter
			|| !IsParameterOf(parameter, constructor)
			|| IsChangedIn(constructor.Body, parameter))
		{
			return null;
		}

		if (contextWrite.Statement is not SyntaxNode contextStatement
			|| contextStatement.Parent != (constructor.Body ?? (SyntaxNode)constructor)
			|| CouldChainedCallChangeContext(contextStatement))
		{
			return null;
		}

		var contextIndex = statements.IndexOf(contextStatement);
		if (statements.Take(contextIndex).Any(CanReturn) || statements.Skip(contextIndex + 1).Any(statement => CouldChangeContext(statement, ContextChangeQuestion.ContextInBaseConstructor)))
		{
			return null;
		}

		return new(parameter.Ordinal, parameter.ContainingType.OriginalDefinition);
	}

	/// <summary>The parameter that a base page's constructor passes on, as in <c>BasePage&lt;TViewModel&gt;(TViewModel viewModel) : BasePage(viewModel)</c>.</summary>
	ContextParameter? FindPassedOnParameter(SyntaxNode constructor, SyntaxNode constructorCall, ArgumentListSyntax argumentList, int depth)
		=> FindContextArgument(constructorCall, argumentList, depth, out var contextParameter) is ExpressionSyntax argument
			&& semanticModel.GetSymbolInfo(argument, cancellationToken).Symbol is IParameterSymbol parameter
			&& IsParameterOf(parameter, constructor)
				? contextParameter with { Ordinal = parameter.Ordinal }
				: null;

	// While a constructor is being changed into a primary constructor, the other constructors can still name its parameters.
	static bool IsParameterOf(IParameterSymbol parameter, SyntaxNode constructor)
		=> parameter.ContainingSymbol.DeclaringSyntaxReferences.Any(reference => reference.SyntaxTree == constructor.SyntaxTree && reference.Span == constructor.Span);

	static INamedTypeSymbol? FindBaseType(INamedTypeSymbol type, INamedTypeSymbol baseTypeDefinition)
	{
		var current = type.BaseType;
		while (current is not null && !SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseTypeDefinition))
		{
			current = current.BaseType;
		}

		return current;
	}

	static bool CanReturn(SyntaxNode statement)
		=> statement.DescendantNodesAndSelf(static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).Any(static node => node is ReturnStatementSyntax);

	static bool IsNameOf(InvocationExpressionSyntax invocation)
		=> invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" };

	// A local function declared after the binding can still run before it.
	static bool IsInLocalFunctionOf(SyntaxNode methodBody, SyntaxNode reference)
		=> reference.Ancestors().TakeWhile(ancestor => ancestor != methodBody).Any(static ancestor => ancestor is LocalFunctionStatementSyntax);

	static LambdaExpressionSyntax? FindFunctionReturning(ExpressionSyntax value)
	{
		SyntaxNode current = value;
		while (current.Parent is ParenthesizedExpressionSyntax or SwitchExpressionArmSyntax or SwitchExpressionSyntax
			|| (current.Parent is ConditionalExpressionSyntax conditional && conditional.Condition != current))
		{
			current = current.Parent;
		}

		return current.Parent switch
		{
			LambdaExpressionSyntax lambda when lambda.ExpressionBody == current => lambda,
			ReturnStatementSyntax statement => statement.Ancestors().FirstOrDefault(static ancestor => ancestor is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or MemberDeclarationSyntax) as LambdaExpressionSyntax,
			_ => null
		};
	}

	static bool ReferencesItemsProperty(InvocationExpressionSyntax call, string templateName, string contextPropertyName)
		=> call.ArgumentList.DescendantNodes().OfType<IdentifierNameSyntax>().Any(identifier
			=> (contextPropertyName is "ItemsSource" && identifier.Identifier.ValueText is "ItemTemplateProperty" or "ItemTemplateSelectorProperty" or "IsGroupedProperty" or "IsGroupingEnabledProperty")
				|| string.Equals(identifier.Identifier.ValueText, $"{templateName}Property", StringComparison.Ordinal)
				|| string.Equals(identifier.Identifier.ValueText, $"{contextPropertyName}Property", StringComparison.Ordinal));

	static AssignmentExpressionSyntax? FindObjectInitializerAssignment(BaseObjectCreationExpressionSyntax creation, string memberName)
		=> creation.Initializer is InitializerExpressionSyntax initializer && initializer.IsKind(SyntaxKind.ObjectInitializerExpression)
			? initializer.Expressions.OfType<AssignmentExpressionSyntax>().FirstOrDefault(assignment => assignment.Left is IdentifierNameSyntax name && string.Equals(name.Identifier.ValueText, memberName, StringComparison.Ordinal))
			: null;

	bool IsChangedIn(BlockSyntax? body, IParameterSymbol parameter)
		=> body is not null && !(semanticModel.AnalyzeDataFlow(body) is DataFlowAnalysis { Succeeded: true } dataFlow && !dataFlow.WrittenInside.Contains(parameter, SymbolEqualityComparer.Default));

	bool IsBindingContextWrite(AssignmentExpressionSyntax assignment)
		=> BindingContextWriterCache.IsBindingContextWriteSyntax(assignment)
			|| (!IsObjectInitializerMember(assignment) && symbols.IsBindingContext(semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol));

	bool IsFrameworkAssembly(IAssemblySymbol? assembly)
		=> assembly is not null
			&& (SymbolEqualityComparer.Default.Equals(assembly, symbols.ControlsAssembly)
				|| assembly.Name is "System.Runtime" or "System.Private.CoreLib" or "System.Collections" or "System.Linq" or "System.ObjectModel" or "netstandard" or "mscorlib" or "Microsoft.Maui" or "Microsoft.Maui.Controls.Xaml" or "Microsoft.Maui.Graphics");

	bool TryGetContextOfLocal(IdentifierNameSyntax identifier, FluentChain chain, int bindingCallIndex, out ProvenBindingContext context)
	{
		context = default;

		if (semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol is not ILocalSymbol { IsRef: false, IsConst: false } local
			|| local.DeclaringSyntaxReferences is not [var declaringReference]
			|| declaringReference.GetSyntax(cancellationToken) is not VariableDeclaratorSyntax { Initializer.Value: ExpressionSyntax declaredValue } declarator
			|| declarator.Parent?.Parent is not LocalDeclarationStatementSyntax declarationStatement
			|| declarationStatement.Parent is not BlockSyntax block
			|| GetStatementRunningExpression(chain.Outermost) is not StatementSyntax useStatement
			|| useStatement.Parent != block
			|| !TryGetSingleContextCall(chain.Calls.Take(bindingCallIndex), out var contextCallBeforeBinding))
		{
			return false;
		}

		// The object must be new here, so nothing else holds it and only code that names the local can change its BindingContext.
		var strippedValue = FluentChain.StripParentheses(declaredValue);
		var declaredChain = strippedValue is InvocationExpressionSyntax lastCall ? FluentChain.FromCall(lastCall) : FluentChain.FromRoot(strippedValue);
		if (declaredChain.Root is not BaseObjectCreationExpressionSyntax declaredCreation
			|| declaredChain.Outermost != strippedValue
			|| !TryGetSingleContextCall(declaredChain.Calls, out var declaredContextCall)
			|| declaredChain.Calls.Any(IsAssignCall))
		{
			return false;
		}

		var statements = block.Statements;
		var declarationIndex = statements.IndexOf(declarationStatement);
		var useIndex = statements.IndexOf(useStatement);
		if (declarationIndex >= useIndex)
		{
			return false;
		}

		var assignedBindingContext = GetContextArgument(declaredContextCall);
		IdentifierNameSyntax? latestWriteTarget = null;
		if (HasMembersThatCouldChangeContext(semanticModel.GetTypeInfo(declaredCreation, cancellationToken).Type as INamedTypeSymbol))
		{
			return false;
		}

		if (FindObjectInitializerAssignment(declaredCreation, "BindingContext") is AssignmentExpressionSyntax initializerAssignment)
		{
			if (declaredContextCall is not null || !symbols.IsBindingContext(semanticModel.GetSymbolInfo(initializerAssignment.Left, cancellationToken).Symbol))
			{
				return false;
			}

			assignedBindingContext = initializerAssignment.Right;
		}

		for (var index = declarationIndex + 1; index < useIndex; index++)
		{
			if (statements[index] is LabeledStatementSyntax)
			{
				return false;
			}

			if (TryGetContextWriteToLocal(statements[index], out var target, out var value)
				&& SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(target, cancellationToken).Symbol, local))
			{
				assignedBindingContext = value;
				latestWriteTarget = target;
			}
		}

		if (contextCallBeforeBinding is not null)
		{
			assignedBindingContext = GetContextArgument(contextCallBeforeBinding);
		}

		if (assignedBindingContext is null || statements[useIndex] is LabeledStatementSyntax)
		{
			return false;
		}

		var methodBody = block.Ancestors().FirstOrDefault(static ancestor => ancestor is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax) ?? block;
		foreach (var reference in methodBody.DescendantNodes().OfType<IdentifierNameSyntax>())
		{
			if (reference == identifier
				|| (reference.SpanStart > chain.Outermost.Span.End && !IsInLocalFunctionOf(methodBody, reference))
				|| !string.Equals(reference.Identifier.ValueText, local.Name, StringComparison.Ordinal)
				|| !SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(reference, cancellationToken).Symbol, local)
				|| reference == latestWriteTarget)
			{
				continue;
			}

			if (!IsHarmlessLocalReference(reference))
			{
				return false;
			}
		}

		return TryGetAssignedType(assignedBindingContext, BindingContextOrigin.SetOnLocal, local.Name, out context);
	}

	bool IsHarmlessLocalReference(IdentifierNameSyntax reference)
	{
		if (reference.Parent is not MemberAccessExpressionSyntax memberAccess || memberAccess.Expression != reference)
		{
			return false;
		}

		var member = semanticModel.GetSymbolInfo(memberAccess.Name, cancellationToken).Symbol;

		switch (memberAccess.Parent)
		{
			case AssignmentExpressionSyntax assignment when assignment.Left == memberAccess:
				return member switch
				{
					IEventSymbol => assignment.IsKind(SyntaxKind.AddAssignmentExpression) || assignment.IsKind(SyntaxKind.SubtractAssignmentExpression),
					IPropertySymbol property => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsHarmlessPropertyWrite(property),
					_ => false
				};

			case InvocationExpressionSyntax invocation when invocation.Expression == memberAccess:
				var statementChain = FluentChain.FromCall(invocation);
				return statementChain.Outermost.Parent is ExpressionStatementSyntax
					&& AreCallsSafe(statementChain.Calls)
					&& !statementChain.Calls.Any(IsAssignCall);

			case MemberAccessExpressionSyntax or ArgumentSyntax { RefKindKeyword.RawKind: not 0 }:
				return false;

			default:
				return member is IPropertySymbol or IFieldSymbol;
		}
	}

	bool IsHarmlessPropertyWrite(IPropertySymbol property)
		=> !propertiesThatChangeTheTreeOrItsContext.Contains(property.Name)
			&& !symbols.IsBindingContext(property)
			&& symbols.IsControlsType(property.ContainingType);

	bool TryGetTemplateItemContext(LambdaExpressionSyntax lambda, int depth, out ProvenBindingContext context)
	{
		context = default;

		if (lambda is not ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 0 }
			|| FluentChain.GetContainingNode(lambda, out _) is not ArgumentSyntax { Parent: ArgumentListSyntax { Parent: SyntaxNode argumentOwner } })
		{
			return false;
		}

		if (argumentOwner is PrimaryConstructorBaseTypeSyntax or ConstructorInitializerSyntax)
		{
			TemplateSubclassConstructors = GetTemplateSubclassConstructor(argumentOwner) is IMethodSymbol constructor ? [constructor] : [];
			return false;
		}

		return argumentOwner switch
		{
			BaseObjectCreationExpressionSyntax templateCreation => symbols.IsDataTemplateOrControlTemplate(semanticModel.GetTypeInfo(templateCreation, cancellationToken).Type) && TryGetContextOfTemplateContent(templateCreation, depth, out context),
			InvocationExpressionSyntax => TryGetContextOfTemplateContent(lambda, depth, out context),
			_ => false
		} && !CouldChangeContext(lambda, ContextChangeQuestion.ContextInContent);
	}

	/// <summary>Finds the BindingContext of what a template creates, where the code gives the template, or a lambda that creates its content, to a control or to Markup's TemplateSelector, or returns the template from the lambda of ItemTemplateSelector.</summary>
	bool TryGetContextOfTemplateContent(ExpressionSyntax template, int depth, out ProvenBindingContext context)
	{
		context = default;

		var templateChain = FluentChain.FromRoot(template);
		var givenTemplate = AreCallsSafe(templateChain.Calls) ? templateChain.Outermost : template;

		if (FindFunctionReturning(givenTemplate) is LambdaExpressionSyntax selectTemplate)
		{
			return TryGetContextOfSelectorFunctionItem(selectTemplate, out context);
		}

		switch (FluentChain.GetContainingNode(givenTemplate, out var templateExpression))
		{
			case ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax templateCall } when semanticModel.GetSymbolInfo(templateCall, cancellationToken).Symbol is IMethodSymbol method:
				if (symbols.IsTemplateSelector(method.ContainingType))
				{
					return TryGetContextOfSelectedItem(templateCall, method, out context);
				}

				return symbols.IsMarkupFluentMethod(method)
					&& TemplateProperty.TryFindSetBy(method, symbols, out var setProperty)
					&& TryGetContextFromTemplatedControl(setProperty, FluentChain.FromCall(templateCall), templateCall, depth, out context);

			case AssignmentExpressionSyntax { Left: IdentifierNameSyntax propertyName } assignment
				when assignment.Right == templateExpression && IsObjectInitializerMember(assignment)
					&& assignment.Parent?.Parent is BaseObjectCreationExpressionSyntax controlCreation
					&& semanticModel.GetSymbolInfo(propertyName, cancellationToken).Symbol is IPropertySymbol property:
				return TemplateProperty.TryFind(property, symbols, out var assignedProperty)
					&& TryGetContextFromTemplatedControl(assignedProperty, FluentChain.FromRoot(controlCreation), null, depth, out context);

			default:
				return false;
		}
	}

	bool TryGetContextFromTemplatedControl(TemplateProperty template, FluentChain controlChain, InvocationExpressionSyntax? templateCall, int depth, out ProvenBindingContext context)
	{
		context = default;

		return template.ContextPropertyName switch
		{
			null => false,
			// Of .NET MAUI's templated views, only ContentView gives its BindingContext to what its ControlTemplate creates. For a RadioButton it stays null.
			"BindingContext" => controlChain.Root is BaseObjectCreationExpressionSyntax controlCreation
				&& (template.OwnerName is not "TemplatedView" || symbols.DerivesFrom(semanticModel.GetTypeInfo(controlCreation, cancellationToken).Type, symbols.FindControlsType("ContentView")))
				&& TryGetContextOfCreatedObject(controlCreation, controlChain, null, depth, out context, templateCall is null ? null : controlChain.IndexOf(templateCall)),
			string contextPropertyName => TryGetContextFromItemsView(template, contextPropertyName, controlChain, depth, out context)
		};
	}

	// The selector throws for an item that isn't of the lambda's parameter type, so every template that it returns gets one
	bool TryGetContextOfSelectorFunctionItem(LambdaExpressionSyntax selectTemplate, out ProvenBindingContext context)
	{
		context = default;

		if (FluentChain.GetContainingNode(selectTemplate, out _) is not ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax selectorCall }
			|| semanticModel.GetSymbolInfo(selectorCall, cancellationToken).Symbol is not IMethodSymbol method
			|| !string.Equals(method.Name, "ItemTemplateSelector", StringComparison.Ordinal)
			|| !SymbolEqualityComparer.Default.Equals(method.ContainingType, symbols.ItemsViewExtensions)
			|| method.Parameters.LastOrDefault()?.Type is not INamedTypeSymbol { TypeArguments: [ITypeSymbol itemType, ..] }
			|| !IsProvableType(itemType)
			|| selectorCall.Expression is not MemberAccessExpressionSyntax { Name: SimpleNameSyntax selectorMethodName })
		{
			return false;
		}

		context = new(itemType, selectorMethodName.GetLocation(), BindingContextOrigin.SelectedItem, method.Name);
		return true;
	}

	/// <summary><c>Case&lt;Cat&gt;</c> uses its template only for a Cat, and <c>When</c> only for an item of the selector's own type. <c>Default</c> takes any other object, so it proves nothing.</summary>
	bool TryGetContextOfSelectedItem(InvocationExpressionSyntax selectorCall, IMethodSymbol method, out ProvenBindingContext context)
	{
		context = default;

		var (itemType, name) = method switch
		{
			{ Name: "Case", TypeArguments: [ITypeSymbol caseType] } => (caseType, $"Case<{MarkupSymbols.GetDisplayName(caseType)}>"),
			{ Name: "When" } => (method.ContainingType.TypeArguments[0], "When"),
			_ => (null, string.Empty)
		};

		if (itemType is null || !IsProvableType(itemType) || selectorCall.Expression is not MemberAccessExpressionSyntax { Name: SimpleNameSyntax selectorMethodName })
		{
			return false;
		}

		context = new(itemType, selectorMethodName.GetLocation(), BindingContextOrigin.SelectedItem, name);
		return true;
	}

	/// <summary>
	/// Each item view of an ItemsView or BindableLayout gets its item as its BindingContext, each group header its group, and the header the value of Header.
	/// The type is certain only when the template and the property that gives its context are each set once, in this chain, and nothing else can reach the view to change them.
	/// </summary>
	bool TryGetContextFromItemsView(TemplateProperty template, string contextPropertyName, FluentChain itemsViewChain, int depth, out ProvenBindingContext context)
	{
		context = default;

		if (depth > maximumParentDepth
			|| itemsViewChain.Root is not BaseObjectCreationExpressionSyntax itemsViewCreation
			|| semanticModel.GetTypeInfo(itemsViewCreation, cancellationToken).Type is not ITypeSymbol itemsViewType
			|| !KeepsInheritedBindingContexts(itemsViewType)
			|| !IsPlacedWhereNothingElseCanReachIt(itemsViewChain.Outermost))
		{
			return false;
		}

		var isItemsView = symbols.DerivesFrom(itemsViewType, symbols.ItemsView) || symbols.DerivesFrom(itemsViewType, symbols.GenericItemsView);
		var isLayout = symbols.DerivesFrom(itemsViewType, symbols.Layout);
		if (!isItemsView && !isLayout)
		{
			return false;
		}

		var templateCount = 0;
		var isGrouped = false;
		var contextValues = new List<(ITypeSymbol Type, Location Location)>();

		foreach (var member in itemsViewCreation.Initializer?.Expressions.OfType<AssignmentExpressionSyntax>() ?? [])
		{
			if (member.Left is IdentifierNameSyntax propertyName && !TryReadProperty(propertyName.Identifier.ValueText, member.Right, isControlsProperty: IsControlsProperty(propertyName)))
			{
				return false;
			}
		}

		foreach (var call in itemsViewChain.Calls)
		{
			if (semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol method)
			{
				return false;
			}

			if (string.Equals(contextPropertyName, "ItemsSource", StringComparison.Ordinal) && TryGetTypedItemsSourceBinding(call, method, out var boundItemsSourceType, out var getterLocation))
			{
				contextValues.Add((boundItemsSourceType, getterLocation));
				continue;
			}

			var setPropertyNames = GetSetPropertyNames(method).ToList();
			var setsTemplateOrContext = setPropertyNames.Exists(name => string.Equals(name, template.Name, StringComparison.Ordinal) || string.Equals(name, contextPropertyName, StringComparison.Ordinal));
			if ((!setsTemplateOrContext && (ReferencesItemsProperty(call, template.Name, contextPropertyName) || IsAssignCall(call) || !AreCallsSafe([call])))
				|| (call.ArgumentList.Arguments is [var argument] && !setPropertyNames.TrueForAll(name => TryReadProperty(name, argument.Expression, isControlsProperty: !symbols.IsGeneratedForApp(method)))))
			{
				return false;
			}
		}

		if (templateCount is not 1 || contextValues is not [var contextValue])
		{
			return false;
		}

		var typeName = MarkupSymbols.GetDisplayName(itemsViewType);
		switch (template.Name)
		{
			case "ItemTemplate":
				if (!TryGetElementType(contextValue.Type, out var itemType)
					|| (isGrouped && !TryGetElementType(itemType, out itemType))
					// Grouping can also be turned on elsewhere, for example in a style, so a collection item type proves nothing.
					|| (!isGrouped && IsCollection(itemType)))
				{
					return false;
				}

				context = new(itemType, contextValue.Location, BindingContextOrigin.ItemsSourceItem, typeName);
				return true;

			case "GroupHeaderTemplate" or "GroupFooterTemplate":
				if (!isGrouped || !TryGetElementType(contextValue.Type, out var groupType))
				{
					return false;
				}

				context = new(groupType, contextValue.Location, BindingContextOrigin.ItemsSourceGroup, typeName);
				return true;

			default:
				// iOS shows a Header that is a view itself; Android and Windows use the template
				if (symbols.FindControlsType("View") is not INamedTypeSymbol view || semanticModel.Compilation.ClassifyConversion(contextValue.Type, view).Exists)
				{
					return false;
				}

				context = new(contextValue.Type, contextValue.Location, BindingContextOrigin.ItemsViewProperty, $"{typeName}'s {contextPropertyName}");
				return true;
		}

		// Returns false when what the property gets leaves the context unknown.
		bool TryReadProperty(string name, ExpressionSyntax value, bool isControlsProperty)
		{
			if (string.Equals(name, template.Name, StringComparison.Ordinal))
			{
				templateCount++;
				// An app's own control, such as a calendar, can wrap each item before it hands it to the template.
				return isControlsProperty;
			}

			if (string.Equals(name, contextPropertyName, StringComparison.Ordinal))
			{
				if (!isControlsProperty || !TryGetStaticType(value, out var valueType))
				{
					return false;
				}

				contextValues.Add((valueType, value.GetLocation()));
				return true;
			}

			if (name is "IsGrouped" && semanticModel.GetConstantValue(value, cancellationToken) is { HasValue: true, Value: bool isGroupedValue })
			{
				isGrouped = isGroupedValue;
				return true;
			}

			return name is not ("ItemTemplateSelector" or "IsGrouped" or "IsGroupingEnabled" or "BindingContext");
		}
	}

	IEnumerable<string> GetSetPropertyNames(IMethodSymbol method)
	{
		// An app's own Header(...) method can put anything into the Header property
		if (!symbols.IsMarkupFluentMethod(method))
		{
			return [];
		}

		// A layout has no ItemsSource property of its own: those methods set BindableLayout's attached properties
		return symbols.IsMarkupMethod(method, symbols.BindableLayoutExtensions, method.Name)
			? [method.Name]
			: MarkupMethodProperties.FindSetProperties(method, method.ReceiverType as INamedTypeSymbol ?? symbols.BindableObject, symbols).Select(static property => property.Name);
	}

	bool TryGetTypedItemsSourceBinding(InvocationExpressionSyntax call, IMethodSymbol method, [NotNullWhen(true)] out ITypeSymbol? itemsSourceType, out Location getterLocation)
	{
		itemsSourceType = null;
		getterLocation = call.GetLocation();

		if (!TypedBindingCall.IsTypedBindingMethod(method, symbols)
			|| method.Name is not "Bind" and not "BindTwoWay"
			|| TypedBindingCall.FindArgument(call, method, "targetProperty") is not ArgumentSyntax targetArgument
			|| !symbols.IsItemsSourceProperty(semanticModel.GetSymbolInfo(targetArgument.Expression, cancellationToken).Symbol)
			|| TypedBindingCall.FindArgument(call, method, method.Name is "BindTwoWay" ? "sourceProperty" : "getter") is not ArgumentSyntax getterArgument)
		{
			return false;
		}

		// With a converter the ItemsSource isn't the getter's value, and a OneWayToSource binding never sets it.
		if (TypedBindingCall.FindArgument(call, method, "convert") is not null
			|| TypedBindingCall.FindArgument(call, method, "converter") is not null
			|| (TypedBindingCall.FindArgument(call, method, "mode") is ArgumentSyntax modeArgument
				&& semanticModel.GetConstantValue(modeArgument.Expression, cancellationToken) is not { HasValue: true, Value: int mode and not oneWayToSourceMode }))
		{
			return false;
		}

		var typeParameters = method.OriginalDefinition.TypeParameters;
		for (var index = 0; index < typeParameters.Length; index++)
		{
			if (typeParameters[index].Name is "TSource")
			{
				itemsSourceType = method.TypeArguments[index];
				getterLocation = getterArgument.GetLocation();
				return true;
			}
		}

		return false;
	}

	bool TryGetElementType(ITypeSymbol collectionType, [NotNullWhen(true)] out ITypeSymbol? elementType)
	{
		elementType = null;

		var candidates = collectionType switch
		{
			IArrayTypeSymbol array => [array.ElementType],
			INamedTypeSymbol named when SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, symbols.GenericEnumerable) => [named.TypeArguments[0]],
			_ => collectionType.AllInterfaces
				.Where(item => SymbolEqualityComparer.Default.Equals(item.OriginalDefinition, symbols.GenericEnumerable))
				.Select(static item => item.TypeArguments[0])
				.Distinct<ITypeSymbol>(SymbolEqualityComparer.Default)
				.ToArray()
		};

		if (candidates is not [ITypeSymbol candidate] || !IsProvableType(candidate))
		{
			return false;
		}

		elementType = candidate;
		return true;
	}

	bool IsCollection(ITypeSymbol type)
		=> type.SpecialType is not SpecialType.System_String
			&& (SymbolEqualityComparer.Default.Equals(type, symbols.Enumerable) || type.AllInterfaces.Contains(symbols.Enumerable, SymbolEqualityComparer.Default));

	// A view kept in a field, a local or a property of the app's own can get other items later, so only a MAUI content property may hold it.
	bool IsPlacedWhereNothingElseCanReachIt(ExpressionSyntax placedExpression)
		=> FluentChain.GetContainingNode(placedExpression, out var expression) switch
		{
			AssignmentExpressionSyntax assignment => assignment.Right == expression && IsChildContentProperty(assignment.Left) && (IsObjectInitializerMember(assignment) || (assignment.Parent is ExpressionStatementSyntax or ArrowExpressionClauseSyntax && IsThisMember(assignment.Left))),
			InitializerExpressionSyntax initializer => initializer.IsKind(SyntaxKind.CollectionInitializerExpression),
			LambdaExpressionSyntax lambda => lambda.ExpressionBody == expression,
			ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } => IsPlacingCall(call),
			_ => false
		};

	/// <summary>Whether the call places its arguments in the object, as <c>Content = ...</c> and <c>Children = { ... }</c> do.</summary>
	bool IsPlacingCall(InvocationExpressionSyntax call)
		=> semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { Name: "Content" or "Children" or "ShellTitleView" } method
			&& symbols.IsMarkupFluentMethod(method)
			// Shell.TitleView is an attached property, so no property of the object has its value. The title view is a logical child of the object, as its Content is.
			&& (method.Name is "ShellTitleView" || PlacesContent(method));

	bool PlacesContent(IMethodSymbol method)
		=> MarkupMethodProperties.FindSetProperties(method, symbols.BindableObject, symbols) is [IPropertySymbol property]
			// ContentPresenter has a Content method too, but an assignment to its Content isn't followed either.
			&& (symbols.IsChildContentProperty(property) || symbols.IsLayoutChildrenProperty(property));

	bool AreCallsSafe(IEnumerable<InvocationExpressionSyntax> calls) => calls.All(call => IsSafeCall(call, new ContextChangeSearch(IncludesContentChanges: false)));

	/// <summary>Whether this is a Markup call that can't change the BindingContext of the object it returns.</summary>
	bool IsSafeCall(InvocationExpressionSyntax call, ContextChangeSearch search)
		=> semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
			&& symbols.IsMarkupFluentMethod(method)
			&& KeepsContextOfItsObject(call, method, search)
			&& (!IsInvoke(method) || (call.ArgumentList.Arguments is [{ Expression: LambdaExpressionSyntax action }] && IsHarmlessAction(action)));

	bool IsInvoke(IMethodSymbol method) => symbols.IsMarkupMethod(method, symbols.ObjectExtensions, "Invoke");

	/// <summary>Whether what this Markup call sets keeps the BindingContext of its object. It doesn't look into the action of <c>Invoke</c>.</summary>
	bool KeepsContextOfItsObject(InvocationExpressionSyntax call, IMethodSymbol markupMethod, ContextChangeSearch search)
		// Nothing in the views that a call places can set this object's BindingContext, and searching them for every binding is slow.
		=> !IsBindingContextCall(call)
			&& (IsPlacingCall(call) || !(NamesBindingContextPropertyOfItsObject(call) || SetsAttachedPropertyThatCouldChangeContext(call, search)))
			&& !(symbols.IsGeneratedForApp(markupMethod) && SetsPropertyThatCouldChangeContext(markupMethod, search));

	// The arguments of `.ItemTemplate(...)` or `.Behaviors(...)` can hold other objects. A Markup call in there, such as `new Border().Bind(BindableObject.BindingContextProperty, ...)`, sets the context of its own object.
	bool NamesBindingContextPropertyOfItsObject(InvocationExpressionSyntax call)
		=> call.ArgumentList.DescendantNodes().OfType<IdentifierNameSyntax>().Any(identifier => identifier.Identifier.ValueText is "BindingContextProperty"
			&& symbols.IsBindingContextProperty(semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol)
			&& !identifier.Ancestors().TakeWhile(ancestor => ancestor != call).OfType<InvocationExpressionSyntax>().Any(IsMarkupFluentCall));

	// `.Model(company)` sets the app's own Model property, whose propertyChanged callback can set the BindingContext.
	bool SetsPropertyThatCouldChangeContext(IMethodSymbol generatedMethod, ContextChangeSearch search)
		=> MarkupMethodProperties.FindSetProperties(generatedMethod, generatedMethod.ReceiverType as INamedTypeSymbol ?? symbols.BindableObject, symbols)
			.Any(property => symbols.IsDeclaredInThisProject(property.ContainingType) && !IsHarmlessAppMember(property, search));

	// `.Set(ViewModelLocator.AutoWireProperty, true)` replaces the context. The object's own properties are checked with its type.
	bool SetsAttachedPropertyThatCouldChangeContext(InvocationExpressionSyntax call, ContextChangeSearch search)
		=> call.ArgumentList.Arguments
			.Select(static argument => argument.Expression is MemberAccessExpressionSyntax memberAccess ? memberAccess.Name : argument.Expression as SimpleNameSyntax)
			.OfType<SimpleNameSyntax>()
			.Any(property => !symbols.DerivesFrom(GetReceiverType(call), semanticModel.GetSymbolInfo(property, cancellationToken).Symbol?.ContainingType?.OriginalDefinition)
				&& NamesPropertyThatCouldChangeContext(property, search));

	ITypeSymbol? GetReceiverType(InvocationExpressionSyntax call)
		=> FluentChain.GetReceiver(call) is ExpressionSyntax receiver
			? semanticModel.GetTypeInfo(receiver, cancellationToken).Type
			: semanticModel.GetEnclosingSymbol(call.SpanStart, cancellationToken)?.ContainingType;

	bool IsMarkupFluentCall(InvocationExpressionSyntax call)
		=> semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method && symbols.IsMarkupFluentMethod(method);

	bool IsAssignCall(InvocationExpressionSyntax call)
		=> semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method && symbols.IsMarkupMethod(method, symbols.ObjectExtensions, "Assign");

	/// <summary>An Invoke action that only subscribes to events or sets ordinary properties, such as <c>cv => cv.SelectionChanged += OnSelectionChanged</c>.</summary>
	bool IsHarmlessAction(LambdaExpressionSyntax action)
	{
		var parameter = action switch
		{
			SimpleLambdaExpressionSyntax simple => simple.Parameter,
			ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [var single] } => single,
			_ => null
		};

		if (parameter is null || semanticModel.GetDeclaredSymbol(parameter, cancellationToken) is not IParameterSymbol parameterSymbol)
		{
			return false;
		}

		// Nested lambdas, such as event handlers, run later, after the binding has received its context.
		var nodes = action.Body.DescendantNodesAndSelf(static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax));
		foreach (var node in nodes)
		{
			switch (node)
			{
				case InvocationExpressionSyntax invocation when !IsNameOf(invocation):
					return false;

				case IdentifierNameSyntax identifier when string.Equals(identifier.Identifier.ValueText, parameterSymbol.Name, StringComparison.Ordinal)
					&& SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol, parameterSymbol):
					if (identifier.Parent is not MemberAccessExpressionSyntax memberAccess
						|| memberAccess.Parent is not AssignmentExpressionSyntax assignment
						|| assignment.Left != memberAccess)
					{
						return false;
					}

					var member = semanticModel.GetSymbolInfo(memberAccess.Name, cancellationToken).Symbol;
					var isHarmless = member switch
					{
						IEventSymbol => assignment.IsKind(SyntaxKind.AddAssignmentExpression) || assignment.IsKind(SyntaxKind.SubtractAssignmentExpression),
						IPropertySymbol property => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsHarmlessPropertyWrite(property),
						_ => false
					};

					if (!isHarmless)
					{
						return false;
					}

					break;
			}
		}

		return true;
	}

	/// <summary>MAUI's controls never set their own BindingContext; a type of the app's own does only if its code or its XAML writes one, or lets other code write it.</summary>
	bool KeepsInheritedBindingContexts(ITypeSymbol? type)
	{
		for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
		{
			if (symbols.IsControlsType(current))
			{
				return true;
			}

			if (CouldCodeOfControlChangeContext(current))
			{
				return false;
			}
		}

		return false;
	}

	bool TryGetAssignedType(ExpressionSyntax value, BindingContextOrigin origin, string ownerName, out ProvenBindingContext context)
	{
		context = default;

		if (!TryGetStaticType(value, out var type))
		{
			return false;
		}

		context = new(type, value.GetLocation(), origin, ownerName);
		return true;
	}

	bool TryGetStaticType(ExpressionSyntax value, [NotNullWhen(true)] out ITypeSymbol? type)
	{
		type = null;

		var typeInfo = semanticModel.GetTypeInfo(value, cancellationToken);
		var constant = semanticModel.GetConstantValue(value, cancellationToken);

		// A value that may be null may never reach the binding as a wrong type, for example when the code sets the right context later.
		if (!IsProvableType(typeInfo.Type)
			|| (constant.HasValue && constant.Value is null)
			|| typeInfo.Nullability.FlowState is NullableFlowState.MaybeNull)
		{
			return false;
		}

		var naturalType = typeInfo.Type;

		type = naturalType!;
		return true;
	}
}