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

	/// <summary>Could running this code change the BindingContext before a title view is placed? The page's Content doesn't matter for a title view.</summary>
	ContextBeforeTitleView,

	/// <summary>The same for code that runs after the title view is placed. It can also take the view away with another title view, before the page gets its context.</summary>
	ContextOrTitleView,

	/// <summary>
	/// Could code that this Content runs give a view that exists already its own context? <c>CreateCompanyPicker()</c> does when its handler shows the company that it selects first.
	/// An event handler or a command that is added here counts too, because later code can run it, for example by setting <c>companies.SelectedItem</c>.
	/// </summary>
	ContextInContent,

	/// <summary>Could this code of a base page's constructor do it, or add an event handler or a command that does when the derived page builds its Content?</summary>
	ContextInBaseConstructor,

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

	// The user, the window or a layout pass raises these, so their handlers run after the constructor. Code can call SendClicked() or Command.Execute(), but a page doesn't click its own button while it's built.
	static readonly HashSet<string> eventsRaisedAfterPageIsBuilt = new(StringComparer.Ordinal)
	{
		"Clicked", "Pressed", "Released", "Tapped", "Invoked", "SearchButtonPressed", "Completed", "Focused", "Unfocused", "Loaded", "Unloaded", "Appearing", "Disappearing", "NavigatedTo", "NavigatedFrom", "SizeChanged"
	};

	// Without this, every level of a deeply nested Content would search all the levels below it again.
	readonly Dictionary<BaseObjectCreationExpressionSyntax, bool> getsExistingViewByCreation = [];

	static ExpressionSyntax? GetObjectOfCall(InvocationExpressionSyntax call)
		=> call.Expression switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Expression,
			MemberBindingExpressionSyntax => call.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression,
			_ => null
		};

	/// <summary>The whole name that ends with this one, such as <c>AvatarView.TextProperty</c>.</summary>
	static ExpressionSyntax GetQualifiedName(SimpleNameSyntax name)
		=> name.Parent is MemberAccessExpressionSyntax memberAccess && memberAccess.Name == name ? memberAccess : name;

	static bool IsAssigned(ExpressionSyntax target) => target.Parent is AssignmentExpressionSyntax assignment && assignment.Left == target;

	static bool IsMethodOrPropertyName(ExpressionSyntax expression) => expression is SimpleNameSyntax or MemberAccessExpressionSyntax;

	// `.Assign(out saveButton)` and `.BindCommand(..., source: this)` don't give the new view another one.
	static bool OnlyNamesView(InvocationExpressionSyntax call)
		=> call.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: string name } && (name is "Assign" or bindingContextMethodName || TypedBindingCall.IsCandidateName(name));

	static bool IsExtensionProperty(IPropertySymbol property) => property.ContainingType.TypeKind is TypeKind.Extension;

	static ISymbol GetImplementation(ISymbol member)
		=> member switch
		{
			IMethodSymbol { PartialImplementationPart: IMethodSymbol implementation } => implementation,
			IPropertySymbol { PartialImplementationPart: IPropertySymbol implementation } => implementation,
			_ => member
		};

	// `this.ShellTitleView(null)`, `Shell.SetTitleView(this, view)` and `SetValue(Shell.TitleViewProperty, view)`
	static bool NamesTitleViewChange(SimpleNameSyntax name) => name.Identifier.ValueText is "ShellTitleView" or "SetTitleView" or "TitleViewProperty";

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
				ContextChangeQuestion.ContextInContent => resolverForCode.CouldContentChangeContext(code),
				_ => resolverForCode.CouldChangeContext(code, new ContextChangeSearch(IncludesContentChanges: question is ContextChangeQuestion.ContextOrContent or ContextChangeQuestion.ContextOrBuiltContent)
				{
					IncludesHandlers = question is not ContextChangeQuestion.Context,
					IsContentBuilt = question is ContextChangeQuestion.ContextOrBuiltContent or ContextChangeQuestion.ContextOrTitleView,
					IncludesTitleViewChanges = question is ContextChangeQuestion.ContextOrTitleView
				})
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
			InvocationExpressionSyntax call => AddsHandlerThatCouldChangeContext(call, IsRaisedWhilePageIsBuilt, new ContextChangeSearch(IncludesContentChanges: false)),
			BaseObjectCreationExpressionSyntax creation => semanticModel.GetTypeInfo(creation, cancellationToken).Type is INamedTypeSymbol type
				&& (IsBehaviorThatCouldChangeContext(type, new ContextChangeSearch(IncludesContentChanges: false))
					|| ((symbols.DerivesFrom(type, symbols.Setter) || symbols.DerivesFrom(type, symbols.MarkupStyle)) && CouldChangeContext(creation, ContextChangeQuestion.Context))),
			_ => false
		});

	bool CouldContentChangeContext(SyntaxNode content)
	{
		var pageTypes = GetOwnTypes(content);
		var search = new ContextChangeSearch(IncludesContentChanges: false) { IncludesHandlers = true, IsContentBuilt = true };

		return content.DescendantNodes(node => !IsHandlerThatRunsAfterPageIsBuilt(node)).Any(node => node switch
		{
			AssignmentExpressionSyntax assignment => IsBindingContextWrite(assignment)
				|| GivesViewToOtherCode(assignment)
				|| (assignment.IsKind(SyntaxKind.AddAssignmentExpression)
					&& semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IEventSymbol @event
					&& !IsRaisedAfterPageIsBuilt(@event)
					&& CouldHandlerChangeContext(assignment.Right, search)),
			AnonymousFunctionExpressionSyntax { Parent: ArgumentSyntax { Parent.Parent: BaseObjectCreationExpressionSyntax creation } } lambda => !symbols.DerivesFrom(semanticModel.GetTypeInfo(creation, cancellationToken).Type, symbols.DataTemplate) && CouldChangeContext(lambda, search),
			InvocationExpressionSyntax call => (CanReachExistingView(call) && CouldCallChangeContext(call, search))
				|| IsBindingContextCallOnExistingObject(call)
				|| AddsHandlerThatCouldChangeContext(call, @event => !IsRaisedAfterPageIsBuilt(@event), search),
			BaseObjectCreationExpressionSyntax creation => GetsExistingView(creation) && CouldNewObjectChangeContext(creation, search),
			SimpleNameSyntax name => NamesCallbackThatCouldChangeContext(name, search) || NamesOwnPropertyThatCouldChangeContext(name, pageTypes, search),
			_ => false
		});
	}

	// `CreateCard(company)` can reach the page's other views through its fields. `new Border().Rounded()` gets only a new view, and the view that was checked knows its own parents.
	bool CanReachExistingView(InvocationExpressionSyntax call)
	{
		var target = GetObjectOfCall(call);

		return semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
			&& !symbols.IsMarkupFluentMethod(method)
			&& ((target is null && !method.IsStatic)
				|| (target is not null && IsExistingView(target))
				|| call.ArgumentList.Arguments.Any(argument => IsExistingView(argument.Expression)));
	}

	/// <summary>Whether this is a view or a collection of views that exists already, or a new one that gets an existing view.</summary>
	bool IsExistingView(ExpressionSyntax expression)
		=> IsView(expression)
			&& ((expression is InvocationExpressionSyntax call ? FluentChain.FromCall(call).Root : FluentChain.StripParentheses(expression)) is not BaseObjectCreationExpressionSyntax creation
				|| GetsExistingView(creation));

	bool GetsExistingView(BaseObjectCreationExpressionSyntax creation)
	{
		if (!getsExistingViewByCreation.TryGetValue(creation, out var getsExistingView))
		{
			getsExistingView = creation.ArgumentList?.Arguments.Any(argument => IsExistingView(argument.Expression)) is true
				|| (creation.Initializer is InitializerExpressionSyntax initializer && PlacesExistingView(initializer))
				|| FluentChain.FromRoot(creation).Calls.Any(call => !OnlyNamesView(call) && call.ArgumentList.Arguments.Any(argument => IsExistingView(argument.Expression)));
			getsExistingViewByCreation[creation] = getsExistingView;
		}

		return getsExistingView;
	}

	/// <summary>Whether an existing view is in this initializer, or in one inside it, such as <c>Panels = { companyPanel }</c>.</summary>
	bool PlacesExistingView(InitializerExpressionSyntax initializer)
		=> initializer.Expressions.Any(member => (member is AssignmentExpressionSyntax assignment ? assignment.Right : member) switch
		{
			InitializerExpressionSyntax nestedInitializer => PlacesExistingView(nestedInitializer),
			ExpressionSyntax value => IsExistingView(value)
		});

	// `new CompanySelector(companyPanel)` and `selector.Panel = companyPanel` can keep the view, so any code of the control could change its context later.
	bool CouldControlChangeContextOfItsView(INamedTypeSymbol control)
		=> symbols.IsDeclaredInThisProject(control) && GetAppTypes(control).Any(CouldCodeOfControlChangeContext);

	/// <summary>The type that this code is in, and its base types.</summary>
	List<INamedTypeSymbol> GetOwnTypes(SyntaxNode code)
	{
		var enclosingSymbol = semanticModel.GetEnclosingSymbol(code.SpanStart, cancellationToken);
		return [.. GetAppTypes(enclosingSymbol as INamedTypeSymbol ?? enclosingSymbol?.ContainingType)];
	}

	/// <summary>Whether this is a property of the page, such as <c>View CompanyPicker => ...</c>, whose code could change a BindingContext.</summary>
	bool NamesOwnPropertyThatCouldChangeContext(SimpleNameSyntax name, List<INamedTypeSymbol> ownTypes, ContextChangeSearch search)
		// Looking up every name in a long Content would be slow
		=> ownTypes.Any(type => type.GetMembers(name.Identifier.ValueText).Any(static member => member is IPropertySymbol))
			&& semanticModel.GetSymbolInfo(name, cancellationToken).Symbol is IPropertySymbol property
			// Reading text or a number, such as the title that a derived page chooses, gives no view a context
			&& (property.Type is { IsValueType: false, SpecialType: not SpecialType.System_String } || IsAssigned(GetQualifiedName(name)))
			&& ownTypes.Any(type => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, property.ContainingType.OriginalDefinition))
			// `new TViewModel BindingContext { get => ...; set => base.BindingContext = value; }` changes nothing when it's read
			&& !IsHarmlessAppMember(IsAssigned(GetQualifiedName(name)) ? property : property.GetMethod ?? (ISymbol)property, search);

	bool CouldChangeContext(SyntaxNode code, ContextChangeSearch search)
	{
		var ownTypes = search.IncludesHandlers ? GetOwnTypes(code) : [];

		return code.DescendantNodesAndSelf(node => !IsHandlerThatRunsAfterPageIsBuilt(node)).Any(node => node switch
		{
			InvocationExpressionSyntax call => !IsNameOf(call) && CouldCallChangeContext(call, search),
			AssignmentExpressionSyntax assignment => CouldAssignmentChangeContext(assignment, search),
			BaseObjectCreationExpressionSyntax creation => CouldNewObjectChangeContext(creation, search),
			SimpleNameSyntax name => (search.IncludesTitleViewChanges && NamesTitleViewChange(name)) || (!NamesOwnPropertyOfNewView(name) && NamesPropertyThatCouldChangeContext(name, search)) || NamesCallbackThatCouldChangeContext(name, search) || NamesOwnPropertyThatCouldChangeContext(name, ownTypes, search),
			ThisExpressionSyntax => CouldThisReachOtherCode(node, search),
			_ => false
		});
	}

	/// <summary>Whether a later call in the chain of the title view, as in <c>.ShellTitleView(logo).ShellTitleView(null)</c>, replaces it.</summary>
	bool IsTitleViewReplacedInChain(InvocationExpressionSyntax titleViewCall)
	{
		var chain = FluentChain.FromCall(titleViewCall);
		return chain.Calls.Skip(chain.IndexOf(titleViewCall) + 1).Any(call => (call.Expression is MemberAccessExpressionSyntax access && NamesTitleViewChange(access.Name))
			|| CouldChangeContext(call.ArgumentList, ContextChangeQuestion.ContextOrTitleView));
	}

	bool CouldCallChangeContext(InvocationExpressionSyntax call, ContextChangeSearch search)
	{
		if (semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol method)
		{
			return true;
		}

		if (symbols.IsMarkupFluentMethod(method))
		{
			if (IsNamedBindingContext(call))
			{
				return IsBindingContextCallOnExistingObject(call);
			}

			return !IsHarmlessMarkupCall(call, method, search) || AddsHandlerThatCouldChangeContext(call, @event => CouldBeRaisedBeforePageIsBuilt(@event, search), search);
		}

		var target = GetObjectOfCall(call);
		var isOnThis = !method.IsStatic && target is (null or ThisExpressionSyntax or BaseExpressionSyntax);
		var passesView = call.ArgumentList.Arguments.Any(argument => IsExistingView(argument.Expression));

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
		return (passesView || isOnThis || (target is not null && !method.IsStatic && IsExistingView(target)) || (method.IsStatic && symbols.IsDeclaredInThisProject(method.ContainingType)))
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
			return KeepsContextOfItsObject(call, method, search with { IncludesContentChanges = false })
				// The search reads the code of a lambda or a named method in `Invoke` too.
				&& (!IsInvoke(method) || (call.ArgumentList.Arguments is [ArgumentSyntax action] && semanticModel.GetSymbolInfo(action.Expression, cancellationToken).Symbol is IMethodSymbol));
		}

		return IsSafeCall(call, search)
			&& !call.ArgumentList.Arguments.Any(argument => NamesPropertyThatChangesTheTree(argument.Expression))
			&& MarkupMethodProperties.FindSetProperties(method, method.ReceiverType as INamedTypeSymbol ?? symbols.BindableObject, symbols).All(property => symbols.IsLayoutChildrenProperty(property) || IsHarmlessPropertyOfThis(property, search));
	}

	bool CouldAssignmentChangeContext(AssignmentExpressionSyntax assignment, ContextChangeSearch search)
	{
		if (KeepsViewInOtherObject(assignment) || (search.IsContentBuilt && GivesViewToOtherCode(assignment)))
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
				IEventSymbol @event => assignment.IsKind(SyntaxKind.AddAssignmentExpression) && CouldBeRaisedBeforePageIsBuilt(@event, search) && CouldHandlerChangeContext(assignment.Right, search),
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

	// In `presenter.Panel = companyLayout`, the presenter can change the context of companyLayout later.
	bool GivesViewToOtherCode(AssignmentExpressionSyntax assignment)
		=> !IsThisMember(assignment.Left)
			&& semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is (IPropertySymbol or IFieldSymbol) and { ContainingType: INamedTypeSymbol owner }
			&& !IsFrameworkAssembly(owner.ContainingAssembly)
			&& IsExistingView(assignment.Right)
			&& (!symbols.DerivesFrom(owner, symbols.Element) || CouldControlChangeContextOfItsView(owner));

	// A behavior often copies the context of its view, as in `BindingContext = associatedObject.BindingContext`. That changes only its own.
	bool SetsContextOfBehavior(AssignmentExpressionSyntax assignment)
		=> IsBindingContextWrite(assignment)
			&& IsThisMember(assignment.Left)
			&& symbols.DerivesFrom(semanticModel.GetEnclosingSymbol(assignment.SpanStart, cancellationToken)?.ContainingType, symbols.Behavior);

	bool IsRaisedWhilePageIsBuilt(IEventSymbol @event)
		=> eventsRaisedWhilePageIsBuilt.Contains(@event.Name) && symbols.IsControlsType(@event.ContainingType);

	bool IsRaisedAfterPageIsBuilt(IEventSymbol @event)
		=> eventsRaisedAfterPageIsBuilt.Contains(@event.Name) && symbols.IsControlsType(@event.ContainingType);

	/// <summary>Finds the event that a call such as <c>button.OnClicked(HandleClicked)</c> adds its handler to.</summary>
	IEventSymbol? FindHandledEvent(InvocationExpressionSyntax call)
		// Looking up every call in a long Content would be slow
		=> MarkupSymbols.IsNamedLikeEventMethod(call)
			&& semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
				? symbols.FindHandledEvent(method)
				: null;

	/// <summary>Whether a call such as <c>companies.OnSelectionChanged(ShowDetails)</c> adds a handler, of an event that counts, that could change a BindingContext.</summary>
	bool AddsHandlerThatCouldChangeContext(InvocationExpressionSyntax call, Func<IEventSymbol, bool> isRaised, ContextChangeSearch search)
		=> call.ArgumentList.Arguments.LastOrDefault() is ArgumentSyntax handler
			&& FindHandledEvent(call) is IEventSymbol @event
			&& isRaised(@event)
			&& CouldHandlerChangeContext(handler.Expression, search);

	bool CouldBeRaisedBeforePageIsBuilt(IEventSymbol @event, ContextChangeSearch search)
		=> search switch
		{
			{ IsContentBuilt: true } => !IsRaisedAfterPageIsBuilt(@event),
			// A binding in the Content can select an item, for example. That raises the event of the picker, not an event of the view model.
			{ IncludesHandlers: true } => !IsRaisedAfterPageIsBuilt(@event) && (symbols.IsControlsType(@event.ContainingType) || symbols.DerivesFrom(@event.ContainingType, symbols.Element)),
			_ => IsRaisedWhilePageIsBuilt(@event)
		};

	/// <summary>Whether this is the lambda in <c>button.Clicked += (_, _) => ...</c>, an argument of <c>OnClicked</c> or <c>TapGesture</c>, or a command or a method that is set for a click or a tap.</summary>
	bool IsHandlerThatRunsAfterPageIsBuilt(SyntaxNode node)
		=> node switch
		{
			AnonymousFunctionExpressionSyntax { Parent: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.AddAssignmentExpression } assignment } => semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IEventSymbol @event && IsRaisedAfterPageIsBuilt(@event),
			AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "Command" } or MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Command" } } assignment => IsCommandThatRunsAfterPageIsBuilt(semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol),
			ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Command" } } call } => SetsCommandThatRunsAfterPageIsBuilt(call),
			ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "TapGesture" } } call } => IsMarkupFluentCall(call),
			ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } => FindHandledEvent(call) is IEventSymbol @event && IsRaisedAfterPageIsBuilt(@event),
			ArgumentSyntax { Parent.Parent: BaseObjectCreationExpressionSyntax creation } => semanticModel.GetTypeInfo(creation, cancellationToken).Type is INamedTypeSymbol { Name: "ToolbarItem" } type && symbols.IsControlsType(type),
			_ => false
		};

	bool SetsCommandThatRunsAfterPageIsBuilt(InvocationExpressionSyntax call)
		=> semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
			&& symbols.IsMarkupFluentMethod(method)
			&& IsCommandThatRunsAfterPageIsBuilt(MarkupMethodProperties.FindSetProperties(method, method.ReceiverType as INamedTypeSymbol ?? symbols.BindableObject, symbols).FirstOrDefault());

	// Setting IsRefreshing runs the command of a RefreshView, and setting IsChecked that of a CheckBox
	bool IsCommandThatRunsAfterPageIsBuilt(ISymbol? command)
		=> command is IPropertySymbol { ContainingType: INamedTypeSymbol { Name: not ("RefreshView" or "CheckBox") } owner } && symbols.IsControlsType(owner);

	bool CouldHandlerChangeContext(ExpressionSyntax handler, ContextChangeSearch search)
		=> handler is AnonymousFunctionExpressionSyntax lambda
			? CouldChangeContext(lambda, search)
			// `handler.Invoke` runs a delegate, whose code can't be followed
			: semanticModel.GetSymbolInfo(handler, cancellationToken).Symbol is not IMethodSymbol { MethodKind: not MethodKind.DelegateInvoke } method || !(IsFrameworkAssembly(method.ContainingAssembly) || IsHarmlessAppMember(method, search));

	/// <summary>Whether the object initializer sets an extension property that could change the context, as in <c>new Border { ViewModel = company }</c>.</summary>
	bool CouldInitializerChangeContext(BaseObjectCreationExpressionSyntax creation)
		=> creation.Initializer is InitializerExpressionSyntax initializer
			&& initializer.Expressions.OfType<AssignmentExpressionSyntax>().Any(assignment => semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IPropertySymbol property
				&& IsExtensionProperty(property)
				&& !IsHarmlessAppMember(property, new ContextChangeSearch(IncludesContentChanges: false)));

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

		if (IsBehaviorThatCouldChangeContext(type, search)
			|| (search.IsContentBuilt && symbols.DerivesFrom(type, symbols.Element) && GetsExistingView(creation) && CouldControlChangeContextOfItsView(type)))
		{
			return true;
		}

		if (creation.ArgumentList is not ArgumentListSyntax argumentList || !argumentList.Arguments.Any(argument => IsExistingView(argument.Expression)))
		{
			return false;
		}

		return !symbols.DerivesFrom(type, symbols.Element)
			|| argumentList.Arguments.Any(static argument => argument.Expression is ThisExpressionSyntax)
			// The control can pass the view on to another control
			|| (search.IsContentBuilt && symbols.IsDeclaredInThisProject(type) && semanticModel.GetSymbolInfo(creation, cancellationToken).Symbol is IMethodSymbol constructor && !IsHarmlessAppMember(constructor, search));
	}

	// .NET MAUI gives a behavior the view it's added to.
	bool IsBehaviorThatCouldChangeContext(INamedTypeSymbol type, ContextChangeSearch search)
		=> symbols.DerivesFrom(type, symbols.Behavior)
			&& GetAppTypes(type).Any(behavior => !IsBehaviorOfMauiToolkit(behavior) && !IsHarmlessAppMember(behavior, search));

	// The behaviors of CommunityToolkit.Maui, and their properties, leave the context of the view alone.
	bool IsBehaviorOfMauiToolkit(INamedTypeSymbol type)
		=> type.ContainingAssembly.Name is "CommunityToolkit.Maui" && symbols.DerivesFrom(type, symbols.Behavior);

	// The propertyChanged callback of a view model locator's attached property gets the view and sets its BindingContext.
	bool NamesPropertyThatCouldChangeContext(SimpleNameSyntax name, ContextChangeSearch search)
		=> name.Identifier.ValueText.Contains("Property")
			&& semanticModel.GetSymbolInfo(name, cancellationToken).Symbol is (IFieldSymbol { Type.Name: "BindableProperty" or "BindablePropertyKey" } or IPropertySymbol { Type.Name: "BindableProperty" or "BindablePropertyKey" }) and ISymbol property
			&& (symbols.IsBindingContextProperty(property) || (!symbols.IsControlsType(property.ContainingType) && !IsBehaviorOfMauiToolkit(property.ContainingType) && !IsHarmlessAppMember(property, search)));

	// In `new AvatarView().Bind(AvatarView.TextProperty, ...)`, the property's callback gets only the new view. The check of the call covers BindingContextProperty and attached properties.
	bool NamesOwnPropertyOfNewView(SimpleNameSyntax name)
		=> name.Identifier.ValueText.Contains("Property")
			&& GetQualifiedName(name).Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call }
			&& IsMarkupFluentCall(call)
			&& FluentChain.FromCall(call).Root is BaseObjectCreationExpressionSyntax;

	/// <summary>Whether a method that this code hands over, as in <c>viewModel.Load(OnLoaded)</c>, could change a BindingContext.</summary>
	bool NamesCallbackThatCouldChangeContext(SimpleNameSyntax name, ContextChangeSearch search)
	{
		var callback = GetQualifiedName(name);

		// A call can run it at once. A command, or a control that gets it in a property, runs it later.
		return (callback.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax }
				|| (search.IncludesHandlers && callback.Parent is ArgumentSyntax or AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression }))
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
	readonly HashSet<ISymbol> followedMembers = new(SymbolEqualityComparer.Default);

	readonly HashSet<ISymbol> membersFollowedForContent = new(SymbolEqualityComparer.Default);
	/// <summary>Whether a method that runs later, such as the one in <c>new Command(ShowCompany)</c> or an event handler, could run before the page is built.</summary>
	public bool IncludesHandlers { get; init; }

	/// <summary>Whether the views whose context is checked exist already, so that a control or an object that gets one could change its context.</summary>
	public bool IsContentBuilt { get; init; }

	/// <summary>Whether another title view counts, because it takes away the one that was checked.</summary>
	public bool IncludesTitleViewChanges { get; init; }

	/// <summary>False when this search follows the member already. A view that builds another view of its own type, such as a folder with subfolders, is followed once.</summary>
	public bool TryFollow(ISymbol member) => (IncludesContentChanges ? membersFollowedForContent : followedMembers).Add(member);
}