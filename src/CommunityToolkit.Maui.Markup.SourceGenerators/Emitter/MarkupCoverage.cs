using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// Answers "does a Markup method with this name already apply?", so that a generated method never competes with it
sealed class MarkupCoverage(INamespaceSymbol markupNamespace, Compilation compilation)
{
	readonly ILookup<string, IMethodSymbol> extensionMethods = markupNamespace.GetTypeMembers()
		.Where(static type => type is { DeclaredAccessibility: Accessibility.Public, MightContainExtensionMethods: true })
		.SelectMany(static type => type.GetMembers().OfType<IMethodSymbol>())
		.Where(static method => method is { IsExtensionMethod: true, DeclaredAccessibility: Accessibility.Public })
		.ToLookup(static method => method.Name, StringComparer.Ordinal);

	public bool Applies(string methodName, ITypeSymbol receiverType) =>
		extensionMethods[methodName].Any(method => method.ReduceExtensionMethod(receiverType) is not null);

	public bool AppliesWithOneValue(string methodName, ITypeSymbol receiverType) =>
		extensionMethods[methodName].Any(method => method.Parameters.Length is 2 && method.ReduceExtensionMethod(receiverType) is not null);

	/// <returns>The Markup method that sets <paramref name="hiddenProperty"/> when it is called on a control that hides it, or null.</returns>
	public string? FindMethodForHiddenProperty(IPropertySymbol hiddenProperty, ITypeSymbol receiverType) => RegisteredProperties.TryGet(hiddenProperty.Name, out var registeredProperty)
		? registeredProperty.SetterNames.FirstOrDefault(setterName => Applies(setterName, receiverType))
		: new[] { hiddenProperty.Name, MarkupPropertyRules.GetLibraryMethodName(hiddenProperty) }.FirstOrDefault(methodName => AppliesWithOneValue(methodName, receiverType));

	// A narrower parameter type counts too, because the compiler would prefer it over the generated method
	public bool IsCovered(string methodName, ITypeSymbol parameterType, ITypeSymbol receiverType) =>
		extensionMethods[methodName].Any(method => method.Parameters.Length is 2
			&& method.ReduceExtensionMethod(receiverType) is IMethodSymbol reducedMethod
			&& compilation.HasImplicitConversion(reducedMethod.Parameters[0].Type, parameterType));
}