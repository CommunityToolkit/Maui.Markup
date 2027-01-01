using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

sealed class MarkupSymbols
{
	const string eventMethodPrefix = "On";
	const string markupNamespace = "CommunityToolkit.Maui.Markup";
	const string controlsNamespace = "Microsoft.Maui.Controls";

	readonly Lazy<ImmutableHashSet<string>> registeredFieldNames;
	readonly Lazy<ImmutableDictionary<string, string>> renamedSetters;

	MarkupSymbols(Compilation compilation, INamedTypeSymbol typedBindingExtensions, INamedTypeSymbol bindableObject)
	{
		Compilation = compilation;
		TypedBindingExtensions = typedBindingExtensions;
		BindableObject = bindableObject;
		MarkupAssembly = typedBindingExtensions.ContainingAssembly;
		ControlsAssembly = bindableObject.ContainingAssembly;

		TypedGesturesExtensions = GetType($"{markupNamespace}.TypedGesturesExtensions");
		ItemsViewExtensions = GetType($"{markupNamespace}.ItemsViewExtensions");
		BindableLayoutExtensions = GetType($"{markupNamespace}.BindableLayoutExtensions");
		ObjectExtensions = GetType($"{markupNamespace}.ObjectExtensions");
		MenuElementExtensions = GetType($"{markupNamespace}.MenuElementExtensions");

		BindingContextProperty = bindableObject.GetMembers("BindingContextProperty").OfType<IFieldSymbol>().FirstOrDefault();
		BindingContext = bindableObject.GetMembers("BindingContext").OfType<IPropertySymbol>().FirstOrDefault();

		Element = GetType($"{controlsNamespace}.Element");
		VisualElement = GetType($"{controlsNamespace}.VisualElement");
		ViewInterface = GetType("Microsoft.Maui.IView");
		Behavior = GetType($"{controlsNamespace}.Behavior");
		Setter = GetType($"{controlsNamespace}.Setter");
		ContentPage = GetType($"{controlsNamespace}.ContentPage");
		ContentView = GetType($"{controlsNamespace}.ContentView");
		ScrollView = GetType($"{controlsNamespace}.ScrollView");
		Border = GetType($"{controlsNamespace}.Border");
		ViewCell = GetType($"{controlsNamespace}.ViewCell");
		Layout = GetType($"{controlsNamespace}.Layout");
		ItemsView = GetType($"{controlsNamespace}.ItemsView");
		GenericItemsView = GetType($"{controlsNamespace}.ItemsView`1");
		BindableLayout = GetType($"{controlsNamespace}.BindableLayout");
		DataTemplate = GetType($"{controlsNamespace}.DataTemplate");
		DataTemplateSelector = GetType($"{controlsNamespace}.DataTemplateSelector");
		ControlTemplate = GetType($"{controlsNamespace}.ControlTemplate");
		FormattedString = GetType($"{controlsNamespace}.FormattedString");

		Grid = GetType($"{controlsNamespace}.Grid");
		RowDefinition = GetType($"{controlsNamespace}.RowDefinition");
		ColumnDefinition = GetType($"{controlsNamespace}.ColumnDefinition");
		GridLength = GetType("Microsoft.Maui.GridLength");
		GridRowsColumns = GetType($"{markupNamespace}.GridRowsColumns");
		GridLengths = GridLength is null ? null : GetType("System.ReadOnlySpan`1")?.Construct(GridLength);

		MarkupStyle = GetType($"{markupNamespace}.Style`1");
		TemplateOfContentType = GetType($"{markupNamespace}.DataTemplate`1");
		TemplateSelector = GetType($"{markupNamespace}.TemplateSelector`1");
		FuncDataTemplateSelector = GetType($"{markupNamespace}.FuncDataTemplateSelector`1");
		CanCallParamsSpan = compilation is CSharpCompilation { LanguageVersion: >= LanguageVersion.CSharp13 };

		GenericEnumerable = compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T);
		Enumerable = compilation.GetSpecialType(SpecialType.System_Collections_IEnumerable);
		GenericList = compilation.GetTypeByMetadataName("System.Collections.Generic.List`1");
		LinqEnumerable = compilation.GetTypeByMetadataName("System.Linq.Enumerable");

