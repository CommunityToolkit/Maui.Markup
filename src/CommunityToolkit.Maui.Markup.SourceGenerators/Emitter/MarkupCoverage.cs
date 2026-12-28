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

	// A narrower parameter type counts too, because the compiler would prefer it over the generated method
	public bool IsCovered(string methodName, ITypeSymbol parameterType, ITypeSymbol receiverType) => GetSetterParameters(methodName, parameterType, receiverType).Any();

	public bool AcceptsNull(string methodName, ITypeSymbol parameterType, ITypeSymbol receiverType) =>
		GetSetterParameters(methodName, parameterType, receiverType).Any(static parameter => parameter.NullableAnnotation is not NullableAnnotation.NotAnnotated);

	IEnumerable<IParameterSymbol> GetSetterParameters(string methodName, ITypeSymbol parameterType, ITypeSymbol receiverType) =>
		extensionMethods[methodName].Where(static method => method.Parameters.Length is 2)
			.Select(method => method.ReduceExtensionMethod(receiverType)?.Parameters[0])
			.OfType<IParameterSymbol>()
			.Where(parameter => compilation.HasImplicitConversion(parameter.Type, parameterType));
}