using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record LibraryModel(EquatableArray<MarkupClassModel> Classes, EquatableArray<TextAlignmentTypeModel> TextAlignmentTypes, EquatableArray<DiagnosticInfo> Diagnostics);

sealed class LibraryAnalyzer
{
	const string markupNamespaceName = "CommunityToolkit.Maui.Markup";

	readonly Compilation compilation;
	readonly CancellationToken token;

	readonly List<(INamedTypeSymbol Type, string PropertyName, AttributeData Attribute)> rows = [];
	readonly List<(INamedTypeSymbol Type, INamespaceSymbol MarkupNamespace, AttributeData Attribute)> wholeTypes = [];
	readonly List<(INamedTypeSymbol Type, string PropertyName)> skips = [];
	readonly List<(INamedTypeSymbol Type, string? PropertyName, string DiagnosticId)> obsoletions = [];
	readonly List<DiagnosticInfo> diagnostics = [];

	AttributeData? textAlignmentRow;

	LibraryAnalyzer(Compilation compilation, CancellationToken token)
	{
		this.compilation = compilation;
		this.token = token;
		ReadAttributes();
	}

	public static LibraryModel Analyze(Compilation compilation, MauiDocumentation? documentation, ShippedApi? shippedApi, CancellationToken token)
	{
		var analyzer = new LibraryAnalyzer(compilation, token);
		var classes = ImmutableArray<MarkupClassModel>.Empty;

		if (analyzer.rows.Count > 0 || analyzer.wholeTypes.Count > 0)
		{
			if (documentation is null)
			{
				analyzer.AddError(null, "Every method", "Microsoft.Maui.Controls.xml isn't in AdditionalFiles");
			}
			else if (shippedApi is null)
			{
				analyzer.AddError(null, "Every method", "PublicAPI.Shipped.txt isn't in AdditionalFiles");
			}
			else
			{
				classes = analyzer.CreateClasses(documentation, shippedApi);
			}
		}

		var textAlignmentTypes = analyzer.CreateTextAlignmentTypes(classes);

		return new(classes, textAlignmentTypes, analyzer.diagnostics.ToImmutableArray());
	}

	void ReadAttributes()
	{
		foreach (var attribute in compilation.Assembly.GetAttributes())
		{
			if (attribute.AttributeClass?.ContainingNamespace.ToDisplayString() is not markupNamespaceName)
			{
				continue;
			}

			if (attribute.AttributeClass.Name is "MarkupTextAlignmentAttribute")
			{
				textAlignmentRow = attribute;
				continue;
			}

			if (attribute.ConstructorArguments is not [{ Value: INamedTypeSymbol type }, ..] arguments)
			{
				continue;
			}

			// The second argument is a property name, except on MarkupObsoletion, where it is the diagnostic id
			var secondArgument = arguments.Length > 1 ? arguments[1].Value as string : null;

			switch (attribute.AttributeClass.Name)
			{
				case "MarkupSetterAttribute" when secondArgument is not null:
					rows.Add((type, secondArgument, attribute));
					break;
				case "MarkupSkipAttribute" when secondArgument is not null:
					skips.Add((type, secondArgument));
					break;
				case "MarkupObsoletionAttribute" when secondArgument is not null:
					obsoletions.Add((type, GetNamedArgument(attribute, "PropertyName"), secondArgument));
					break;
				case "GenerateMarkupExtensionsAttribute":
					wholeTypes.Add((type, attribute.AttributeClass.ContainingNamespace, attribute));
					break;
			}
		}
	}

