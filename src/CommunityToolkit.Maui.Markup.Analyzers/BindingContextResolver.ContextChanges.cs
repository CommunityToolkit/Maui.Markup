using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>What a search for code that could change a BindingContext asks.</summary>
enum ContextChangeQuestion
{
	/// <summary>Could running this code change the BindingContext of its page or control, or of a view in it?</summary>
	Context,

	/// <summary>Could running it do that, or replace the page's Content? The view that was checked would never get the context then.</summary>
	ContextOrContent,

	/// <summary>The same for code that runs after the Content is built. It can give a view in there its own context before the page gets one, also in an event handler.</summary>
	ContextOrBuiltContent,

	/// <summary>Could an event handler or a command that is added in this Content do it, as in <c>companies.SelectionChanged += OnCompanySelected</c>, when later code sets <c>companies.SelectedItem</c>?</summary>
	ContextInHandler,

	/// <summary>Could an override, an event handler, a behavior or a style in this type do it when .NET MAUI runs it?</summary>
	ContextInCallback
}

sealed partial class BindingContextResolver
{
	static readonly HashSet<string> overridesCalledWhilePageIsBuilt = new(StringComparer.Ordinal)
	{
		"OnBindingContextChanged", "OnPropertyChanged", "OnPropertyChanging", "OnChildAdded", "OnParentSet", "OnParentChanging", "OnParentChanged"
	};

	static readonly HashSet<string> eventsRaisedWhilePageIsBuilt = new(StringComparer.Ordinal)
	{
		"BindingContextChanged", "PropertyChanged", "PropertyChanging", "ChildAdded", "DescendantAdded", "ParentChanging", "ParentChanged"
	};

