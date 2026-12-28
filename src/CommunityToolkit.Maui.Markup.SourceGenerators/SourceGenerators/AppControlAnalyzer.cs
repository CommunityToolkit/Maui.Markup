using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed partial class AppControlAnalyzer
{
	const string mauiControlsAssemblyName = "Microsoft.Maui.Controls";

	readonly Compilation compilation;
	readonly MarkupCoverage coverage;
	readonly CancellationToken token;
	readonly INamedTypeSymbol control;

	readonly List<INamedTypeSymbol> controlAndItsAppBaseTypes;

	// The public declarations of each property name on those types, the most derived first
	readonly Dictionary<string, List<IPropertySymbol>> declarations;

	readonly Dictionary<ISymbol, List<MarkupMemberModel>> members = new(SymbolEqualityComparer.Default);

	AppControlAnalyzer(List<INamedTypeSymbol> controlAndItsAppBaseTypes, Compilation compilation, MarkupCoverage coverage, CancellationToken token)
	{
		this.compilation = compilation;
		this.coverage = coverage;
		this.token = token;
		control = controlAndItsAppBaseTypes[0];
		this.controlAndItsAppBaseTypes = controlAndItsAppBaseTypes;

		declarations = controlAndItsAppBaseTypes.SelectMany(static type => type.GetMembers().OfType<IPropertySymbol>())
			.Where(MarkupPropertyRules.IsPublicDeclaration)
			.GroupBy(static property => property.Name, StringComparer.Ordinal)
			.ToDictionary(static group => group.Key, static group => group.ToList(), StringComparer.Ordinal);

		foreach (var type in controlAndItsAppBaseTypes)
		{
			members[type] = [];
		}
	}

	public static ControlAnalysis Analyze(INamedTypeSymbol control, Compilation compilation, MarkupCoverage coverage, CancellationToken token)
	{
		// The compiler already reports a type that doesn't exist or has no name yet
		if (control.Name.Length is 0 || (!control.IsUnboundGenericType && ContainsError(control)))
		{
			return ControlAnalysis.Empty;
		}

		if (FindReasonForNoMethods(control, compilation) is string reason)
		{
			return ControlAnalysis.CreateNothingGenerated(control.Name, reason);
		}

		var controlAndItsAppBaseTypes = new List<INamedTypeSymbol>();
		for (var type = control; type is not null && !IsMauiOrObject(type); type = type.BaseType)
		{
			// Without annotations, DataGridBase<string> and DataGridBase<string?> give the same class and methods
			controlAndItsAppBaseTypes.Add((INamedTypeSymbol)RemoveNullableAnnotations(type, compilation));
		}

		var analyzer = new AppControlAnalyzer(controlAndItsAppBaseTypes, compilation, coverage, token);

		return new(analyzer.GetContributions(), analyzer.GetRegistrations(), analyzer.GetDiagnostics());
	}

	// Whether generated code can write the type's name: it must be closed, and visible from another file of this assembly
	public static bool CanBeNamed(ITypeSymbol type, Compilation compilation) => type switch
	{
		IArrayTypeSymbol array => CanBeNamed(array.ElementType, compilation),
		IDynamicTypeSymbol => true,
		INamedTypeSymbol { TypeKind: not TypeKind.Error, IsUnboundGenericType: false, IsFileLocal: false } namedType =>
			namedType.TypeArguments.All(typeArgument => CanBeNamed(typeArgument, compilation))
			&& (namedType.ContainingType is null || CanBeNamed(namedType.ContainingType, compilation))
			&& compilation.IsSymbolAccessibleWithin(namedType, compilation.Assembly),
		_ => false
	};

	public static string GetIdentifier(INamedTypeSymbol type)
	{
		var fullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted));
		var identifier = new StringBuilder();

		foreach (var character in fullName)
		{
			if (character is '.' or '+')
			{
				identifier.Append('_');
			}
			else if (character is '_')
			{
				identifier.Append("__");
			}
			else if (SyntaxFacts.IsIdentifierPartCharacter(character))
			{
				identifier.Append(character);
			}
			else
			{
				identifier.Append("_x").Append(((int)character).ToString("X4", CultureInfo.InvariantCulture)).Append('_');
			}
		}

		return identifier.ToString();
	}

	static bool ContainsError(ITypeSymbol type) => type is { TypeKind: TypeKind.Error } || (type is INamedTypeSymbol namedType && namedType.TypeArguments.Any(ContainsError));

	static bool IsOpenGeneric(INamedTypeSymbol type) =>
		type.IsUnboundGenericType
		|| type.TypeArguments.Any(static typeArgument => typeArgument is ITypeParameterSymbol || (typeArgument is INamedTypeSymbol namedType && IsOpenGeneric(namedType)))
		|| (type.ContainingType is INamedTypeSymbol containingType && IsOpenGeneric(containingType));

	static string? FindReasonForNoMethods(INamedTypeSymbol control, Compilation compilation)
	{
		if (control.TypeKind is not TypeKind.Class)
		{
			return NothingGeneratedReasons.NotAClass;
		}

		if (IsMauiOrObject(control))
		{
			return NothingGeneratedReasons.MauiControl;
		}

		if (IsOpenGeneric(control))
		{
			return NothingGeneratedReasons.OpenGenericType;
		}

		return CanBeNamed(control, compilation) ? null : NothingGeneratedReasons.InaccessibleType;
	}

	static bool IsMauiOrObject(INamedTypeSymbol type) => type.ContainingAssembly?.Name is mauiControlsAssemblyName || type.SpecialType is SpecialType.System_Object;

	static ITypeSymbol RemoveNullableAnnotations(ITypeSymbol type, Compilation compilation)
	{
		if (type is IArrayTypeSymbol array)
		{
			return compilation.CreateArrayTypeSymbol(RemoveNullableAnnotations(array.ElementType, compilation), array.Rank, NullableAnnotation.None);
		}

		if (type is not INamedTypeSymbol { IsGenericType: true } namedType)
		{
			return type.WithNullableAnnotation(NullableAnnotation.None);
		}

		if (namedType.IsTupleType)
		{
			return compilation.CreateTupleTypeSymbol([.. namedType.TupleElements.Select(element => RemoveNullableAnnotations(element.Type, compilation))]);
		}

		var definition = namedType.ContainingType is null
			? namedType.OriginalDefinition
			: ((INamedTypeSymbol)RemoveNullableAnnotations(namedType.ContainingType, compilation)).GetTypeMembers(namedType.Name, namedType.Arity)[0];

		return namedType.Arity is 0
			? definition
			: definition.Construct(
				[.. namedType.TypeArguments.Select(typeArgument => RemoveNullableAnnotations(typeArgument, compilation))],
				[.. namedType.TypeArguments.Select(static _ => NullableAnnotation.None)]);
	}

	ImmutableArray<ControlContribution> GetContributions()
	{
		foreach (var name in declarations.Keys.Where(CanHaveMethod))
		{
			token.ThrowIfCancellationRequested();
			AddSetters(name);
		}

		AddCommandWithParameterSetters();

		return [.. controlAndItsAppBaseTypes.Select(type => new ControlContribution(MarkupPropertyRules.GetTypeName(type), MarkupPropertyRules.GetCref(type), GetClassName(type), members[type].ToImmutableArray()))
			.Where(contribution => !contribution.Members.IsEmpty && !IsProvidedByAnotherAssembly(contribution.ClassName))];
	}

	// A method for a property that hides a MAUI member would compete with Markup's method for that member
	bool CanHaveMethod(string name) => FindHiddenMauiMember(name) is null && !MarkupPropertyRules.HasMethodOrEvent(control, name);

	ISymbol? FindHiddenMauiMember(string name)
	{
		for (var type = controlAndItsAppBaseTypes[controlAndItsAppBaseTypes.Count - 1].BaseType; type is not null && type.SpecialType is not SpecialType.System_Object; type = type.BaseType)
		{
			if (type.GetMembers(name).FirstOrDefault(static member => member.DeclaredAccessibility is Accessibility.Public) is ISymbol member)
			{
				return member;
			}
		}

		return null;
	}

	bool Qualifies(IPropertySymbol property) =>
		MarkupPropertyRules.CanBeSet(property)
		&& !MarkupPropertyRules.IsObsolete(property.ContainingType)
		&& !MarkupPropertyRules.IsUnusableType(property.ContainingType)
		&& CanBeNamed(property.ContainingType, compilation)
		// A type that another generator declares is unknown here, and its bare name wouldn't compile in the generated file
		&& CanBeNamed(property.Type, compilation);

	bool IsCovered(IPropertySymbol property)
	{
		var parameterType = MarkupPropertyRules.GetParameterType(property, compilation);

		return coverage.IsCovered(property.Name, parameterType, property.ContainingType) || coverage.IsCovered(property.Name, parameterType, control);
	}

	void AddSetters(string name)
	{
		foreach (var (property, isBlocked, hidingTypes) in HiddenProperties.Resolve(declarations[name], Qualifies))
		{
			var declaringType = property.ContainingType;
			var value = MarkupPropertyRules.CreateValue(property, compilation);
			var attributes = MarkupPropertyRules.GetPlatformAttributes(property, declaringType);
			var setter = MarkupPropertyRules.CreateSetter(
				declaringType,
				name,
				[value],
				MarkupPropertyRules.CreateSummary(MarkupPropertyRules.GetCref(declaringType), name, SourceDocumentation.GetSummary(property, token)),
				attributes);

			members[declaringType].Add(new(setter with { HidingTypes = CreateHidingTypes(hidingTypes) }, isBlocked || IsCovered(property)));

			if (MarkupPropertyRules.IsTemplate(property.Type))
			{
				var lambdaSetter = MarkupPropertyRules.CreateTemplateLambdaSetter(setter, property.Type);
				members[declaringType].Add(new(lambdaSetter with { HidingTypes = CreateHidingTypes(hidingTypes) }, isBlocked || IsCovered(property)));
			}

			// Not blocked by IsCovered: Markup's TextColor(color) works for this control too, but its TextColor(light, dark) methods take only MAUI's types
			if (MarkupPropertyRules.CanHaveLightDarkSetter(property))
			{
				var lightDarkSetter = MarkupPropertyRules.CreateLightDarkSetter(declaringType, name, property, value, attributes);
				members[declaringType].Add(new(lightDarkSetter with { HidingTypes = CreateHidingTypes(hidingTypes) }, isBlocked));
			}
		}
	}

	void AddCommandWithParameterSetters()
	{
		foreach (var type in controlAndItsAppBaseTypes)
		{
			// ToList, because the new methods join the list that is read
			foreach (var member in members[type].Where(static member => member.Setter.MethodName.EndsWith(MarkupPropertyRules.CommandSuffix, StringComparison.Ordinal)).ToList())
			{
				var command = declarations[member.Setter.MethodName].First(property => SymbolEqualityComparer.Default.Equals(property.ContainingType, type));
				var parameterName = command.Name + MarkupPropertyRules.CommandParameterSuffix;

				if (!MarkupPropertyRules.IsCommand(command)
					|| !declarations.TryGetValue(parameterName, out var parameterDeclarations))
				{
					continue;
				}

				// The declaration that the command's declaring type sees. More derived declarations hide it.
				var parameterIndex = parameterDeclarations.FindIndex(property => GetDepth(property.ContainingType) <= GetDepth(type));
				if (parameterIndex < 0)
				{
					continue;
				}

				var parameter = parameterDeclarations[parameterIndex];
				var hidingDeclarations = parameterDeclarations.Take(parameterIndex).ToList();
				var isBlocked = member.IsBlocked
					|| !CanHaveMethod(parameterName)
					|| !Qualifies(parameter)
					|| hidingDeclarations.Any(property => !Qualifies(property) || !SymbolEqualityComparer.Default.Equals(property.Type, parameter.Type))
					|| IsCovered(parameter);

				var cref = MarkupPropertyRules.GetCref(type);
				var setter = MarkupPropertyRules.CreateSetter(
					type,
					command.Name,
					[MarkupPropertyRules.CreateValue(command, compilation), MarkupPropertyRules.CreateValue(parameter, compilation)],
					MarkupPropertyRules.CreatePairSummary(cref, command.Name, parameterName),
					MarkupPropertyRules.GetPlatformAttributes(command, parameter, type));

				EquatableArray<HidingTypeModel> hidingTypes = member.Setter.HidingTypes.AsImmutableArray()
					.AddRange(CreateHidingTypes([.. hidingDeclarations.Select(static property => property.ContainingType)]));

				members[type].Add(new(setter with { HidingTypes = hidingTypes }, isBlocked));
			}
		}
	}

	static ImmutableArray<HidingTypeModel> CreateHidingTypes(ImmutableArray<INamedTypeSymbol> hidingTypes) =>
		[.. hidingTypes.Select(static type => new HidingTypeModel(MarkupPropertyRules.GetTypeName(type), GetDepth(type)))];

	static int GetDepth(INamedTypeSymbol type)
	{
		var depth = 0;
		for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
		{
			depth++;
		}

		return depth;
	}

	// The full name, so that two controls with the same simple name don't share a class
	static string GetClassName(INamedTypeSymbol type) => GetIdentifier(type) + "_MarkupExtensions";

	// A UI library that opts in the same type and grants InternalsVisibleTo already provides the class
	bool IsProvidedByAnotherAssembly(string className) => compilation.GetTypesByMetadataName("CommunityToolkit.Maui.Markup." + className)
		.Any(type => !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly) && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly));
}