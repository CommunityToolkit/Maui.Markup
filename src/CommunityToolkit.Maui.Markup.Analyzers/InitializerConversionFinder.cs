using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds the Markup methods that can set the members of an object initializer. The analyzer and its code fix share it, so the fix changes exactly what the analyzer reports.</summary>
sealed class InitializerConversionFinder(SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
{
	const string childrenPropertyName = "Children";

	// Only the overload matters, and binding the whole template again is slow
	static readonly ExpressionSyntax standInCreateContent = SyntaxFactory.ParseExpression("() => default(object)");

	readonly GridDefinitionsReader gridDefinitionsReader = new(semanticModel, symbols, cancellationToken);

	public bool TryFind(BaseObjectCreationExpressionSyntax creation, [NotNullWhen(true)] out InitializerConversion? conversion)
	{
		conversion = null;

		if (creation.Initializer is not { Expressions.Count: > 0 } initializer
			|| HasDirective(creation, initializer)
			|| semanticModel.GetTypeInfo(creation, cancellationToken).Type is not INamedTypeSymbol createdType
			|| !symbols.DerivesFrom(createdType, symbols.BindableObject)
			|| (symbols.DerivesFrom(createdType, symbols.FormattedString) && IsReplacedByItsOwnersFix(creation)))
		{
			return false;
		}

		if (initializer.IsKind(SyntaxKind.CollectionInitializerExpression))
		{
			if (!TryGetChildrenAddedTo(createdType, initializer, out var children) || !HasElementsMethod(createdType, children, [.. initializer.Expressions]))
			{
				return false;
			}

			conversion = new(creation, createdType, 0, [new(childrenPropertyName, MarkupCallArgument.Elements)]);
			return true;
		}

		var members = initializer.Expressions;
		var calls = new Stack<MarkupCall>();
		while (calls.Count < members.Count && TryGetCall(members[members.Count - calls.Count - 1], createdType, out var call))
		{
			calls.Push(call);
		}

		// Moving a member past one that stays would change the order in which the properties are set, and some properties depend on it.
		var keptMemberCount = members.Count - calls.Count;
		if (calls.Count is 0 || members.Take(keptMemberCount).Any(member => TryGetCall(member, createdType, out _)))
		{
			return false;
		}

		// Half an initializer is worth it only when the views, or the items of a Shell, inside move out of it. The Content of a RadioButton is often only text.
		if (keptMemberCount > 0 && !members.Skip(keptMemberCount).Any(HoldsViews))
		{
			return false;
		}

		conversion = new(creation, createdType, keptMemberCount, [.. calls]);
		return true;
	}

	// An app's `Box<T>` also has `TextStart<TAssignable, T>`, which `new Box<int>().TextStart()` can't call: nothing tells the compiler what T is.
	static bool HasAllTypeArguments(IMethodSymbol method) => method.TypeArguments.All(static argument => argument is not ITypeParameterSymbol);

	static bool IsEventOrDelegate(ISymbol member)
		=> member is IEventSymbol or IPropertySymbol { Type.TypeKind: TypeKind.Delegate } or IFieldSymbol { Type.TypeKind: TypeKind.Delegate };

	static bool IsObsolete(IMethodSymbol method) => method.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "ObsoleteAttribute");

	// The generated methods take a double for a float property, so that `0.5` compiles.
	static bool IsWiderNumber(ITypeSymbol parameterType, ITypeSymbol propertyType)
		=> (parameterType.SpecialType, propertyType.SpecialType) is (SpecialType.System_Double, SpecialType.System_Single);

	// Markup's Invoke runs its action at once. Other lambdas, such as event handlers and templates, run after the view is built.
	static bool IsActionOfInvoke(SyntaxNode lambda)
		=> lambda.Parent?.Parent?.Parent is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Invoke" } };

	/// <summary>Gets the object whose property is read, or null when the property is written or belongs to the class itself.</summary>
	static ExpressionSyntax? GetObjectReadBy(SimpleNameSyntax propertyName) => propertyName.Parent switch
	{
		MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax } => null,
		MemberAccessExpressionSyntax { Parent: AssignmentExpressionSyntax assignment } access when assignment.Left == access => null,
		MemberAccessExpressionSyntax access when access.Name == propertyName => access.Expression,
		MemberBindingExpressionSyntax binding => binding.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression,
		_ => null
	};

	// In an app for several platforms, each project changes only the code that its `#if` includes, and Fix All can't merge two versions of the same lines.
	// The calls after the initializer count too, because they move with it.
	static bool HasDirective(BaseObjectCreationExpressionSyntax creation, InitializerExpressionSyntax initializer)
	{
		var chain = FluentChain.FromRoot(creation);

		return initializer.ContainsDirectives
			|| chain.Calls.Any(static call => call.ArgumentList.ContainsDirectives || ((MemberAccessExpressionSyntax)call.Expression).OperatorToken.ContainsDirectives)
			|| FluentChain.IsContinuedByCallOfAnotherPlatform(chain.Outermost);
	}

	static bool IsSameType(ITypeSymbol first, ITypeSymbol? second) => SymbolEqualityComparer.Default.Equals(first, second);

	bool HoldsViews(ExpressionSyntax member)
	{
		if (member is not AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: string name } property, Right: ExpressionSyntax value })
		{
			return false;
		}

		// Not the Items of a Picker, which are text
		if (name is "Items")
		{
			return semanticModel.GetSymbolInfo(property, cancellationToken).Symbol is IPropertySymbol { ContainingType.Name: "Shell" or "ShellItem" or "ShellSection" } items && symbols.IsControlsType(items.ContainingType);
		}

		var valueType = semanticModel.GetTypeInfo(value, cancellationToken);
		return name is childrenPropertyName
			|| (name is "Content" && symbols.DerivesFrom(valueType.Type ?? valueType.ConvertedType, symbols.Element));
	}

	// The Label's own fix passes the spans to FormattedText(), which couldn't take a FormattedString that a fix had converted first
	bool IsReplacedByItsOwnersFix(BaseObjectCreationExpressionSyntax creation)
		=> creation.Parent is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax { Parent: BaseObjectCreationExpressionSyntax owner } members } member
			&& TryFind(owner, out var conversion)
			&& members.Expressions.IndexOf(member) - conversion.KeptMemberCount is >= 0 and var callIndex
			&& conversion.Calls[callIndex].Argument is MarkupCallArgument.Elements;

	bool TryGetCall(ExpressionSyntax member, INamedTypeSymbol createdType, out MarkupCall call)
	{
		call = default;
		if (member is not AssignmentExpressionSyntax { Left: IdentifierNameSyntax propertyName, Right: ExpressionSyntax value }
			|| semanticModel.GetSymbolInfo(propertyName, cancellationToken).Symbol is not IPropertySymbol { IsRequired: false } property)
		{
			return false;
		}

		// This runs before the rules for lists and new collections, which would move RowDefinition objects to a method that takes lengths.
		if (symbols.IsGridDefinitions(property) && TryGetDefinitionsCall(createdType, property, value, out call))
		{
			return true;
		}

		if (value is InitializerExpressionSyntax collection)
		{
			call = new(propertyName.Identifier.Text, MarkupCallArgument.Elements);

			// The method for a property with a setter may replace the collection instead of adding to it.
			return property.SetMethod is null
				&& collection.IsKind(SyntaxKind.CollectionInitializerExpression)
				&& HasElementsMethod(createdType, property, [.. collection.Expressions]);
		}

		if (property.SetMethod is not { IsInitOnly: false })
		{
			return false;
		}

		if (GetConstantMethodName(property, value) is string constantMethodName
			&& FindMarkupMethods(createdType, constantMethodName, value.SpanStart).FindAll(HasAllTypeArguments) is [{ Parameters.IsEmpty: true } constantMethod]
			&& IsSameType(constantMethod.ReturnType, createdType)
			&& SetsOnly(constantMethod, createdType, property))
		{
			call = new(constantMethodName, MarkupCallArgument.None);
			return true;
		}

		// Markup's params method for a property with a setter assigns a new collection, as the assignment does.
		if (CollectionElements.TryGet(value, out var elements)
			&& CreatesPropertyType(value, property.Type)
			&& HasElementsMethod(createdType, property, elements.Expressions))
		{
			call = new(propertyName.Identifier.Text, MarkupCallArgument.Elements);
			return true;
		}

		// The method makes a template of the lambda.
		if (value is BaseObjectCreationExpressionSyntax { Initializer: null, ArgumentList.Arguments: [{ Expression: AnonymousFunctionExpressionSyntax } createContent] }
			&& symbols.IsDataTemplateOrControlTemplate(semanticModel.GetTypeInfo(value, cancellationToken).Type)
			&& FindMarkupMethods(createdType, property.Name, value.SpanStart).Count > 0
			&& BindCall(createdType, property.Name, value.SpanStart, [createContent.WithExpression(standInCreateContent)]) is { Parameters: [{ Type.TypeKind: TypeKind.Delegate }] } templateMethod
			&& IsSameType(templateMethod.ReturnType, createdType)
			&& SetsOnly(templateMethod, createdType, property))
		{
			call = new(property.Name, MarkupCallArgument.OwnArguments);
			return true;
		}

		// The name as written keeps the @ of a property whose name is a keyword.
		var renamedMethodName = symbols.FindRenamedSetter(property.Name);
		call = new(renamedMethodName ?? propertyName.Identifier.Text, MarkupCallArgument.Value);
		return HasValueMethod(createdType, property, renamedMethodName ?? property.Name, value)
			// .NET MAUI accepts this style in the initializer, and in the method it is an MCTM017 error
			&& !(property.Name is "Style" && new StyleForAnotherControlFinder(semanticModel, symbols, cancellationToken).Find(value, createdType) is not null);
	}

	bool TryGetDefinitionsCall(INamedTypeSymbol createdType, IPropertySymbol property, ExpressionSyntax value, out MarkupCall call)
	{
		call = default;

		// `= { ... }` adds to the rows that the object has already, and only MAUI's own Grid is known to start without any.
		if (!symbols.CanCallParamsSpan
			|| (value is InitializerExpressionSyntax && !IsSameType(createdType, symbols.Grid))
			|| FindMarkupMethods(createdType, property.Name, value.SpanStart).Count is 0)
		{
			return false;
		}

		if (gridDefinitionsReader.TryGetDefineCall(value, out var defineCall, out var defineMethod))
		{
			call = new(property.Name, MarkupCallArgument.OwnArguments);
			return SetsDefinitionsFrom(defineCall.ArgumentList.Arguments, defineMethod.Parameters[0].Type);
		}

		if (gridDefinitionsReader.TryGetLengths(value, out var lengths))
		{
			call = new(property.Name, MarkupCallArgument.Lengths, lengths);
			return SetsDefinitionsFrom(lengths.Select(SyntaxFactory.Argument), symbols.GridLengths);
		}

		return false;

		bool SetsDefinitionsFrom(IEnumerable<ArgumentSyntax> arguments, ITypeSymbol? parameterType)
			=> BindCall(createdType, property.Name, value.SpanStart, arguments) is { Parameters: [{ IsParams: true } parameter] } method
				&& IsSameType(parameter.Type, parameterType)
				&& IsSameType(method.ReturnType, createdType)
				&& SetsOnly(method, createdType, property);
	}

	// Markup has methods for these values, and most of these properties have no method of their own.
	string? GetConstantMethodName(IPropertySymbol property, ExpressionSyntax value)
	{
		if (property.Name is not ("HorizontalOptions" or "VerticalOptions" or "HorizontalTextAlignment" or "VerticalTextAlignment" or "FontAttributes" or "TextTransform")
			|| semanticModel.GetSymbolInfo(value, cancellationToken).Symbol is not IFieldSymbol { IsStatic: true } constant
			|| !IsSameType(constant.ContainingType, property.Type))
		{
			return null;
		}

		return (property.Name, constant.Name) switch
		{
			("HorizontalOptions", "Start") => "Start",
			("HorizontalOptions", "Center") => "CenterHorizontal",
			("HorizontalOptions", "End") => "End",
			("HorizontalOptions", "Fill") => "FillHorizontal",
			("VerticalOptions", "Start") => "Top",
			("VerticalOptions", "Center") => "CenterVertical",
			("VerticalOptions", "End") => "Bottom",
			("VerticalOptions", "Fill") => "FillVertical",
			("HorizontalTextAlignment", "Start") => "TextStart",
			("HorizontalTextAlignment", "Center") => "TextCenterHorizontal",
			("HorizontalTextAlignment", "End") => "TextEnd",
			("HorizontalTextAlignment", "Justify") => "TextJustify",
			("VerticalTextAlignment", "Start") => "TextTop",
			("VerticalTextAlignment", "Center") => "TextCenterVertical",
			("VerticalTextAlignment", "End") => "TextBottom",
			("FontAttributes", "Bold") => "Bold",
			("FontAttributes", "Italic") => "Italic",
			("TextTransform", "Uppercase") => "Uppercase",
			("TextTransform", "Lowercase") => "Lowercase",
			_ => null
		};
	}

	bool HasValueMethod(INamedTypeSymbol createdType, IPropertySymbol property, string methodName, ExpressionSyntax value)
	{
		var setters = FindMarkupMethods(createdType, methodName, value.SpanStart).FindAll(static method => method.Parameters.Length is 1);
		var setter = setters.Count > 1 ? BindCall(createdType, methodName, value.SpanStart, [SyntaxFactory.Argument(value.WithoutTrivia())]) : setters.FirstOrDefault();

		return setter is { Parameters: [IParameterSymbol parameter] }
			&& IsSameType(setter.ReturnType, createdType)
			&& SetsOnly(setter, createdType, property)
			&& AcceptsValue(parameter, property, value);
	}

	/// <summary>Whether calling the method on the created object does what assigning the property does: it sets this property, and no other.</summary>
	bool SetsOnly(IMethodSymbol method, INamedTypeSymbol createdType, IPropertySymbol property)
		=> MarkupMethodProperties.FindSetProperties(method, createdType, symbols) is [IPropertySymbol setProperty]
			&& SymbolEqualityComparer.Default.Equals(setProperty, property.OriginalDefinition);

	/// <summary>Gets the methods a call can bind to, or none when the call could use something of the app: its own method, event or delegate with that name.</summary>
	List<IMethodSymbol> FindMarkupMethods(INamedTypeSymbol createdType, string methodName, int position)
	{
		var members = semanticModel.LookupSymbols(position, createdType, methodName, includeReducedExtensionMethods: true);
		// Code in a namespace inside Markup's, such as the Sample's, finds each extension method twice when it also has the using directive.
		var methods = members
			.OfType<IMethodSymbol>()
			.Distinct<IMethodSymbol>(SymbolEqualityComparer.Default)
			.ToList();
		return !members.Any(IsEventOrDelegate) && methods.TrueForAll(method => symbols.IsMarkupFluentMethod(method) && !IsObsolete(method)) ? methods : [];
	}

	// An app chooses another type, such as ObservableCollection for an IList, for a reason.
	bool CreatesPropertyType(ExpressionSyntax value, ITypeSymbol propertyType)
	{
		if (value is CollectionExpressionSyntax)
		{
			return true;
		}

		if (semanticModel.GetTypeInfo(value, cancellationToken).Type is not ITypeSymbol createdType)
		{
			return false;
		}

		// FormattedString isn't a collection: its elements are the ones of its Spans.
		if (value is BaseObjectCreationExpressionSyntax { Initializer.RawKind: (int)SyntaxKind.ObjectInitializerExpression }
			&& !IsSameType(createdType, symbols.FormattedString))
		{
			return false;
		}

		return IsSameType(createdType, propertyType)
			|| (propertyType.TypeKind is TypeKind.Interface
				&& (createdType is IArrayTypeSymbol || IsSameType(createdType.OriginalDefinition, symbols.GenericList)));
	}

	// With several overloads, only the compiler can tell which one takes the values.
	IMethodSymbol? BindCall(INamedTypeSymbol createdType, string methodName, int position, IEnumerable<ArgumentSyntax> arguments)
	{
		var receiver = SyntaxFactory.ParseExpression($"default({createdType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})");
		var call = SyntaxFactory.InvocationExpression(
			SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, receiver, SyntaxFactory.IdentifierName(methodName)),
			SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(arguments)));

		return semanticModel.GetSpeculativeSymbolInfo(position, call, SpeculativeBindingOption.BindAsExpression).Symbol as IMethodSymbol;
	}

	bool AcceptsValue(IParameterSymbol parameter, IPropertySymbol property, ExpressionSyntax value)
		=> (IsSameType(parameter.Type, property.Type) || IsWiderNumber(parameter.Type, property.Type) || symbols.IsMarkupStyle(parameter.Type) || IsAlready(parameter.Type, value))
			&& AcceptsNullability(parameter.Type, value);

	// ShellContent's Content is an object, and its method takes a Page. A conversion that makes a new object isn't enough: the property would get another value.
	bool IsAlready(ITypeSymbol parameterType, ExpressionSyntax value)
		=> semanticModel.GetTypeInfo(value, cancellationToken).Type is ITypeSymbol valueType
			&& semanticModel.Compilation.ClassifyConversion(valueType, parameterType) is { IsImplicit: true, IsReference: true } or { IsIdentity: true };

	bool AcceptsNullability(ITypeSymbol parameterType, ExpressionSyntax value)
	{
		var valueInfo = semanticModel.GetTypeInfo(value, cancellationToken);
		return valueInfo.Type is not (IDynamicTypeSymbol or IErrorTypeSymbol)
			&& (parameterType.NullableAnnotation is not NullableAnnotation.NotAnnotated
				|| (valueInfo.Nullability.FlowState is not NullableFlowState.MaybeNull && !NullArgumentFinder.HasNull(value, semanticModel, cancellationToken)));
	}

	bool TryGetChildrenAddedTo(INamedTypeSymbol createdType, InitializerExpressionSyntax elements, [NotNullWhen(true)] out IPropertySymbol? children)
	{
		children = symbols.Layout?.GetMembers(childrenPropertyName).OfType<IPropertySymbol>().FirstOrDefault();
		return children is not null
			&& symbols.DerivesFrom(createdType, symbols.Layout)
			&& elements.Expressions.All(element => semanticModel.GetCollectionInitializerSymbolInfo(element, cancellationToken).Symbol is IMethodSymbol addMethod
				&& SymbolEqualityComparer.Default.Equals(addMethod.ContainingType, symbols.Layout));
	}

	bool HasElementsMethod(INamedTypeSymbol createdType, IPropertySymbol property, IReadOnlyList<ExpressionSyntax> elements)
	{
		if (!symbols.CanCallParamsSpan || elements.Count is 0)
		{
			return false;
		}

		var methods = FindMarkupMethods(createdType, property.Name, elements[0].SpanStart);
		if (methods.FindAll(static method => method.Parameters is [{ IsParams: true }]) is not [{ Parameters: [{ Type: INamedTypeSymbol { TypeArguments: [ITypeSymbol elementType] } }] } method]
			|| (methods.Count > 1 && !SymbolEqualityComparer.Default.Equals(BindCall(createdType, property.Name, elements[0].SpanStart, elements.Select(static element => SyntaxFactory.Argument(element.WithoutTrivia()))), method)))
		{
			return false;
		}

		return IsSameType(method.ReturnType, createdType)
			&& SetsOnly(method, createdType, property)
			&& elements.All(element => IsAddedAs(element, elementType))
			&& !ReadsWhatTheParentSets(elements);

		bool IsAddedAs(ExpressionSyntax element, ITypeSymbol elementType)
			=> IsAddedByInstanceAdd(element, elementType)
				&& semanticModel.ClassifyConversion(element, elementType).IsImplicit
				&& AcceptsNullability(elementType, element);

		// The app's own Add extension, or one that takes another type, would do something other than the params method.
		bool IsAddedByInstanceAdd(ExpressionSyntax element, ITypeSymbol elementType)
			=> element.Parent?.IsKind(SyntaxKind.CollectionInitializerExpression) is not true
				|| (semanticModel.GetCollectionInitializerSymbolInfo(element, cancellationToken).Symbol is IMethodSymbol { IsExtensionMethod: false, Parameters: [IParameterSymbol addedParameter] }
					&& IsSameType(addedParameter.Type, elementType));
	}

	// An initializer adds each element before it creates the next one, and a method gets them all at once: a later element would read these from an earlier one that has no parent yet.
	bool ReadsWhatTheParentSets(IReadOnlyList<ExpressionSyntax> elements)
		=> elements.SelectMany(static element => element.DescendantNodesAndSelf(static node => node is not AnonymousFunctionExpressionSyntax || IsActionOfInvoke(node)))
			.OfType<SimpleNameSyntax>()
			.Any(name => name.Identifier.ValueText is "BindingContext" or "IsEnabled" or "InputTransparent" or "Parent"
				&& GetObjectReadBy(name) is ExpressionSyntax readObject
				&& semanticModel.GetSymbolInfo(readObject, cancellationToken).Symbol is not IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } }
				&& semanticModel.GetSymbolInfo(name, cancellationToken).Symbol is IPropertySymbol property
				&& symbols.IsControlsType(property.ContainingType));
}