	ImmutableArray<MarkupClassModel> CreateClasses(MauiDocumentation documentation, ShippedApi shippedApi)
	{
		var members = new List<LibraryMember>();

		foreach (var (type, markupNamespace, attribute) in wholeTypes)
		{
			members.AddRange(GetWholeTypeMembers(type, markupNamespace, attribute));
		}

		// Two identical rows emit two identical methods, which the compiler rejects
		foreach (var (type, propertyName, attribute) in rows)
		{
			if (FindProperty(type, propertyName, attribute) is IPropertySymbol property)
			{
				members.Add(new(
					type,
					property,
					GetNamedArgument(attribute, "MethodName") ?? property.Name,
					GetNamedArgument(attribute, "ReceiverName"),
					GetNamedArgument(attribute, "ParameterName"),
					attribute));
			}
		}

		var setters = new List<(string ClassName, INamedTypeSymbol Type, MarkupSetterModel Setter)>();

		foreach (var member in members)
		{
			token.ThrowIfCancellationRequested();

			var cref = MarkupPropertyRules.GetCref(member.Type);
			var description = GetNamedArgument(member.Attribute, "Description") ?? documentation.GetSummary(member.Property);
			var summary = MarkupPropertyRules.CreateSummary(cref, member.Property.Name, description);
			AddSetter(setters, shippedApi, member, summary, member);

			if (MarkupPropertyRules.IsCommand(member.Property)
				&& members.FirstOrDefault(other => IsSameType(other.Type, member.Type) && other.Property.Name == member.Property.Name + MarkupPropertyRules.CommandParameterSuffix) is LibraryMember parameter)
			{
				AddSetter(setters, shippedApi, member, MarkupPropertyRules.CreatePairSummary(cref, member.Property.Name, parameter.Property.Name), member, parameter);
			}
		}

		return
		[
			.. setters.GroupBy(static setter => setter.ClassName, StringComparer.Ordinal)
				.OrderBy(static group => group.Key, StringComparer.Ordinal)
				.Select(group => new MarkupClassModel(
					group.Key,
					"public",
					MarkupPropertyRules.GetTypeName(group.First().Type),
					MarkupPropertyRules.GetCref(group.First().Type),
					compilation.Assembly.GetTypeByMetadataName($"{markupNamespaceName}.{group.Key}") is null,
					group.Select(static setter => setter.Setter)
						.OrderBy(static setter => setter.MethodName, StringComparer.Ordinal)
						.ThenBy(static setter => setter.Values.AsImmutableArray().Length)
						.ThenBy(static setter => setter.DeclaringTypeName, StringComparer.Ordinal)
						.ToImmutableArray()))
		];
	}

	// Every MAUI control that implements ITextAlignment and whose base type doesn't, so that a new one is found
	ImmutableArray<TextAlignmentTypeModel> CreateTextAlignmentTypes(ImmutableArray<MarkupClassModel> classes)
	{
		if (textAlignmentRow is null
			|| compilation.GetTypeByMetadataName("Microsoft.Maui.ITextAlignment") is not INamedTypeSymbol textAlignment
			|| compilation.SourceModule.ReferencedAssemblySymbols.FirstOrDefault(static assembly => assembly.Name is "Microsoft.Maui.Controls") is not IAssemblySymbol mauiControls)
		{
			return ImmutableArray<TextAlignmentTypeModel>.Empty;
		}

		var types = new List<TextAlignmentTypeModel>();

		foreach (var type in GetPublicClasses(mauiControls.GlobalNamespace)
			.Where(type => Implements(type, textAlignment) && !(type.BaseType is INamedTypeSymbol baseType && Implements(baseType, textAlignment)))
			.OrderBy(static type => type.Name, StringComparer.Ordinal))
		{
			token.ThrowIfCancellationRequested();

			var attributes = MarkupPropertyRules.GetPlatformAttributes(type);
			if (MarkupPropertyRules.IsObsolete(type))
			{
				var obsoletion = obsoletions.Where(row => IsSameType(row.Type, type) && row.PropertyName is null)
					.Select(static row => row.DiagnosticId)
					.FirstOrDefault();

				if (obsoletion is null)
				{
					AddError(textAlignmentRow, type.ToDisplayString(), "MAUI has made the type obsolete, so it needs a MarkupObsoletion row");
					continue;
				}

				attributes = attributes.Add(MarkupObsoletionText.CreateAttribute(GetObsoleteMessage(type), obsoletion));
			}

			var className = type.Name + "Extensions";

			types.Add(new(
				type.Name,
				MarkupPropertyRules.GetTypeName(type),
				MarkupPropertyRules.GetCref(type),
				type.IsSealed,
				GetDeclaringCref(type, "HorizontalTextAlignment"),
				GetDeclaringCref(type, "VerticalTextAlignment"),
				compilation.Assembly.GetTypeByMetadataName($"{markupNamespaceName}.{className}") is null
					&& !classes.Any(model => model.ClassName == className),
				attributes));
		}

		return types.ToImmutableArray();
	}

