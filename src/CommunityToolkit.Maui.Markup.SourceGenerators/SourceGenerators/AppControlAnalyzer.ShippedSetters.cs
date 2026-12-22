using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record ControlAnalysis(ImmutableArray<ControlContribution> Contributions, ImmutableArray<MarkupRegistrationModel> Registrations, ImmutableArray<MarkupDiagnosticModel> Diagnostics)
{
	public static ControlAnalysis Empty { get; } = new([], [], []);

	public static ControlAnalysis CreateNothingGenerated(string controlName, string reason) =>
		new([], [], [new(MarkupDiagnosticIds.NothingGenerated, ImmutableArray.Create(controlName, reason))]);
}

static class NothingGeneratedReasons
{
	public const string NoControlNamed = "name the control, as in [assembly: GenerateMarkupExtensions(typeof(MyControl))]";
	public const string NotAClass = "it isn't a class";
	public const string MauiControl = "Markup itself provides the methods for MAUI's controls";
	public const string OpenGenericType = "it has type parameters, so opt in a class that derives from it or a closed type such as typeof(MyControl<string>)";
	public const string InaccessibleType = "generated code can't access it, so make it public or internal";
	public const string NoSettableProperty = "its source declares no settable property that needs a method";
	public const string HidesMauiProperties = "its properties hide those of MAUI, so use .Set(property, value)";
}

sealed partial class AppControlAnalyzer
{
	const string invokeAlternative = ".Invoke(...)";

	// Type.FullName has no @ before a keyword
	static readonly SymbolDisplayFormat reflectionNamespaceFormat = SymbolDisplayFormat.CSharpErrorMessageFormat.RemoveMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

	ImmutableArray<MarkupRegistrationModel> GetRegistrations() =>
	[
		.. declarations.Values.SelectMany(static properties => properties)
			.Where(CanBeRegistered)
			.Select(property => new MarkupRegistrationModel(MarkupPropertyRules.GetTypeName(property.ContainingType), GetIdentifier(property.ContainingType), GetReflectionName(property.ContainingType), CanBeRenamed(property.ContainingType), property.Name))
	];

	// An obfuscator renames the app's own types after the build, but not the names in the generated strings
	bool CanBeRenamed(INamedTypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly);

	// The reflection name of a generic type holds the versions of its type arguments' assemblies
	static string? GetReflectionName(INamedTypeSymbol type)
	{
		if (type.IsGenericType)
		{
			return null;
		}

		var containingName = type.ContainingType is null
			? type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString(reflectionNamespaceFormat) + "."
			: GetReflectionName(type.ContainingType) + "+";

		return containingName + type.MetadataName;
	}

	// A property that hides a MAUI one stays unregistered, because Markup's setters already work for the MAUI property
	bool CanBeRegistered(IPropertySymbol property) =>
		RegisteredProperties.TryGet(property.Name, out var registeredProperty)
		&& HasType(property, registeredProperty)
		&& FindHiddenMauiMember(property.Name) is null
		&& MarkupPropertyRules.HasUsableSetter(property)
		&& MarkupPropertyRules.HasPublicBindableField(property)
		&& !MarkupPropertyRules.IsUnusableType(property.ContainingType)
		&& CanBeNamed(property.ContainingType, compilation);

	static bool HasType(IPropertySymbol property, RegisteredProperty registeredProperty) => MarkupPropertyRules.GetTypeName(property.Type) == registeredProperty.TypeName;

	ImmutableArray<MarkupDiagnosticModel> GetDiagnostics()
	{
		var diagnostics = ImmutableArray.CreateBuilder<MarkupDiagnosticModel>();

		foreach (var name in declarations.Keys.OrderBy(static name => name, StringComparer.Ordinal))
		{
			token.ThrowIfCancellationRequested();

			var diagnostic = FindHiddenMauiMember(name) is ISymbol hiddenMember
				? GetHiddenMemberDiagnostic(name, hiddenMember)
				: GetDoesNotSetDiagnostic(name);

			if (diagnostic is not null)
			{
				diagnostics.Add(diagnostic);
			}
		}

		if (GeneratesNothing() && !diagnostics.Any(static diagnostic => diagnostic.DescriptorId is MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty))
		{
			diagnostics.Add(new(MarkupDiagnosticIds.NothingGenerated, ImmutableArray.Create(control.Name, HidesMauiProperty() ? NothingGeneratedReasons.HidesMauiProperties : NothingGeneratedReasons.NoSettableProperty)));
		}

		return diagnostics.ToImmutable();
	}

	// A class that another assembly already provides still gives the control its methods
	bool GeneratesNothing() => members.Values.All(static typeMembers => typeMembers.All(static member => member.IsBlocked)) && !declarations.Values.SelectMany(static properties => properties).Any(CanBeRegistered);

	bool HidesMauiProperty() => declarations.Keys.Any(name => FindHiddenMauiMember(name) is IPropertySymbol && FindSettableBindableProperty(name) is not null);

	IPropertySymbol? FindSettableBindableProperty(string name) =>
		declarations[name].FirstOrDefault(static property => MarkupPropertyRules.CanBeSet(property) && MarkupPropertyRules.HasPublicBindableField(property));

	// Markup's method for the MAUI property sets the hidden property, and the control keeps its own value
	MarkupDiagnosticModel? GetHiddenMemberDiagnostic(string name, ISymbol hiddenMember)
	{
		if (hiddenMember is not IPropertySymbol hiddenProperty
			|| FindSettableBindableProperty(name) is not IPropertySymbol property
			|| coverage.FindMethodForHiddenProperty(hiddenProperty, control) is not string methodName
			|| MarkupPropertyRules.HasMethodOrEvent(control, methodName))
		{
			return null;
		}

		return new(MarkupDiagnosticIds.HiddenMemberSkipped, ImmutableArray.Create(property.ContainingType.Name, name, hiddenProperty.ContainingType.Name, methodName));
	}

	MarkupDiagnosticModel? GetDoesNotSetDiagnostic(string name)
	{
		var property = declarations[name][0];
		if (!MarkupPropertyRules.CanBeSet(property) || MarkupPropertyRules.HasMethodOrEvent(control, name))
		{
			return null;
		}

		if (RegisteredProperties.TryGet(name, out var registeredProperty) && HasType(property, registeredProperty))
		{
			// A registered base declaration of the same type is the property that a declaration without a field wraps
			return !declarations[name].Any(CanBeRegistered)
				&& registeredProperty.SetterNames.FirstOrDefault(setterName => coverage.Applies(setterName, control) && !MarkupPropertyRules.HasMethodOrEvent(control, setterName)) is string setterName
					? CreateDoesNotSetDiagnostic(setterName, property, invokeAlternative)
					: null;
		}

		if (!IsCovered(property))
		{
			return null;
		}

		var alternative = MarkupPropertyRules.HasPublicBindableField(property) ? $".Set({GetDisplayName(property.ContainingType)}.{name}Property, value)" : invokeAlternative;

		return CreateDoesNotSetDiagnostic(name, property, alternative);
	}

	static MarkupDiagnosticModel CreateDoesNotSetDiagnostic(string methodName, IPropertySymbol property, string alternative) =>
		new(MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty, ImmutableArray.Create(methodName, GetDisplayName(property.ContainingType), property.Name, alternative));

	// The advised .Set(...) must compile for a generic or nested type too
	static string GetDisplayName(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
}