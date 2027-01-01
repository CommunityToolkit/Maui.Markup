using System.Collections.Immutable;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Knows which properties of its receiver a Markup method sets.</summary>
static class MarkupMethodProperties
{
	const string requestSuffix = "Request";

	/// <returns>The properties, as original definitions, or none for a method that sets something else, such as an attached property.</returns>
	public static ImmutableArray<IPropertySymbol> FindSetProperties(IMethodSymbol method, INamedTypeSymbol receiverType, MarkupSymbols symbols)
	{
		var receiverParameterType = (method.ReducedFrom ?? method).OriginalDefinition.Parameters[0].Type;
		var constraintTypes = receiverParameterType is ITypeParameterSymbol typeParameter ? typeParameter.ConstraintTypes : [receiverParameterType];
		if (constraintTypes.FirstOrDefault(static type => type.TypeKind is TypeKind.Class) is not ITypeSymbol constraintClass)
		{
			return [];
		}

		var isForInterface = constraintTypes.Any(static type => type.TypeKind is TypeKind.Interface);
		var names = GetPropertyNames(method, symbols);

		// MinWidth sets MinimumWidthRequest on a VisualElement, but MinimumWidth on a Window. Size also sets Size on a FontImageSource
		return FindProperties(names) is { IsEmpty: false } properties ? properties
			: FindProperties([.. names.Select(GetNameOnWindow)]) is { IsEmpty: false } windowProperties ? windowProperties
			: FindProperties([method.Name]);

		ImmutableArray<IPropertySymbol> FindProperties(ImmutableArray<string> names)
			=> [.. names.Select(name => FindProperty(constraintClass, name) ?? (isForInterface ? FindLookedUpProperty(name) : null)).OfType<IPropertySymbol>()];

		// A method for an interface, such as ITextStyle, sets the property of MAUI's class, or else the one that the control registered
		IPropertySymbol? FindLookedUpProperty(string name) => FindProperty(FindMauiType(receiverType, symbols), name) ?? symbols.FindRegisteredProperty(receiverType, name);
	}

	/// <summary>Finds the public property with this name on a type or its base types.</summary>
	public static IPropertySymbol? FindProperty(ITypeSymbol? type, string name)
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			if (current.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault(static property => property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsOverride: false }) is IPropertySymbol property)
			{
				return property.OriginalDefinition;
			}
		}

		return null;
	}

	static ImmutableArray<string> GetPropertyNames(IMethodSymbol method, MarkupSymbols symbols)
	{
		var valueCount = MarkupMethodPropertyNames.GetValueCount(method);

		// A generated method with the name of a Markup method still sets the property of that name
		return symbols.IsGeneratedForApp(method) && !MarkupMethodPropertyNames.SetsCommand(method.Name, valueCount) ? [method.Name] : MarkupMethodPropertyNames.Get(method.Name, valueCount);
	}

	static string GetNameOnWindow(string visualElementPropertyName)
		=> visualElementPropertyName.EndsWith(requestSuffix, StringComparison.Ordinal) ? visualElementPropertyName.Substring(0, visualElementPropertyName.Length - requestSuffix.Length) : visualElementPropertyName;

	static INamedTypeSymbol? FindMauiType(INamedTypeSymbol type, MarkupSymbols symbols)
	{
		var current = type;
		while (current is not null && !symbols.IsControlsType(current))
		{
			current = current.BaseType;
		}

		return current;
	}
}