	// A cref doesn't find an inherited member through the derived type
	static string GetDeclaringCref(INamedTypeSymbol type, string propertyName) => MarkupPropertyRules.GetCref(
		GetBaseTypes(type).Prepend(type).FirstOrDefault(declaringType => !declaringType.GetMembers(propertyName).IsEmpty) ?? type);

	static bool Implements(INamedTypeSymbol type, INamedTypeSymbol interfaceType) => type.AllInterfaces.Contains(interfaceType, SymbolEqualityComparer.Default);

	static IEnumerable<INamedTypeSymbol> GetPublicClasses(INamespaceSymbol namespaceSymbol) => namespaceSymbol.GetTypeMembers()
		.Where(static type => type is { TypeKind: TypeKind.Class, DeclaredAccessibility: Accessibility.Public })
		.Concat(namespaceSymbol.GetNamespaceMembers().SelectMany(GetPublicClasses));

	// The names come from the member that the method is named after; each value has the names of its own member
	void AddSetter(List<(string ClassName, INamedTypeSymbol Type, MarkupSetterModel Setter)> setters, ShippedApi shippedApi, LibraryMember member, string summary, params LibraryMember[] values)
	{
		var type = member.Type;
		var className = type.Name + "Extensions";
		var attributes = MarkupPropertyRules.GetPlatformAttributes([.. values.Select(static value => value.Property), type]);
		var obsoleteMember = values.FirstOrDefault(value => MarkupPropertyRules.IsObsolete(value.Property) || MarkupPropertyRules.IsObsolete(type));

		if (obsoleteMember is not null)
		{
			// A new method for an obsolete property would be obsolete on the day it ships
			if (!shippedApi.Contains(className, member.MethodName))
			{
				return;
			}

			var propertyName = obsoleteMember.Property.Name;
			var obsoletion = obsoletions.Where(row => IsSameType(row.Type, type) && (row.PropertyName is null || row.PropertyName == propertyName))
				.Select(static row => row.DiagnosticId)
				.FirstOrDefault();

			if (obsoletion is null)
			{
				AddError(member.Attribute, Describe(type, propertyName), "the method shipped and MAUI has made the property obsolete, so it needs a MarkupObsoletion row");
				return;
			}

			var message = GetObsoleteMessage(obsoleteMember.Property) ?? GetObsoleteMessage(obsoleteMember.Property.SetMethod) ?? GetObsoleteMessage(type);
			attributes = attributes.Add(MarkupObsoletionText.CreateAttribute(message, obsoletion));
		}

		var setter = MarkupPropertyRules.CreateSetter(
			type,
			member.MethodName,
			[.. values.Select(CreateValue)],
			summary,
			attributes,
			member.ReceiverName);

		setters.Add((className, type, setter with { UsesObsoleteMember = obsoleteMember is not null }));
	}

	MarkupValueModel CreateValue(LibraryMember member)
	{
		var value = MarkupPropertyRules.CreateValue(member.Property, compilation);

		return value with { ParameterName = member.ParameterName ?? value.ParameterName };
	}

	// Every property that the type declares and that Markup has nothing for yet. A row for a member takes its place.
	// An open generic type, typeof(Chart<>), has no members, so it gets no method: calls to one would not compile.
	IEnumerable<LibraryMember> GetWholeTypeMembers(INamedTypeSymbol type, INamespaceSymbol markupNamespace, AttributeData attribute)
	{
		var coverage = new MarkupCoverage(markupNamespace, compilation);

		var properties = type.GetMembers().OfType<IPropertySymbol>()
			.Where(property => MarkupPropertyRules.IsPublicDeclaration(property)
				&& MarkupPropertyRules.CanBeSetWhenShipped(property)
				&& !HasRow(type, property.Name)
				&& !skips.Any(skip => IsSameType(skip.Type, type) && skip.PropertyName == property.Name))
			.ToList();

		foreach (var property in properties)
		{
			ReportHiddenMember(type, property, coverage, attribute);
		}

		return properties.Where(property => FindHiddenMember(type, property.Name) is null)
			.Select(property => new LibraryMember(type, property, MarkupPropertyRules.GetLibraryMethodName(property), null, null, attribute))
			.Where(member => !MarkupPropertyRules.HasMethodOrEvent(type, member.MethodName)
				&& !coverage.IsCovered(member.MethodName, MarkupPropertyRules.GetParameterType(member.Property, compilation), type));
	}

