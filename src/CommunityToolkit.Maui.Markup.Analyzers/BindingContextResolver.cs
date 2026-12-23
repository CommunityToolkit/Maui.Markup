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
	ItemsSourceItem
}

/// <summary>A BindingContext type that the code proves, the expression that provides it, and where the code sets it (<paramref name="OwnerName"/> is the object or type that does).</summary>
readonly record struct ProvenBindingContext(ITypeSymbol Type, Location Source, BindingContextOrigin Origin, string OwnerName);

/// <summary>
/// Finds the BindingContext type an object is certain to have when its typed binding runs.
/// Every rule answers "unknown" unless the code leaves no other possibility, because the diagnostic is an error by default.
/// </summary>
sealed class BindingContextResolver(SemanticModel semanticModel, MarkupSymbols symbols, BindingContextWriterCache writerCache, CancellationToken cancellationToken)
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

	public static bool IsProvableType(ITypeSymbol? type)
		=> type is not null
			&& type.SpecialType is not SpecialType.System_Object
			&& type.TypeKind is not (TypeKind.Error or TypeKind.Dynamic or TypeKind.TypeParameter or TypeKind.Pointer or TypeKind.FunctionPointer)
			&& !ContainsTypeParameter(type);

	/// <summary>Whether this syntax places a new template as an ItemTemplate. It skips the many object creations that aren't templates before any semantic work.</summary>
	public static bool IsItemTemplatePlacement(ObjectCreationExpressionSyntax creation)
		=> FluentChain.GetContainingNode(creation, out _) is
			AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "ItemTemplate" } or MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ItemTemplate" } }
			or ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ItemTemplate" } } };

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
		return templateCreation.Initializer is null && TryGetItemContextOfTemplate(templateCreation, depth: 0, out itemContext);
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

	static StatementSyntax? GetStatementRunningExpression(ExpressionSyntax expression)
	{
		for (SyntaxNode? node = expression.Parent; node is not null; node = node.Parent)
		{
			switch (node)
			{
				case AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax:
					return null;
				case StatementSyntax statement:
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
		if (isParent && !KeepsInheritedBindingContexts(createdType))
		{
			return false;
		}

		if (FindObjectInitializerAssignment(creation, "BindingContext") is AssignmentExpressionSyntax bindingContextAssignment)
		{
			if (!symbols.IsBindingContext(semanticModel.GetSymbolInfo(bindingContextAssignment.Left, cancellationToken).Symbol)
				|| writerCache.HasMembersThatWriteBindingContext(createdType as INamedTypeSymbol, cancellationToken))
			{
				return false;
			}

			// A BindingContext set in code is never replaced by a parent's, so the binding sees this value when it's created.
			// For a parent, its children get it while its object initializer runs, or in the call that places them.
			var callsBeforeBinding = (bindingCallIndex ?? placingCallIndex) is int index ? chain.Calls.Take(index) : [];
			var origin = isParent ? BindingContextOrigin.Inherited : BindingContextOrigin.SetOnObject;
			return AreCallsSafe(callsBeforeBinding) && TryGetAssignedType(bindingContextAssignment.Right, origin, MarkupSymbols.GetDisplayName(createdType), out context);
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
				return parentChain.Root is BaseObjectCreationExpressionSyntax parentOfChain
					&& TryGetContextOfCreatedObject(parentOfChain, parentChain, null, depth, out context, parentChain.IndexOf(placingCall));

			case AssignmentExpressionSyntax { Parent: ExpressionStatementSyntax statement } assignment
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
		return GetStatementRunningExpression(chain.Outermost) is StatementSyntax statement
			&& TryGetConstructorContext(statement, out context);
	}

	/// <summary>
	/// The context of a page or view whose constructor sets <c>BindingContext</c> once, in a top-level statement,
	/// and binds or builds its Content in another top-level statement. Both statements run, so the binding sees that context.
	/// </summary>
	bool TryGetConstructorContext(StatementSyntax useStatement, out ProvenBindingContext context)
	{
		context = default;

		if (useStatement.Parent is not BlockSyntax { Parent: ConstructorDeclarationSyntax constructor } body
			|| constructor.Modifiers.Any(SyntaxKind.StaticKeyword))
		{
			return false;
		}

		var facts = writerCache.GetOrAddConstructorFacts(constructor, _ => ScanConstructorForBindingContextWrites(constructor, body));
		if (!facts.WritesBindingContextAtMostOnceInTopLevelStatement)
		{
			return false;
		}

		if (facts.BindingContextStatement is not ExpressionStatementSyntax bindingContextStatement)
		{
			return TryGetBaseConstructorContext(constructor, body, useStatement, out context);
		}

		if (writerCache.CanChangeBindingContextDuringConstructor(semanticModel.GetDeclaredSymbol(constructor, cancellationToken)?.ContainingType, constructor, null, cancellationToken))
		{
			return false;
		}

		var statements = body.Statements;
		var useIndex = statements.IndexOf(useStatement);
		var bindingContextIndex = statements.IndexOf(bindingContextStatement);
		var firstIndex = Math.Min(useIndex, bindingContextIndex);
		var lastIndex = Math.Max(useIndex, bindingContextIndex);

		for (var index = firstIndex + 1; index < lastIndex; index++)
		{
			if (!IsHarmlessBetweenConstructorStatements(statements[index]))
			{
				return false;
			}
		}

		return TryGetAssignedType(((AssignmentExpressionSyntax)bindingContextStatement.Expression).Right, BindingContextOrigin.Constructor, constructor.Identifier.ValueText, out context);
	}

	BindingContextWriterCache.ConstructorBindingContextFacts ScanConstructorForBindingContextWrites(ConstructorDeclarationSyntax constructor, BlockSyntax body)
	{
		ExpressionStatementSyntax? bindingContextStatement = null;
		foreach (var assignment in constructor.DescendantNodes().OfType<AssignmentExpressionSyntax>())
		{
			if (!IsBindingContextWrite(assignment))
			{
				continue;
			}

			if (bindingContextStatement is not null
				|| !IsThisMember(assignment.Left)
				|| !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
				|| assignment.Parent is not ExpressionStatementSyntax statement
				|| statement.Parent != body)
			{
				return new BindingContextWriterCache.ConstructorBindingContextFacts(false, null);
			}

			bindingContextStatement = statement;
		}

		return ReferencesBindingContextPropertyOfThis(constructor)
			? new BindingContextWriterCache.ConstructorBindingContextFacts(false, null)
			: new BindingContextWriterCache.ConstructorBindingContextFacts(true, bindingContextStatement);
	}

	/// <summary>
	/// The context a base page sets from a constructor parameter, as in <c>BaseContentPage&lt;TViewModel&gt;(TViewModel viewModel) { base.BindingContext = viewModel; }</c>.
	/// The base constructor finishes before the derived one starts, so the derived constructor's Content sees the argument it passed, typed as that argument.
	/// </summary>
	bool TryGetBaseConstructorContext(ConstructorDeclarationSyntax constructor, BlockSyntax body, StatementSyntax useStatement, out ProvenBindingContext context)
	{
		context = default;

		if (constructor.Initializer is not ConstructorInitializerSyntax initializer
			|| !initializer.IsKind(SyntaxKind.BaseConstructorInitializer)
			|| semanticModel.GetSymbolInfo(initializer, cancellationToken).Symbol is not IMethodSymbol baseConstructor
			|| baseConstructor.DeclaringSyntaxReferences is not [var baseReference]
			|| baseReference.GetSyntax(cancellationToken) is not ConstructorDeclarationSyntax baseDeclaration
			|| baseDeclaration.Initializer is ConstructorInitializerSyntax { RawKind: (int)SyntaxKind.ThisConstructorInitializer }
			|| BindingContextWriterCache.ReferencesBindingContextMembers(baseDeclaration)
			|| !TryGetBindingContextParameterAssignment(baseDeclaration, out var parameterAssignment, out var statementsAfterAssignment)
			|| !statementsAfterAssignment.All(IsSyntacticallyHarmlessBaseStatement)
			|| writerCache.CanChangeBindingContextDuringConstructor(semanticModel.GetDeclaredSymbol(constructor, cancellationToken)?.ContainingType, constructor, parameterAssignment, cancellationToken))
		{
			return false;
		}

		var parameterName = ((IdentifierNameSyntax)parameterAssignment.Right).Identifier.ValueText;
		var parameterIndex = baseDeclaration.ParameterList.Parameters.IndexOf(parameter => string.Equals(parameter.Identifier.ValueText, parameterName, StringComparison.Ordinal));
		var argument = initializer.ArgumentList.Arguments.FirstOrDefault(argument => argument.NameColon is NameColonSyntax nameColon && string.Equals(nameColon.Name.Identifier.ValueText, parameterName, StringComparison.Ordinal))
			?? (parameterIndex >= 0 && parameterIndex < initializer.ArgumentList.Arguments.Count && initializer.ArgumentList.Arguments.Take(parameterIndex + 1).All(static argument => argument.NameColon is null)
				? initializer.ArgumentList.Arguments[parameterIndex]
				: null);

		var useIndex = body.Statements.IndexOf(useStatement);
		if (argument is null || useIndex < 0)
		{
			return false;
		}

		for (var index = 0; index < useIndex; index++)
		{
			if (!IsHarmlessBetweenConstructorStatements(body.Statements[index]))
			{
				return false;
			}
		}

		return TryGetAssignedType(argument.Expression, BindingContextOrigin.BaseConstructor, MarkupSymbols.GetDisplayName(baseConstructor.ContainingType), out context);
	}

	static bool TryGetBindingContextParameterAssignment(ConstructorDeclarationSyntax baseDeclaration, [NotNullWhen(true)] out AssignmentExpressionSyntax? parameterAssignment, out IReadOnlyList<StatementSyntax> statementsAfterAssignment)
	{
		parameterAssignment = null;
		statementsAfterAssignment = [];

		var writes = baseDeclaration.DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(BindingContextWriterCache.IsBindingContextWriteSyntax).ToList();
		if (writes is not [var write]
			|| !write.IsKind(SyntaxKind.SimpleAssignmentExpression)
			|| !IsThisMember(write.Left)
			|| write.Right is not IdentifierNameSyntax { Identifier.ValueText: var assignedName }
			|| !baseDeclaration.ParameterList.Parameters.Any(parameter => string.Equals(parameter.Identifier.ValueText, assignedName, StringComparison.Ordinal)))
		{
			return false;
		}

		if (baseDeclaration.ExpressionBody?.Expression == write)
		{
			parameterAssignment = write;
			return true;
		}

		if (write.Parent is not ExpressionStatementSyntax statement || statement.Parent is not BlockSyntax block || block != baseDeclaration.Body)
		{
			return false;
		}

		parameterAssignment = write;
		statementsAfterAssignment = block.Statements.Skip(block.Statements.IndexOf(statement) + 1).ToList();
		return true;
	}

	// Statements after the base constructor sets the context, read without a semantic model because they can be in another file:
	// only assignments of plain values to members that can't hold the content, such as Title = title.
	static bool IsSyntacticallyHarmlessBaseStatement(StatementSyntax statement)
		=> statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }
			&& assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
			&& assignment.Left switch
			{
				IdentifierNameSyntax identifier => !propertiesThatChangeTheTreeOrItsContext.Contains(identifier.Identifier.ValueText),
				MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax } memberAccess => !propertiesThatChangeTheTreeOrItsContext.Contains(memberAccess.Name.Identifier.ValueText),
				_ => false
			}
			&& !assignment.Right.DescendantNodesAndSelf().Any(static node => node is InvocationExpressionSyntax or ThisExpressionSyntax or BaseExpressionSyntax or AnonymousFunctionExpressionSyntax or BaseObjectCreationExpressionSyntax);

	bool IsBindingContextWrite(AssignmentExpressionSyntax assignment)
	{
		if (IsObjectInitializerMember(assignment))
		{
			return false;
		}

		var name = assignment.Left switch
		{
			IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
			_ => null
		};

		return string.Equals(name, "BindingContext", StringComparison.Ordinal)
			|| symbols.IsBindingContext(semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol);
	}

	bool ReferencesBindingContextPropertyOfThis(SyntaxNode scope)
	{
		foreach (var identifier in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
		{
			if (identifier.Identifier.ValueText is "SetInheritedBindingContext")
			{
				return true;
			}

			if (identifier.Identifier.ValueText is not "BindingContextProperty")
			{
				continue;
			}

			var invocation = identifier.FirstAncestorOrSelf<InvocationExpressionSyntax>();
			if (invocation is null
				|| invocation.Expression is SimpleNameSyntax
				|| FluentChain.FromCall(invocation).Root is ThisExpressionSyntax or BaseExpressionSyntax)
			{
				return true;
			}
		}

		return false;
	}

	bool IsHarmlessBetweenConstructorStatements(StatementSyntax statement)
	{
		foreach (var node in statement.DescendantNodesAndSelf())
		{
			switch (node)
			{
				case InvocationExpressionSyntax invocation when !IsNameOf(invocation):
					if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method
						|| !((method.IsStatic && !method.IsExtensionMethod) || IsSafeCall(invocation) || IsFrameworkCallOnAnotherObject(invocation, method)))
					{
						return false;
					}

					break;

				case ThisExpressionSyntax or BaseExpressionSyntax when node.Parent is not MemberAccessExpressionSyntax:
					return false;

				case AssignmentExpressionSyntax assignment when IsBindingContextWrite(assignment):
					return false;

				// A property of the page itself can run code, such as replacing the Content; locals and fields can't.
				case AssignmentExpressionSyntax assignment when IsThisMember(assignment.Left):
					var target = semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol;
					if (target is null
						|| (target is IPropertySymbol property && !IsHarmlessPropertyWrite(property)))
					{
						return false;
					}

					break;
			}
		}

		return true;
	}

	// For example ToolbarItems.Add(item): .NET or .NET MAUI code, called on an object other than the page, can't change the page's context.
	// Not when an argument names BindingContextProperty, as in child.SetValue(BindableObject.BindingContextProperty, viewModel), which sets a child's context.
	bool IsFrameworkCallOnAnotherObject(InvocationExpressionSyntax invocation, IMethodSymbol method)
		=> invocation.Expression is MemberAccessExpressionSyntax { Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) }
			&& !method.IsExtensionMethod
			&& !BindingContextWriterCache.ReferencesBindingContextMembers(invocation.ArgumentList)
			&& IsFrameworkAssembly(method.ContainingAssembly);

	bool IsFrameworkAssembly(IAssemblySymbol? assembly)
		=> assembly is not null
			&& (SymbolEqualityComparer.Default.Equals(assembly, symbols.ControlsAssembly)
				|| assembly.Name is "System.Runtime" or "System.Private.CoreLib" or "System.Collections" or "System.ObjectModel" or "netstandard" or "mscorlib" or "Microsoft.Maui");

	static bool IsNameOf(InvocationExpressionSyntax invocation)
		=> invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" };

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
			|| !AreCallsSafe(chain.Calls.Take(bindingCallIndex)))
		{
			return false;
		}

		// The object must be new here, so nothing else holds it and only code that names the local can change its BindingContext.
		var strippedValue = FluentChain.StripParentheses(declaredValue);
		var declaredChain = strippedValue is InvocationExpressionSyntax lastCall ? FluentChain.FromCall(lastCall) : FluentChain.FromRoot(strippedValue);
		if (declaredChain.Root is not BaseObjectCreationExpressionSyntax declaredCreation
			|| declaredChain.Outermost != strippedValue
			|| !AreCallsSafe(declaredChain.Calls)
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

		ExpressionSyntax? assignedBindingContext = null;
		AssignmentExpressionSyntax? latestWrite = null;
		if (writerCache.HasMembersThatWriteBindingContext(semanticModel.GetTypeInfo(declaredCreation, cancellationToken).Type as INamedTypeSymbol, cancellationToken))
		{
			return false;
		}

		if (FindObjectInitializerAssignment(declaredCreation, "BindingContext") is AssignmentExpressionSyntax initializerAssignment)
		{
			if (!symbols.IsBindingContext(semanticModel.GetSymbolInfo(initializerAssignment.Left, cancellationToken).Symbol))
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

			if (statements[index] is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }
				&& assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
				&& assignment.Left is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax target }
				&& IsBindingContextWrite(assignment)
				&& SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(target, cancellationToken).Symbol, local))
			{
				assignedBindingContext = assignment.Right;
				latestWrite = assignment;
			}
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
				|| (latestWrite?.Left is MemberAccessExpressionSyntax writtenMember && writtenMember.Expression == reference))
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

	// A local function declared after the binding can still run before it.
	static bool IsInLocalFunctionOf(SyntaxNode methodBody, SyntaxNode reference)
		=> reference.Ancestors().TakeWhile(ancestor => ancestor != methodBody).Any(static ancestor => ancestor is LocalFunctionStatementSyntax);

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
			BaseObjectCreationExpressionSyntax templateCreation
				when SymbolEqualityComparer.Default.Equals(semanticModel.GetTypeInfo(templateCreation, cancellationToken).Type, symbols.DataTemplate)
				=> TryGetItemContextOfTemplate(templateCreation, depth, out context),

			InvocationExpressionSyntax itemTemplateCall
				when semanticModel.GetSymbolInfo(itemTemplateCall, cancellationToken).Symbol is IMethodSymbol method
					&& symbols.IsMarkupMethod(method, symbols.BindableLayoutExtensions, "ItemTemplate")
				=> TryGetItemContextOfItemsView(FluentChain.FromCall(itemTemplateCall), depth, out context),

			_ => false
		};
	}

	bool TryGetItemContextOfTemplate(BaseObjectCreationExpressionSyntax templateCreation, int depth, out ProvenBindingContext context)
	{
		context = default;

		switch (FluentChain.GetContainingNode(templateCreation, out var templateExpression))
		{
			case ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax itemTemplateCall } }
				when semanticModel.GetSymbolInfo(itemTemplateCall, cancellationToken).Symbol is IMethodSymbol method
					&& (symbols.IsMarkupMethod(method, symbols.ItemsViewExtensions, "ItemTemplate") || symbols.IsMarkupMethod(method, symbols.BindableLayoutExtensions, "ItemTemplate")):
				return TryGetItemContextOfItemsView(FluentChain.FromCall(itemTemplateCall), depth, out context);

			case AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "ItemTemplate" } } assignment
				when assignment.Right == templateExpression && IsObjectInitializerMember(assignment)
					&& assignment.Parent?.Parent is BaseObjectCreationExpressionSyntax itemsViewCreation:
				return TryGetItemContextOfItemsView(FluentChain.FromRoot(itemsViewCreation), depth, out context);

			default:
				return false;
		}
	}

	/// <summary>
	/// Each item view of an ItemsView or BindableLayout gets its item as its BindingContext.
	/// The item type is certain only when the ItemsSource and ItemTemplate are each set once, in this chain, and nothing else can reach the view to change them.
	/// </summary>
	bool TryGetItemContextOfItemsView(FluentChain itemsViewChain, int depth, out ProvenBindingContext context)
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
		var itemsSources = new List<(ITypeSymbol Type, Location Location)>();

		if (itemsViewCreation.Initializer is InitializerExpressionSyntax initializer)
		{
			foreach (var member in initializer.Expressions.OfType<AssignmentExpressionSyntax>())
			{
				switch ((member.Left as IdentifierNameSyntax)?.Identifier.ValueText)
				{
					// An app's own control, such as a calendar, can wrap each item before it hands it to the template.
					case "ItemsSource" or "ItemTemplate" when !IsControlsProperty(member.Left):
						return false;
					case "ItemTemplate":
						templateCount++;
						break;
					case "ItemsSource" when TryGetStaticType(member.Right, out var itemsSourceType):
						itemsSources.Add((itemsSourceType, member.Right.GetLocation()));
						break;
					case "ItemsSource" or "ItemTemplateSelector" or "IsGrouped" or "IsGroupingEnabled" or "BindingContext":
						return false;
				}
			}
		}

		foreach (var call in itemsViewChain.Calls)
		{
			if (semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol method)
			{
				return false;
			}

			if (symbols.IsMarkupMethod(method, symbols.ItemsViewExtensions, "ItemTemplate") || symbols.IsMarkupMethod(method, symbols.BindableLayoutExtensions, "ItemTemplate"))
			{
				templateCount++;
			}
			else if ((symbols.IsMarkupMethod(method, symbols.ItemsViewExtensions, "ItemsSource") || symbols.IsMarkupMethod(method, symbols.BindableLayoutExtensions, "ItemsSource"))
				&& call.ArgumentList.Arguments is [var itemsSourceArgument]
				&& TryGetStaticType(itemsSourceArgument.Expression, out var itemsSourceType))
			{
				itemsSources.Add((itemsSourceType, itemsSourceArgument.Expression.GetLocation()));
			}
			else if (TryGetTypedItemsSourceBinding(call, method, out var boundItemsSourceType, out var getterLocation))
			{
				itemsSources.Add((boundItemsSourceType, getterLocation));
			}
			else if (symbols.IsMarkupMethod(method, symbols.BindableLayoutExtensions, "ItemTemplateSelector")
				|| ReferencesItemsProperty(call)
				|| IsAssignCall(call)
				|| !IsSafeCall(call))
			{
				return false;
			}
		}

		if (templateCount != 1 || itemsSources.Count != 1 || !TryGetItemType(itemsSources[0].Type, out var itemType))
		{
			return false;
		}

		context = new(itemType, itemsSources[0].Location, BindingContextOrigin.ItemsSourceItem, MarkupSymbols.GetDisplayName(itemsViewType));
		return true;
	}

	bool TryGetTypedItemsSourceBinding(InvocationExpressionSyntax call, IMethodSymbol method, [NotNullWhen(true)] out ITypeSymbol? itemsSourceType, out Location getterLocation)
	{
		itemsSourceType = null;
		getterLocation = call.GetLocation();

		if (!TypedBindingCall.IsTypedBindingMethod(method, symbols)
			|| method.Name is not "Bind"
			|| TypedBindingCall.FindArgument(call, method, "targetProperty") is not ArgumentSyntax targetArgument
			|| !symbols.IsItemsSourceProperty(semanticModel.GetSymbolInfo(targetArgument.Expression, cancellationToken).Symbol)
			|| TypedBindingCall.FindArgument(call, method, "getter") is not ArgumentSyntax getterArgument)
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

	bool ReferencesItemsProperty(InvocationExpressionSyntax call)
		=> call.ArgumentList.DescendantNodes().OfType<IdentifierNameSyntax>().Any(static identifier
			=> identifier.Identifier.ValueText is "ItemsSourceProperty" or "ItemTemplateProperty" or "ItemTemplateSelectorProperty" or "IsGroupedProperty" or "IsGroupingEnabledProperty");

	bool TryGetItemType(ITypeSymbol itemsSourceType, [NotNullWhen(true)] out ITypeSymbol? itemType)
	{
		itemType = null;

		var candidates = itemsSourceType switch
		{
			IArrayTypeSymbol array => [array.ElementType],
			INamedTypeSymbol named when SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, symbols.GenericEnumerable) => [named.TypeArguments[0]],
			_ => itemsSourceType.AllInterfaces
				.Where(item => SymbolEqualityComparer.Default.Equals(item.OriginalDefinition, symbols.GenericEnumerable))
				.Select(static item => item.TypeArguments[0])
				.Distinct<ITypeSymbol>(SymbolEqualityComparer.Default)
				.ToArray()
		};

		if (candidates is not [ITypeSymbol candidate] || !IsProvableType(candidate))
		{
			return false;
		}

		// A grouped ItemsView gives its item views the elements of each group, so a collection item type proves nothing.
		if (candidate.SpecialType is not SpecialType.System_String
			&& (SymbolEqualityComparer.Default.Equals(candidate, symbols.Enumerable) || candidate.AllInterfaces.Contains(symbols.Enumerable, SymbolEqualityComparer.Default)))
		{
			return false;
		}

		itemType = candidate;
		return true;
	}

	// A view kept in a field, a local or a property of the app's own can get other items later, so only a MAUI content property may hold it.
	bool IsPlacedWhereNothingElseCanReachIt(ExpressionSyntax placedExpression)
		=> FluentChain.GetContainingNode(placedExpression, out var expression) switch
		{
			AssignmentExpressionSyntax assignment => assignment.Right == expression && IsChildContentProperty(assignment.Left) && (IsObjectInitializerMember(assignment) || (assignment.Parent is ExpressionStatementSyntax && IsThisMember(assignment.Left))),
			InitializerExpressionSyntax initializer => initializer.IsKind(SyntaxKind.CollectionInitializerExpression),
			LambdaExpressionSyntax lambda => lambda.ExpressionBody == expression,
			ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } => IsPlacingCall(call),
			_ => false
		};

	/// <summary>Whether the call places its arguments in the object, as <c>Content = ...</c> and <c>Children = { ... }</c> do.</summary>
	bool IsPlacingCall(InvocationExpressionSyntax call)
	{
		if (semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol { Name: "Content" or "Children" } method
			|| !symbols.IsMarkupFluentMethod(method))
		{
			return false;
		}

		// ContentPresenter has a Content method too, but an assignment to its Content isn't followed either.
		var receiverType = (method.ReducedFrom ?? method).Parameters[0].Type;
		for (var type = receiverType is ITypeParameterSymbol typeParameter ? typeParameter.ConstraintTypes.FirstOrDefault() : receiverType; type is not null; type = type.BaseType)
		{
			if (type.GetMembers(method.Name).OfType<IPropertySymbol>().FirstOrDefault() is IPropertySymbol property)
			{
				return symbols.IsChildContentProperty(property) || symbols.IsLayoutChildrenProperty(property);
			}
		}

		return false;
	}

	bool AreCallsSafe(IEnumerable<InvocationExpressionSyntax> calls) => calls.All(IsSafeCall);

	/// <summary>Whether a fluent call can't change the object's BindingContext, its Content or its children.</summary>
	bool IsSafeCall(InvocationExpressionSyntax call)
	{
		if (semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol method
			|| !symbols.IsMarkupFluentMethod(method)
			// Nothing in the views that a call places can set this object's BindingContext, and searching them for every binding is slow.
			|| (!IsPlacingCall(call) && NamesBindingContextPropertyOfItsObject(call)))
		{
			return false;
		}

		return !symbols.IsMarkupMethod(method, symbols.ObjectExtensions, "Invoke")
			|| (call.ArgumentList.Arguments is [{ Expression: LambdaExpressionSyntax action }] && IsHarmlessAction(action));
	}

	// The arguments of `.ItemTemplate(...)` or `.Behaviors(...)` can hold other objects. A Markup call in there, such as `new Border().Bind(BindableObject.BindingContextProperty, ...)`, sets the context of its own object.
	bool NamesBindingContextPropertyOfItsObject(InvocationExpressionSyntax call)
		=> call.ArgumentList.DescendantNodes().OfType<IdentifierNameSyntax>().Any(identifier => identifier.Identifier.ValueText is "BindingContextProperty"
			&& symbols.IsBindingContextProperty(semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol)
			&& !identifier.Ancestors().TakeWhile(ancestor => ancestor != call).OfType<InvocationExpressionSyntax>().Any(IsMarkupFluentCall));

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

	/// <summary>MAUI's controls never set their own BindingContext; a type of the app's own does only if its code or its XAML writes one.</summary>
	bool KeepsInheritedBindingContexts(ITypeSymbol? type)
	{
		for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
		{
			if (symbols.IsControlsType(current))
			{
				return true;
			}

			// A compiled type from another library could set its own BindingContext, and its code can't be read here.
			if (current.DeclaringSyntaxReferences.IsEmpty || HasXamlMissingFromItsCode(current) || writerCache.WritesBindingContext(current, cancellationToken))
			{
				return false;
			}
		}

		return false;
	}

	// With MAUI's XamlC and Runtime inflators, InitializeComponent calls LoadFromXaml, so the code never shows a BindingContext set in XAML.
	// Only InitializeComponent counts: Debug builds with the default SourceGen inflator call LoadFromXaml too, in InitializeComponentRuntime.
	bool HasXamlMissingFromItsCode(INamedTypeSymbol type)
		=> type.GetMembers("InitializeComponent")
			.SelectMany(static method => method.DeclaringSyntaxReferences)
			.Any(reference => reference.GetSyntax(cancellationToken).DescendantNodes().OfType<IdentifierNameSyntax>().Any(static identifier => identifier.Identifier.ValueText is "LoadFromXaml"));

	static AssignmentExpressionSyntax? FindObjectInitializerAssignment(BaseObjectCreationExpressionSyntax creation, string memberName)
		=> creation.Initializer is InitializerExpressionSyntax initializer && initializer.IsKind(SyntaxKind.ObjectInitializerExpression)
			? initializer.Expressions.OfType<AssignmentExpressionSyntax>().FirstOrDefault(assignment => assignment.Left is IdentifierNameSyntax name && string.Equals(name.Identifier.ValueText, memberName, StringComparison.Ordinal))
			: null;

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