	static ExpressionSyntax? GetObjectOfCall(InvocationExpressionSyntax call)
		=> call.Expression switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Expression,
			MemberBindingExpressionSyntax => call.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression,
			_ => null
		};

	static bool IsMethodOrPropertyName(ExpressionSyntax expression) => expression is SimpleNameSyntax or MemberAccessExpressionSyntax;

	/// <summary>
	/// Whether this code could change a BindingContext, for example through a view model locator.
	/// It follows the app's own methods, property setters and callbacks. Code that it can't follow counts as a change, so that the analyzer stays silent.
	/// </summary>
	bool CouldChangeContext(SyntaxNode code, ContextChangeQuestion question)
		=> !SkipsContextChanges && writerCache.GetOrAddContextChange(code, question, (code, question) =>
		{
			var resolverForCode = GetResolverForFileOf(code);

			return question switch
			{
				ContextChangeQuestion.ContextInCallback => resolverForCode.HasCallbackThatCouldChangeContext(code),
				ContextChangeQuestion.ContextInHandler => resolverForCode.HasHandlerThatCouldChangeContext(code),
				_ => resolverForCode.CouldChangeContext(code, new ContextChangeSearch(IncludesContentChanges: question is not ContextChangeQuestion.Context) { IsContentBuilt = question is ContextChangeQuestion.ContextOrBuiltContent })
			};
		});

	/// <summary>Whether code that .NET MAUI runs while it sets a property of this page, or adds a view to it, could change a BindingContext.</summary>
	bool CouldCallbackChangeContext(INamedTypeSymbol? pageType)
		=> GetAppTypes(pageType).Any(type => !symbols.IsDeclaredInThisProject(type) || GetDeclarations(type).Any(declaration => CouldChangeContext(declaration, ContextChangeQuestion.ContextInCallback)));

	/// <summary>Whether any code of this control, not counting its base types, could change a BindingContext.</summary>
	bool CouldCodeOfControlChangeContext(INamedTypeSymbol type)
		=> !symbols.IsDeclaredInThisProject(type) || GetMembersWithoutXaml(type).Any(member => CouldChangeContext(member, ContextChangeQuestion.Context));

	/// <summary>Whether code of this type, other than its constructors, could replace the BindingContext that an object gets where the app creates it.</summary>
	bool HasMembersThatCouldChangeContext(INamedTypeSymbol? type)
		=> GetAppTypes(type).Any(appType => !symbols.IsDeclaredInThisProject(appType)
			|| GetMembersWithoutXaml(appType).Any(member => member is not ConstructorDeclarationSyntax && CouldChangeContext(member, ContextChangeQuestion.Context)));

	IEnumerable<SyntaxNode> GetDeclarations(INamedTypeSymbol type)
		=> type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(cancellationToken));

	// These methods are followed where a constructor calls them. In Debug builds, nothing in the code calls the second one, which loads the XAML at run time.
	IEnumerable<MemberDeclarationSyntax> GetMembersWithoutXaml(INamedTypeSymbol type)
		=> GetDeclarations(type)
			.OfType<TypeDeclarationSyntax>()
			.SelectMany(static declaration => declaration.Members)
			.Where(static member => member is not MethodDeclarationSyntax { Identifier.ValueText: "InitializeComponent" or "InitializeComponentRuntime" });

	bool HasCallbackThatCouldChangeContext(SyntaxNode typeDeclaration)
		=> typeDeclaration.DescendantNodes().Any(node => node switch
		{
			MethodDeclarationSyntax method => method.Modifiers.Any(SyntaxKind.OverrideKeyword)
				&& overridesCalledWhilePageIsBuilt.Contains(method.Identifier.ValueText)
				&& CouldChangeContext(method, ContextChangeQuestion.Context),
			AssignmentExpressionSyntax assignment => assignment.IsKind(SyntaxKind.AddAssignmentExpression)
				&& semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IEventSymbol @event
				&& IsRaisedWhilePageIsBuilt(@event)
				&& CouldHandlerChangeContext(assignment.Right, new ContextChangeSearch(IncludesContentChanges: false)),
			BaseObjectCreationExpressionSyntax creation => semanticModel.GetTypeInfo(creation, cancellationToken).Type is INamedTypeSymbol type
				&& (IsBehaviorThatCouldChangeContext(type, new ContextChangeSearch(IncludesContentChanges: false))
					|| ((symbols.DerivesFrom(type, symbols.Setter) || symbols.DerivesFrom(type, symbols.MarkupStyle)) && CouldChangeContext(creation, ContextChangeQuestion.Context))),
			_ => false
		});

	bool HasHandlerThatCouldChangeContext(SyntaxNode content)
	{
		var search = new ContextChangeSearch(IncludesContentChanges: false) { IsContentBuilt = true };

		return content.DescendantNodes().Any(node => node switch
		{
			AssignmentExpressionSyntax assignment => assignment.IsKind(SyntaxKind.AddAssignmentExpression)
				&& semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IEventSymbol
				&& CouldHandlerChangeContext(assignment.Right, search),
			AnonymousFunctionExpressionSyntax { Parent: ArgumentSyntax { Parent.Parent: BaseObjectCreationExpressionSyntax creation } } lambda => !symbols.DerivesFrom(semanticModel.GetTypeInfo(creation, cancellationToken).Type, symbols.DataTemplate) && CouldChangeContext(lambda, search),
			SimpleNameSyntax name => NamesCallbackThatCouldChangeContext(name, search),
			_ => false
		});
	}

	bool CouldChangeContext(SyntaxNode code, ContextChangeSearch search)
		=> code.DescendantNodesAndSelf().Any(node => node switch
		{
			InvocationExpressionSyntax call => !IsNameOf(call) && CouldCallChangeContext(call, search),
			AssignmentExpressionSyntax assignment => CouldAssignmentChangeContext(assignment, search),
			BaseObjectCreationExpressionSyntax creation => CouldNewObjectChangeContext(creation, search),
			SimpleNameSyntax name => NamesPropertyThatCouldChangeContext(name, search) || NamesCallbackThatCouldChangeContext(name, search),
			ThisExpressionSyntax => CouldThisReachOtherCode(node, search),
			_ => false
		});

	bool CouldCallChangeContext(InvocationExpressionSyntax call, ContextChangeSearch search)
	{
		if (semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol method)
		{
			return true;
		}

		if (symbols.IsMarkupFluentMethod(method))
		{
			return !IsHarmlessMarkupCall(call, method, search);
		}

		var target = GetObjectOfCall(call);
		var isOnThis = !method.IsStatic && target is (null or ThisExpressionSyntax or BaseExpressionSyntax);
		var passesView = call.ArgumentList.Arguments.Any(argument => IsView(argument.Expression));

		if (method.MethodKind is MethodKind.DelegateInvoke)
		{
			return passesView && !(target is not null && semanticModel.GetSymbolInfo(target, cancellationToken).Symbol is IEventSymbol);
		}

		if (isOnThis && overridesCalledWhilePageIsBuilt.Contains(method.Name))
		{
			return false;
		}

		if (IsFrameworkAssembly(method.ContainingAssembly))
		{
			return (passesView && target is not null && IsMemberOfOtherObject(target)) || CouldFrameworkCallChangeContext(call, method, target, isOnThis, search);
		}

		// A method that gets no view can still reach one through its own object, or through a static field.
		return (passesView || isOnThis || (target is not null && !method.IsStatic && IsView(target)) || (method.IsStatic && symbols.IsDeclaredInThisProject(method.ContainingType)))
			&& !IsHarmlessAppMember(method.ReducedFrom ?? method, search);
	}

	// .NET MAUI's own methods never choose a BindingContext, but they can take away the Content.
	bool CouldFrameworkCallChangeContext(InvocationExpressionSyntax call, IMethodSymbol method, ExpressionSyntax? target, bool isOnThis, ContextChangeSearch search)
	{
		if (method.Name is "SetInheritedBindingContext" or "LoadFromXaml")
		{
			return true;
		}

		if (!search.IncludesContentChanges)
		{
			return false;
		}

		var arguments = call.ArgumentList.Arguments;
		var removesSomething = method.Name.StartsWith("Clear", StringComparison.Ordinal) || method.Name.StartsWith("Remove", StringComparison.Ordinal);

		return isOnThis || arguments.Any(static argument => argument.Expression is ThisExpressionSyntax)
			? removesSomething || arguments.Any(argument => NamesPropertyThatChangesTheTree(argument.Expression))
			: removesSomething && target is not null && IsThisMember(target) && semanticModel.GetSymbolInfo(target, cancellationToken).Symbol is IPropertySymbol property && !IsHarmlessPropertyWrite(property);
	}

	bool NamesPropertyThatChangesTheTree(ExpressionSyntax expression)
		=> IsMethodOrPropertyName(expression)
			&& semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol is IFieldSymbol field
			&& propertiesThatChangeTheTreeOrItsContext.Any(propertyName => string.Equals(field.Name, $"{propertyName}Property", StringComparison.Ordinal));

	/// <summary>Whether a Markup call, such as <c>this.Padding(12)</c>, keeps the context and the Content, unlike <c>this.Content(...)</c>. Children only adds views.</summary>
	bool IsHarmlessMarkupCall(InvocationExpressionSyntax call, IMethodSymbol method, ContextChangeSearch search)
	{
		if (!search.IncludesContentChanges || FluentChain.FromCall(call).Root is not ThisExpressionSyntax)
		{
			// Another view that replaces its own Content doesn't touch the page's.
			return IsSafeCall(call, search with { IncludesContentChanges = false });
		}

		return IsSafeCall(call, search)
			&& !call.ArgumentList.Arguments.Any(argument => NamesPropertyThatChangesTheTree(argument.Expression))
			&& MarkupMethodProperties.FindSetProperties(method, method.ReceiverType as INamedTypeSymbol ?? symbols.BindableObject, symbols).All(property => symbols.IsLayoutChildrenProperty(property) || IsHarmlessPropertyOfThis(property, search));
	}

	bool CouldAssignmentChangeContext(AssignmentExpressionSyntax assignment, ContextChangeSearch search)
	{
		if (KeepsViewInOtherObject(assignment) || (search.IsContentBuilt && GivesViewToOtherCode(assignment, search)))
		{
			return true;
		}

		if (IsObjectInitializerMember(assignment) || SetsContextOfBehavior(assignment))
		{
			return false;
		}

		return IsBindingContextWrite(assignment)
			|| (assignment.Left is TupleExpressionSyntax tuple ? tuple.Arguments.Select(static argument => argument.Expression) : [assignment.Left]).Any(target => semanticModel.GetSymbolInfo(target, cancellationToken).Symbol switch
			{
				IEventSymbol @event => assignment.IsKind(SyntaxKind.AddAssignmentExpression) && (search.IsContentBuilt || IsRaisedWhilePageIsBuilt(@event)) && CouldHandlerChangeContext(assignment.Right, search),
				IPropertySymbol property => (IsThisMember(target) || IsExtensionProperty(property)) && !IsHarmlessPropertyOfThis(property, search),
				null => IsThisMember(target),
				_ => false
			});
	}

	// `presenter.SetPanel(companyLayout)` stores the view, so that the presenter can change its context later. A view or a behavior can do it only in its own code, which is followed.
	bool KeepsViewInOtherObject(AssignmentExpressionSyntax assignment)
		=> IsMemberOfOtherObject(assignment.Left) && IsView(assignment.Right);

	bool IsMemberOfOtherObject(ExpressionSyntax target)
		=> target is ElementAccessExpressionSyntax collectionItem
			? IsMemberOfOtherObject(collectionItem.Expression)
			: IsThisMember(target)
				&& semanticModel.GetSymbolInfo(target, cancellationToken).Symbol is (IPropertySymbol or IFieldSymbol) and { ContainingType: INamedTypeSymbol owner }
				&& !symbols.DerivesFrom(owner, symbols.Element)
				&& !symbols.DerivesFrom(owner, symbols.Behavior);

	// In `presenter.Panel = companyLayout`, the presenter can change the context of companyLayout later. A view can do it only in its own code, which is followed.
	bool GivesViewToOtherCode(AssignmentExpressionSyntax assignment, ContextChangeSearch search)
		=> !IsThisMember(assignment.Left)
			&& semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is (IPropertySymbol or IFieldSymbol) and { ContainingType: INamedTypeSymbol owner } member
			&& !IsFrameworkAssembly(owner.ContainingAssembly)
			&& IsView(assignment.Right)
			&& (!symbols.DerivesFrom(owner, symbols.Element) || (symbols.IsDeclaredInThisProject(owner) && !IsHarmlessAppMember(member, search)));

	// A behavior often copies the context of its view, as in `BindingContext = associatedObject.BindingContext`. That changes only its own.
	bool SetsContextOfBehavior(AssignmentExpressionSyntax assignment)
		=> IsBindingContextWrite(assignment)
			&& IsThisMember(assignment.Left)
			&& symbols.DerivesFrom(semanticModel.GetEnclosingSymbol(assignment.SpanStart, cancellationToken)?.ContainingType, symbols.Behavior);

	bool IsRaisedWhilePageIsBuilt(IEventSymbol @event)
		=> eventsRaisedWhilePageIsBuilt.Contains(@event.Name) && symbols.IsControlsType(@event.ContainingType);

	bool CouldHandlerChangeContext(ExpressionSyntax handler, ContextChangeSearch search)
		=> handler is AnonymousFunctionExpressionSyntax lambda
			? CouldChangeContext(lambda, search)
			: semanticModel.GetSymbolInfo(handler, cancellationToken).Symbol is not IMethodSymbol method || !IsHarmlessAppMember(method, search);

	/// <summary>Whether the object initializer sets an extension property that could change the context, as in <c>new Border { ViewModel = company }</c>.</summary>
	bool CouldInitializerChangeContext(BaseObjectCreationExpressionSyntax creation)
		=> creation.Initializer is InitializerExpressionSyntax initializer
			&& initializer.Expressions.OfType<AssignmentExpressionSyntax>().Any(assignment => semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IPropertySymbol property
				&& IsExtensionProperty(property)
				&& !IsHarmlessAppMember(property, new ContextChangeSearch(IncludesContentChanges: false)));

	static bool IsExtensionProperty(IPropertySymbol property) => property.ContainingType.TypeKind is TypeKind.Extension;

	bool IsHarmlessPropertyOfThis(IPropertySymbol property, ContextChangeSearch search)
		=> symbols.IsControlsType(property.ContainingType)
			? IsHarmlessPropertyWrite(property) || (!search.IncludesContentChanges && !symbols.IsBindingContext(property))
			: IsHarmlessAppMember(property, search);

	bool CouldNewObjectChangeContext(BaseObjectCreationExpressionSyntax creation, ContextChangeSearch search)
	{
		if (semanticModel.GetTypeInfo(creation, cancellationToken).Type is not INamedTypeSymbol type || IsFrameworkAssembly(type.ContainingAssembly))
		{
			return false;
		}

		if (IsBehaviorThatCouldChangeContext(type, search))
		{
			return true;
		}

		if (creation.ArgumentList is not ArgumentListSyntax argumentList || !argumentList.Arguments.Any(argument => IsView(argument.Expression)))
		{
			return false;
		}

		return !symbols.DerivesFrom(type, symbols.Element)
			|| argumentList.Arguments.Any(static argument => argument.Expression is ThisExpressionSyntax)
			|| (search.IsContentBuilt && symbols.IsDeclaredInThisProject(type) && semanticModel.GetSymbolInfo(creation, cancellationToken).Symbol is IMethodSymbol constructor && !IsHarmlessAppMember(constructor, search));
	}

	// .NET MAUI gives a behavior the view it's added to. The behaviors of CommunityToolkit.Maui leave its context alone.
	bool IsBehaviorThatCouldChangeContext(INamedTypeSymbol type, ContextChangeSearch search)
		=> symbols.DerivesFrom(type, symbols.Behavior)
			&& GetAppTypes(type).Any(behavior => behavior.ContainingAssembly.Name is not "CommunityToolkit.Maui" && !IsHarmlessAppMember(behavior, search));

	// The propertyChanged callback of a view model locator's attached property gets the view and sets its BindingContext.
	bool NamesPropertyThatCouldChangeContext(SimpleNameSyntax name, ContextChangeSearch search)
		=> name.Identifier.ValueText.Contains("Property")
			&& semanticModel.GetSymbolInfo(name, cancellationToken).Symbol is (IFieldSymbol { Type.Name: "BindableProperty" or "BindablePropertyKey" } or IPropertySymbol { Type.Name: "BindableProperty" or "BindablePropertyKey" }) and ISymbol property
			&& (symbols.IsBindingContextProperty(property) || (!symbols.IsControlsType(property.ContainingType) && !IsHarmlessAppMember(property, search)));

	/// <summary>Whether a method that this code hands over, as in <c>viewModel.Load(OnLoaded)</c>, could change a BindingContext.</summary>
	bool NamesCallbackThatCouldChangeContext(SimpleNameSyntax name, ContextChangeSearch search)
	{
		ExpressionSyntax callback = name.Parent is MemberAccessExpressionSyntax memberAccess && memberAccess.Name == name ? memberAccess : name;

		return callback.Parent is ArgumentSyntax { Parent.Parent: ExpressionSyntax receiver }
			// A call can run it at once. A command, for example, runs it later.
			&& (receiver is InvocationExpressionSyntax || search.IsContentBuilt)
			&& semanticModel.GetSymbolInfo(callback, cancellationToken).Symbol is IMethodSymbol method
			&& !IsFrameworkAssembly(method.ContainingAssembly)
			&& !IsHarmlessAppMember(method.ReducedFrom ?? method, search);
	}

	bool CouldThisReachOtherCode(SyntaxNode thisExpression, ContextChangeSearch search)
		=> thisExpression.Parent switch
		{
			MemberAccessExpressionSyntax or ArgumentSyntax => false,
			AssignmentExpressionSyntax assignment when IsObjectInitializerMember(assignment) => !IsFrameworkAssembly(semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol?.ContainingAssembly),
			// The code that .NET MAUI generates from XAML starts with `var __root = this;`.
			EqualsValueClauseSyntax => search.IncludesContentChanges,
			_ => true
		};

	/// <summary>Whether the app's own method, property, bindable property or type runs only code that keeps every BindingContext.</summary>
	bool IsHarmlessAppMember(ISymbol member, ContextChangeSearch search)
	{
		var implementation = GetImplementation(member.OriginalDefinition);

		// A search that already follows it gets its answer from there.
		if (SkipsContextChanges || !search.TryFollow(implementation))
		{
			return true;
		}

		return !(implementation.IsVirtual || implementation.IsAbstract || implementation.IsOverride)
			&& !implementation.DeclaringSyntaxReferences.IsEmpty
			&& implementation.DeclaringSyntaxReferences.All(reference => semanticModel.Compilation.ContainsSyntaxTree(reference.SyntaxTree)
				&& reference.GetSyntax(cancellationToken) is SyntaxNode declaration
				// The static constructor creates it then, perhaps with a callback.
				&& !(implementation is IFieldSymbol && declaration is VariableDeclaratorSyntax { Initializer: null })
				&& !GetResolverForFileOf(declaration).CouldChangeContext(declaration, search));
	}

	static ISymbol GetImplementation(ISymbol member)
		=> member switch
		{
			IMethodSymbol { PartialImplementationPart: IMethodSymbol implementation } => implementation,
			IPropertySymbol { PartialImplementationPart: IPropertySymbol implementation } => implementation,
			_ => member
		};

	/// <summary>Whether this is a view, or a collection of views.</summary>
	bool IsView(ExpressionSyntax expression)
	{
		var typeInfo = semanticModel.GetTypeInfo(expression, cancellationToken);
		return IsView(typeInfo.Type ?? typeInfo.ConvertedType);
	}

	bool IsView(ITypeSymbol? type) => IsView(type, new HashSet<ISymbol>(SymbolEqualityComparer.Default));

	// `class TreeNode<TNode> : List<TNode> where TNode : TreeNode<TNode>` names itself in its constraint.
	bool IsView(ITypeSymbol? type, HashSet<ISymbol> followedTypeParameters)
		=> type switch
		{
			ITypeParameterSymbol typeParameter => followedTypeParameters.Add(typeParameter) && typeParameter.ConstraintTypes.Any(constraint => IsView(constraint, followedTypeParameters)),
			IArrayTypeSymbol array => IsView(array.ElementType, followedTypeParameters),
			INamedTypeSymbol namedType => symbols.DerivesFrom(namedType, symbols.Element)
				|| SymbolEqualityComparer.Default.Equals(namedType, symbols.BindableObject)
				|| SymbolEqualityComparer.Default.Equals(namedType, symbols.ViewInterface)
				|| (namedType.AllInterfaces.Any(static type => type.SpecialType is SpecialType.System_Collections_IEnumerable) && namedType.TypeArguments.Any(argument => IsView(argument, followedTypeParameters))),
			_ => false
		};

	/// <summary>The type and its base types, up to .NET MAUI's own.</summary>
	IEnumerable<INamedTypeSymbol> GetAppTypes(INamedTypeSymbol? type)
	{
		for (var current = type; current is not null && !symbols.IsControlsType(current); current = current.BaseType)
		{
			yield return current;
		}
	}
}

/// <summary>One search for code that could change a BindingContext.</summary>
/// <param name="IncludesContentChanges">
/// Whether replacing the page's Content counts too. It does between the statements that set the context and the Content, because the view that was checked would never get the context.
/// </param>
sealed record ContextChangeSearch(bool IncludesContentChanges)
{
	/// <summary>Whether the views whose context is checked exist already, so that a method that runs later, such as the one in <c>new Command(ShowCompany)</c>, could change theirs.</summary>
	public bool IsContentBuilt { get; init; }

	readonly HashSet<ISymbol> followedMembers = new(SymbolEqualityComparer.Default);
	readonly HashSet<ISymbol> membersFollowedForContent = new(SymbolEqualityComparer.Default);

	/// <summary>False when this search follows the member already. A view that builds another view of its own type, such as a folder with subfolders, is followed once.</summary>
	public bool TryFollow(ISymbol member) => (IncludesContentChanges ? membersFollowedForContent : followedMembers).Add(member);
}