		MenuElement = GetType("Microsoft.Maui.IMenuElement");
		MenuFlyoutItemInterface = GetType("Microsoft.Maui.IMenuFlyoutItem");
		MenuFlyoutItem = GetType($"{controlsNamespace}.MenuFlyoutItem");
		MenuItem = GetType($"{controlsNamespace}.MenuItem");

		registeredFieldNames = new(() => FindRegisteredFieldNames(compilation));
		renamedSetters = new(FindRenamedSetters);
	}

	public Compilation Compilation { get; }
	public IAssemblySymbol MarkupAssembly { get; }
	public IAssemblySymbol ControlsAssembly { get; }
	public INamedTypeSymbol TypedBindingExtensions { get; }
	public INamedTypeSymbol? TypedGesturesExtensions { get; }
	public INamedTypeSymbol? ItemsViewExtensions { get; }
	public INamedTypeSymbol? BindableLayoutExtensions { get; }
	public INamedTypeSymbol? ObjectExtensions { get; }
	public INamedTypeSymbol? MenuElementExtensions { get; }
	public INamedTypeSymbol BindableObject { get; }
	public IFieldSymbol? BindingContextProperty { get; }
	public IPropertySymbol? BindingContext { get; }
	public INamedTypeSymbol? Element { get; }
	public INamedTypeSymbol? VisualElement { get; }
	public INamedTypeSymbol? ViewInterface { get; }
	public INamedTypeSymbol? Behavior { get; }
	public INamedTypeSymbol? Setter { get; }
	public INamedTypeSymbol? ContentPage { get; }
	public INamedTypeSymbol? ContentView { get; }
	public INamedTypeSymbol? ScrollView { get; }
	public INamedTypeSymbol? Border { get; }
	public INamedTypeSymbol? ViewCell { get; }
	public INamedTypeSymbol? Layout { get; }
	public INamedTypeSymbol? ItemsView { get; }
	public INamedTypeSymbol? GenericItemsView { get; }
	public INamedTypeSymbol? BindableLayout { get; }
	public INamedTypeSymbol? DataTemplate { get; }
	public INamedTypeSymbol? DataTemplateSelector { get; }
	public INamedTypeSymbol? ControlTemplate { get; }
	public INamedTypeSymbol? FormattedString { get; }
	public INamedTypeSymbol? Grid { get; }
	public INamedTypeSymbol? RowDefinition { get; }
	public INamedTypeSymbol? ColumnDefinition { get; }
	public INamedTypeSymbol? GridLength { get; }
	public INamedTypeSymbol? GridRowsColumns { get; }
	public INamedTypeSymbol? GridLengths { get; }
	public INamedTypeSymbol? MarkupStyle { get; }
	public INamedTypeSymbol? TemplateOfContentType { get; }
	public INamedTypeSymbol? TemplateSelector { get; }
	public INamedTypeSymbol? FuncDataTemplateSelector { get; }
	public bool CanCallParamsSpan { get; }
	public INamedTypeSymbol GenericEnumerable { get; }
	public INamedTypeSymbol Enumerable { get; }
	public INamedTypeSymbol? GenericList { get; }
	public INamedTypeSymbol? LinqEnumerable { get; }
	public INamedTypeSymbol? MenuElement { get; }
	public INamedTypeSymbol? MenuFlyoutItemInterface { get; }
	public INamedTypeSymbol? MenuFlyoutItem { get; }
	public INamedTypeSymbol? MenuItem { get; }

	public static bool TryCreate(Compilation compilation, [NotNullWhen(true)] out MarkupSymbols? symbols)
	{
		var typedBindingExtensions = compilation.GetTypeByMetadataName($"{markupNamespace}.TypedBindingExtensions");
		var bindableObject = compilation.GetTypeByMetadataName($"{controlsNamespace}.BindableObject");

		symbols = typedBindingExtensions is null || bindableObject is null
			? null
			: new MarkupSymbols(compilation, typedBindingExtensions, bindableObject);

		return symbols is not null;
	}

	public static string GetDisplayName(ITypeSymbol? type)
		=> type?.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? string.Empty;

	// An app and the API it calls often both have a Story, and "'Story' can never be 'Story'" would not say which one to change.
	public static (string First, string Second) GetDistinctDisplayNames(ITypeSymbol first, ITypeSymbol second)
	{
		var (firstName, secondName) = (GetDisplayName(first), GetDisplayName(second));

		return string.Equals(firstName, secondName, StringComparison.Ordinal)
			? (GetQualifiedDisplayName(first), GetQualifiedDisplayName(second))
			: (firstName, secondName);
	}

	/// <summary>Whether a call can be one to a Markup method such as OnClicked. It skips most calls before any semantic work.</summary>
	public static bool IsNamedLikeEventMethod(InvocationExpressionSyntax call) => GetMethodName(call)?.StartsWith(eventMethodPrefix, StringComparison.Ordinal) is true;

	/// <summary>Gets the name of the called method from the code alone, so that an analyzer can skip most calls before any semantic work.</summary>
	public static string? GetMethodName(InvocationExpressionSyntax call)
		=> (call.Expression switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
			MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
			ExpressionSyntax expression => expression as SimpleNameSyntax
		})?.Identifier.ValueText;

	// MAUI 11.0.20 defaults every other OneWayToSource property through CreateReadOnly, which has no public setter, so a binding that Markup creates always sets a property with one.
	public bool IsControlsPropertyThatNeverDefaultsToOneWayToSource(IFieldSymbol field)
	{
		var propertyName = field.Name.Substring(0, field.Name.Length - "Property".Length);
		var declaringTypeName = field.ContainingType.Name;

		if ((string.Equals(propertyName, "SelectedItem", StringComparison.Ordinal) && declaringTypeName is "ListView" or "SearchHandler")
			|| (string.Equals(propertyName, "State", StringComparison.Ordinal) && string.Equals(declaringTypeName, "LongPressGestureRecognizer", StringComparison.Ordinal)))
		{
			return false;
		}

		for (var type = field.ContainingType; type is not null; type = type.BaseType)
		{
			if (type.GetMembers(propertyName).OfType<IPropertySymbol>().Any(static property => property.SetMethod is { DeclaredAccessibility: Accessibility.Public }))
			{
				return true;
			}
		}

		return false;
	}

	public bool IsTypedBindingExtensionsType(INamedTypeSymbol type)
		=> SymbolEqualityComparer.Default.Equals(type, TypedBindingExtensions)
			|| SymbolEqualityComparer.Default.Equals(type, TypedGesturesExtensions);

	public bool IsBindingContextProperty(ISymbol? symbol)
		=> symbol is not null && SymbolEqualityComparer.Default.Equals(symbol.OriginalDefinition, BindingContextProperty);

	public bool IsBindingContext(ISymbol? symbol)
		=> symbol is IPropertySymbol property && SymbolEqualityComparer.Default.Equals(GetOverriddenRoot(property), BindingContext);

	public bool IsMarkupStyle(ITypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, MarkupStyle);

	/// <summary>Whether this is Markup's <c>DataTemplate&lt;TTemplateContent&gt;</c>.</summary>
	public bool IsTemplateOfContentType(ITypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, TemplateOfContentType);

	public bool IsDataTemplateOrControlTemplate(ITypeSymbol? type)
		=> type is not null && (SymbolEqualityComparer.Default.Equals(type, DataTemplate) || SymbolEqualityComparer.Default.Equals(type, ControlTemplate));

	/// <summary>Whether this is Markup's <c>TemplateSelector&lt;TItem&gt;</c>.</summary>
	public bool IsTemplateSelector(ITypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, TemplateSelector);

	public INamedTypeSymbol? FindControlsType(string name) => GetType($"{controlsNamespace}.{name}");

	public bool IsDeclaredInThisProject(ITypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, Compilation.Assembly);

	public bool IsControlsType(ITypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, ControlsAssembly);

	// A method that returns another object ends the chain: the chain's BindingContext is no longer that of the receiver.
	// The text-alignment generator emits its fluent methods into the app's own assembly, in Markup's namespaces.
	public bool IsMarkupFluentMethod(IMethodSymbol method)
		=> method.ContainingType is INamedTypeSymbol containingType
			&& ReturnsItsReceiver(method)
			&& containingType.IsStatic
			&& IsInMarkupNamespace(containingType.ContainingNamespace)
			&& (SymbolEqualityComparer.Default.Equals(containingType.ContainingAssembly, MarkupAssembly)
				|| containingType.Name.StartsWith("TextAlignmentExtensions_", StringComparison.Ordinal)
				|| IsGeneratedForApp(method));

	// [GenerateMarkupExtensions] adds a method for each property of an opted-in control to the app's own assembly
	public bool IsGeneratedForApp(IMethodSymbol method)
		=> !SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, MarkupAssembly)
			&& method.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "GeneratedCodeAttribute"
				&& attribute.ConstructorArguments is [{ Value: "CommunityToolkit.Maui.Markup.SourceGenerators" }, ..]);

	/// <summary>Finds the event that a Markup method such as OnClicked adds its handler to.</summary>
	public IEventSymbol? FindHandledEvent(IMethodSymbol method)
	{
		if (!method.Name.StartsWith(eventMethodPrefix, StringComparison.Ordinal) || !method.IsExtensionMethod || !IsMarkupFluentMethod(method))
		{
			return null;
		}

		var controlType = (method.ReducedFrom ?? method).OriginalDefinition.Parameters[0].Type;
		var eventOwner = controlType is ITypeParameterSymbol typeParameter ? typeParameter.ConstraintTypes.FirstOrDefault() : controlType;

		return eventOwner?.GetMembers(method.Name.Substring(eventMethodPrefix.Length)).OfType<IEventSymbol>().FirstOrDefault();
	}

	/// <summary>Finds the property that Markup's setters for an interface, such as TextColor, look up in MarkupPropertyRegistry for a control outside MAUI.</summary>
	public IPropertySymbol? FindRegisteredProperty(INamedTypeSymbol controlType, string propertyName)
	{
		for (var type = controlType; type is not null && !IsControlsType(type); type = type.BaseType)
		{
			if (type.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault() is IPropertySymbol property
				&& registeredFieldNames.Value.Contains($"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{propertyName}Property"))
			{
				return property.OriginalDefinition;
			}
		}

		return null;
	}

	/// <summary>Finds the Markup method that sets a property under another name, such as Height for HeightRequest.</summary>
	public string? FindRenamedSetter(string propertyName) => renamedSetters.Value.TryGetValue(propertyName, out var methodName) ? methodName : null;

	public bool IsMarkupMethod(IMethodSymbol method, INamedTypeSymbol? containingType, string name)
		=> containingType is not null
			&& SymbolEqualityComparer.Default.Equals(method.ContainingType, containingType)
			&& string.Equals(method.Name, name, StringComparison.Ordinal);

	public bool DerivesFrom(ITypeSymbol? type, INamedTypeSymbol? baseType)
	{
		if (baseType is null)
		{
			return false;
		}

		for (var current = type; current is not null; current = current.BaseType)
		{
			if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType))
			{
				return true;
			}
		}

		return false;
	}

	public bool IsChildContentProperty(IPropertySymbol property)
		=> property.Name switch
		{
			"Content" => IsDeclaredBy(property, ContentPage) || IsDeclaredBy(property, ContentView) || IsDeclaredBy(property, ScrollView) || IsDeclaredBy(property, Border),
			"View" => IsDeclaredBy(property, ViewCell),
			_ => false
		};

	public bool IsLayoutChildrenProperty(IPropertySymbol property)
		=> string.Equals(property.Name, "Children", StringComparison.Ordinal) && IsDeclaredBy(property, Layout);

	public bool IsGridDefinitions(IPropertySymbol property)
		=> property.Name is "RowDefinitions" or "ColumnDefinitions" && IsDeclaredBy(property, Grid);

	public bool IsItemsSourceProperty(ISymbol? symbol)
		=> symbol is IFieldSymbol field
			&& string.Equals(field.Name, "ItemsSourceProperty", StringComparison.Ordinal)
			&& (IsDeclaredBy(field, ItemsView) || IsDeclaredBy(field, GenericItemsView) || IsDeclaredBy(field, BindableLayout));

	static bool ReturnsItsReceiver(IMethodSymbol method)
	{
		var unreducedMethod = method.GetConstructedReducedFrom() ?? method;
		return unreducedMethod.Parameters.Length > 0 && SymbolEqualityComparer.Default.Equals(unreducedMethod.ReturnType, unreducedMethod.Parameters[0].Type);
	}

	// The generator writes each registered field into this class. When a referenced library has one too, what it registers is unknown.
	static ImmutableHashSet<string> FindRegisteredFieldNames(Compilation compilation)
		=> compilation.GetTypesByMetadataName($"{markupNamespace}.MarkupPropertyRegistrations") is [INamedTypeSymbol registrations]
			? [.. registrations.DeclaringSyntaxReferences.SelectMany(static declaration => declaration.GetSyntax().DescendantNodes()).OfType<MemberAccessExpressionSyntax>().Select(static field => field.ToString())]
			: [];

	static string GetQualifiedDisplayName(ITypeSymbol type)
		=> type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);

	static IPropertySymbol GetOverriddenRoot(IPropertySymbol property)
	{
		var current = property;
		while (current.OverriddenProperty is IPropertySymbol overridden)
		{
			current = overridden;
		}

		return current.OriginalDefinition;
	}

	static bool IsDeclaredBy(ISymbol member, INamedTypeSymbol? type)
		=> type is not null && SymbolEqualityComparer.Default.Equals(member.ContainingType?.OriginalDefinition, type);

	static bool IsInMarkupNamespace(INamespaceSymbol? namespaceSymbol)
	{
		var name = namespaceSymbol?.ToDisplayString();
		return name is markupNamespace
			|| string.Equals(name, $"{markupNamespace}.LeftToRight", StringComparison.Ordinal)
			|| string.Equals(name, $"{markupNamespace}.RightToLeft", StringComparison.Ordinal);
	}

	ImmutableDictionary<string, string> FindRenamedSetters()
	{
		var setters = TypedBindingExtensions.ContainingNamespace.GetTypeMembers()
			.SelectMany(static type => type.GetMembers().OfType<IMethodSymbol>())
			// A params method adds to its property: AddSpans is not the setter of FormattedText
			.Where(static method => method is { IsExtensionMethod: true, Parameters: [_, { IsParams: false }] })
			.Select(method => (MethodName: method.Name, ValueType: method.Parameters[1].Type, Properties: MarkupMethodProperties.FindSetProperties(method, BindableObject, this)))
			.ToList();
		var methodNames = setters.Select(static setter => setter.MethodName).ToImmutableHashSet(StringComparer.Ordinal);

		return setters
			// VerticalList also sets ItemsLayout, but a value for ItemsLayout belongs in the method with that name.
			// SourceFromStream sets Source, but from another type, so it can't stand in for an assignment as Height does for HeightRequest.
			// RoundRectangle(cornerRadius) takes another type than StrokeShape, so it is a shorthand too.
			.Where(setter => setter.Properties is [IPropertySymbol property] && !methodNames.Contains(property.Name)
				&& SymbolEqualityComparer.Default.Equals(property.Type, setter.ValueType))
			.GroupBy(static setter => setter.Properties[0].Name, static setter => setter.MethodName, StringComparer.Ordinal)
			.ToImmutableDictionary(static overloads => overloads.Key, static overloads => overloads.First(), StringComparer.Ordinal);
	}

	INamedTypeSymbol? GetType(string metadataName) => Compilation.GetTypeByMetadataName(metadataName);
}