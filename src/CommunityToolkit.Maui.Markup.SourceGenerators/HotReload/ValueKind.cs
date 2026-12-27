using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Tells whether an object can be created again for a rebuild</summary>
enum ValueKind
{
	/// <summary>View models, services, commands and collections. The page and the rest of the app must keep using the same object</summary>
	State,
	/// <summary>Numbers, strings, enums and delegates</summary>
	Value,
	/// <summary>Styles, templates, brushes, converters, drawables and other objects that belong to views. A new one works like the old one</summary>
	Template,
	/// <summary>Views, gestures, behaviors and triggers, and collections of them. A rebuild needs new ones</summary>
	View
}

static class ValueKinds
{
	public static ValueKind GetKind(ITypeSymbol? type) => type switch
	{
		// Two namespaces have a type with this name
		IErrorTypeSymbol { CandidateSymbols: [INamedTypeSymbol candidate, ..] } => GetKind(candidate),
		null or IErrorTypeSymbol or IDynamicTypeSymbol => ValueKind.State,
		ITypeParameterSymbol parameter => GetKind(parameter),
		IArrayTypeSymbol array => GetKindOfArray(array),
		INamedTypeSymbol { IsTupleType: true } tuple => GetKindOfTuple(tuple),
		{ SpecialType: SpecialType.System_String } or { TypeKind: TypeKind.Delegate } => ValueKind.Value,
		_ when IsCommand(type) => ValueKind.State,
		_ when IsTemplate(type) => ValueKind.Template,
		_ when IsView(type) || IsCollectionOfViews(type) => ValueKind.View,
		{ IsValueType: true } => ValueKind.Value,
		_ when IsMauiClass(type) => ValueKind.Template,
		_ => ValueKind.State
	};

	public static bool IsInMauiAssembly(ITypeSymbol type) =>
		type.ContainingAssembly?.Name is string name && (name.StartsWith("Microsoft.Maui", StringComparison.Ordinal) || name is "CommunityToolkit.Maui.Markup");

	static ValueKind GetKind(ITypeParameterSymbol parameter) =>
		parameter.ConstraintTypes.Any(IsView) ? ValueKind.View
		: parameter.HasValueTypeConstraint ? ValueKind.Value
		: ValueKind.State;

	static ValueKind GetKindOfArray(IArrayTypeSymbol array) => GetKind(array.ElementType) switch
	{
		ValueKind.View => ValueKind.View,
		ValueKind.State => ValueKind.State,
		_ => ValueKind.Template
	};

	static ValueKind GetKindOfTuple(INamedTypeSymbol tuple)
	{
		var kinds = tuple.TupleElements.Select(static element => GetKind(element.Type)).ToList();

		return kinds.Contains(ValueKind.View) ? ValueKind.View
			: kinds.Contains(ValueKind.State) ? ValueKind.State
			: ValueKind.Value;
	}

	static bool IsView(ITypeSymbol type) =>
		!IsBrush(type)
		&& (GetTypeAndBaseTypes(type).Any(static current => current is { Name: "Element" or "Behavior" or "TriggerBase" } && IsInNamespace(current, "Microsoft.Maui.Controls"))
			|| GetTypeAndInterfaces(type).Any(static current => current.Name is "IView" && IsInNamespace(current, "Microsoft.Maui")));

	// Brush derives from Element
	static bool IsBrush(ITypeSymbol type) =>
		GetTypeAndBaseTypes(type).Any(static current => current.Name is "Brush" && IsInNamespace(current, "Microsoft.Maui.Controls"));

	static bool IsCollectionOfViews(ITypeSymbol type) => GetTypeAndInterfaces(type)
		.Where(static current => current.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T)
		.Select(static collection => collection.TypeArguments[0])
		.Any(static element => element is INamedTypeSymbol { Name: "KeyValuePair" } pair ? pair.TypeArguments.Any(IsView) : IsView(element) || IsTupleWithView(element));

	static bool IsTupleWithView(ITypeSymbol type) => type is INamedTypeSymbol { IsTupleType: true } tuple && GetKindOfTuple(tuple) is ValueKind.View;

	static bool IsCommand(ITypeSymbol type) =>
		GetTypeAndInterfaces(type).Any(static current => current.Name is "ICommand" && IsInNamespace(current, "System.Windows.Input"));

	static bool IsTemplate(ITypeSymbol type) =>
		IsBrush(type)
		|| GetTypeAndBaseTypes(type).Any(static current => current is { Name: "Style" or "DataTemplate" or "ItemsLayout" } && IsInMauiAssembly(current))
		|| GetTypeAndInterfaces(type).Any(static current => (current is { Name: "IValueConverter" or "IMultiValueConverter" } && IsInNamespace(current, "Microsoft.Maui.Controls"))
			|| (current.Name is "IDrawable" && IsInNamespace(current, "Microsoft.Maui.Graphics")));

	// The interfaces are services, such as IDispatcherTimer and IDeviceInfo. A WeakEventManager keeps the handlers of other objects
	static bool IsMauiClass(ITypeSymbol type) => type.TypeKind is TypeKind.Class && type.Name is not "WeakEventManager" && IsInMauiAssembly(type);

	static bool IsInNamespace(ITypeSymbol type, string name) => string.Equals(type.ContainingNamespace?.ToDisplayString(), name, StringComparison.Ordinal);

	static IEnumerable<ITypeSymbol> GetTypeAndBaseTypes(ITypeSymbol type)
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			yield return current;
		}
	}

	static IEnumerable<INamedTypeSymbol> GetTypeAndInterfaces(ITypeSymbol type) =>
		type is INamedTypeSymbol named ? type.AllInterfaces.Prepend(named) : type.AllInterfaces;
}