	// Markup's method for the base property sets the hidden property, and the control keeps its own value
	void ReportHiddenMember(INamedTypeSymbol type, IPropertySymbol property, MarkupCoverage coverage, AttributeData attribute)
	{
		if (FindHiddenMember(type, property.Name) is IPropertySymbol hiddenProperty
			&& MarkupPropertyRules.CanBeSet(property)
			&& MarkupPropertyRules.HasPublicBindableField(property)
			&& (coverage.FindMethodForHiddenProperty(hiddenProperty, type) ?? FindRowMethod(hiddenProperty)) is string methodName)
		{
			AddDiagnostic(MarkupDiagnosticIds.HiddenMemberSkipped, attribute, type.Name, property.Name, hiddenProperty.ContainingType.Name, methodName);
		}
	}

	// The methods of the rows aren't in the compilation that the generator reads
	string? FindRowMethod(IPropertySymbol hiddenProperty) => rows
		.Where(row => IsSameType(row.Type, hiddenProperty.ContainingType) && row.PropertyName == hiddenProperty.Name)
		.Select(static row => GetNamedArgument(row.Attribute, "MethodName") ?? row.PropertyName)
		.FirstOrDefault();

	bool HasRow(INamedTypeSymbol type, string propertyName) => rows.Any(row => IsSameType(row.Type, type) && row.PropertyName == propertyName);

	IPropertySymbol? FindProperty(INamedTypeSymbol type, string propertyName, AttributeData attribute)
	{
		var property = type.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault();
		string problem;

		if (type.IsUnboundGenericType)
		{
			problem = "the type is an open generic type";
		}
		else if (property is null or { IsOverride: true })
		{
			problem = GetBaseTypes(type).FirstOrDefault(baseType => baseType.GetMembers(propertyName).Any(static member => member is IPropertySymbol { IsOverride: false })) is INamedTypeSymbol declaringType
				? $"the property is declared on {declaringType.ToDisplayString()}, so the row must name that type"
				: "the type has no such property";
		}
		else if (!MarkupPropertyRules.IsPublicDeclaration(property) || !MarkupPropertyRules.HasUsableSetter(property))
		{
			problem = "the property has no public setter that a method can call";
		}
		else
		{
			return property;
		}

		AddError(attribute, Describe(type, propertyName), problem);
		return null;
	}

	void AddError(AttributeData? attribute, string subject, string problem) => AddDiagnostic(MarkupDiagnosticIds.InvalidLibrarySetup, attribute, subject, problem);

	void AddDiagnostic(string descriptorId, AttributeData? attribute, params string[] messageArguments)
	{
		var reference = attribute?.ApplicationSyntaxReference;

		diagnostics.Add(new(
			descriptorId,
			reference?.SyntaxTree.FilePath ?? "",
			reference?.Span ?? default,
			ImmutableArray.Create(messageArguments)));
	}

	static string Describe(INamedTypeSymbol type, string propertyName) => $"{type.ToDisplayString()}.{propertyName}";

	static bool IsSameType(INamedTypeSymbol first, INamedTypeSymbol second) => SymbolEqualityComparer.Default.Equals(first, second);

	static IEnumerable<INamedTypeSymbol> GetBaseTypes(INamedTypeSymbol type)
	{
		for (var baseType = type.BaseType; baseType is not null && baseType.SpecialType is not SpecialType.System_Object; baseType = baseType.BaseType)
		{
			yield return baseType;
		}
	}

	static ISymbol? FindHiddenMember(INamedTypeSymbol type, string name) => GetBaseTypes(type)
		.SelectMany(baseType => baseType.GetMembers(name))
		.FirstOrDefault(static member => member.DeclaredAccessibility is Accessibility.Public);

	static string? GetNamedArgument(AttributeData attribute, string name) =>
		attribute.NamedArguments.FirstOrDefault(argument => argument.Key == name).Value.Value as string;

	static string? GetObsoleteMessage(ISymbol? symbol) => symbol?.GetAttributes()
		.Where(static attribute => attribute.AttributeClass?.ToDisplayString() is "System.ObsoleteAttribute")
		.Select(static attribute => attribute.ConstructorArguments is [{ Value: string message }, ..] ? message : null)
		.FirstOrDefault();

	sealed record LibraryMember(INamedTypeSymbol Type, IPropertySymbol Property, string MethodName, string? ReceiverName, string? ParameterName, AttributeData Attribute);
}