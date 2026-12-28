using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record LibraryModel(EquatableArray<MarkupClassModel> Classes, EquatableArray<TextAlignmentTypeModel> TextAlignmentTypes, EquatableArray<EventTypeModel> EventTypes, EquatableArray<DiagnosticInfo> Diagnostics);

sealed partial class LibraryAnalyzer
{
	const string markupNamespaceName = "CommunityToolkit.Maui.Markup";

	readonly Compilation compilation;
	readonly CancellationToken token;

	readonly List<(INamedTypeSymbol Type, string PropertyName, AttributeData Attribute)> rows = [];
	readonly List<(INamedTypeSymbol Type, AttributeData Attribute)> wholeTypes = [];
	readonly List<(INamedTypeSymbol Type, string PropertyName)> skips = [];
	readonly List<(INamedTypeSymbol Type, string? PropertyName, string DiagnosticId)> obsoletions = [];
	readonly List<(INamedTypeSymbol Type, string EventName, AttributeData Attribute)> eventRows = [];
	readonly HashSet<string> documentedClasses = new(StringComparer.Ordinal);
	readonly List<DiagnosticInfo> diagnostics = [];

	MarkupCoverage? coverage;
	AttributeData? textAlignmentRow;
	bool hasEventsRow;

	LibraryAnalyzer(Compilation compilation, CancellationToken token)
	{
		this.compilation = compilation;
		this.token = token;
		ReadAttributes();
	}

	public static LibraryModel Analyze(Compilation compilation, MauiDocumentation? documentation, CancellationToken token)
	{
		var analyzer = new LibraryAnalyzer(compilation, token);
		var classes = ImmutableArray<MarkupClassModel>.Empty;

		if (analyzer.rows.Count > 0 || analyzer.wholeTypes.Count > 0 || analyzer.attachedRows.Count > 0)
		{
			if (documentation is null)
			{
				analyzer.AddError(null, "Every method", "Microsoft.Maui.Controls.xml isn't in AdditionalFiles");
			}
			else
			{
				classes = analyzer.CreateClasses(documentation);
			}
		}

		var textAlignmentTypes = analyzer.CreateTextAlignmentTypes();
		var eventTypes = analyzer.CreateEventTypes();

		// The one-value and the (light, dark) method of a property report the same problem
		return new(classes, textAlignmentTypes, eventTypes, analyzer.diagnostics.Distinct().ToImmutableArray());
	}

	void ReadAttributes()
	{
		foreach (var attribute in compilation.Assembly.GetAttributes())
		{
			if (attribute.AttributeClass?.ContainingNamespace.ToDisplayString() is not markupNamespaceName)
			{
				continue;
			}

			coverage ??= new MarkupCoverage(attribute.AttributeClass.ContainingNamespace, compilation);

			if (attribute.AttributeClass.Name is "MarkupTextAlignmentAttribute")
			{
				textAlignmentRow = attribute;
				continue;
			}

			if (attribute.AttributeClass.Name is "MarkupEventsAttribute")
			{
				hasEventsRow = true;
				continue;
			}

			if (attribute.ConstructorArguments is not [{ Value: INamedTypeSymbol type }, ..] arguments)
			{
				continue;
			}

			// The second argument is a property or event name, except on MarkupObsoletion, where it is the diagnostic id
			var secondArgument = arguments.Length > 1 ? arguments[1].Value as string : null;

			switch (attribute.AttributeClass.Name)
			{
				case "MarkupAttachedAttribute" when secondArgument is not null:
					attachedRows.Add((type, secondArgument, attribute));
					break;
				case "MarkupSetterAttribute" when secondArgument is not null:
					rows.Add((type, secondArgument, attribute));
					break;
				case "MarkupSkipAttribute" when secondArgument is not null:
					skips.Add((type, secondArgument));
					break;
				case "MarkupObsoletionAttribute" when secondArgument is not null:
					obsoletions.Add((type, GetNamedArgument(attribute, "PropertyName"), secondArgument));
					break;
				case "MarkupEventAttribute" when secondArgument is not null:
					eventRows.Add((type, secondArgument, attribute));
					break;
				case "GenerateMarkupExtensionsAttribute":
					wholeTypes.Add((type, attribute));
					break;
			}
		}
	}

	ImmutableArray<MarkupClassModel> CreateClasses(MauiDocumentation documentation)
	{
		var members = new List<LibraryMember>();

		foreach (var (type, attribute) in wholeTypes)
		{
			members.AddRange(GetWholeTypeMembers(type, attribute));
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
			AddSetter(setters, member, summary, member);

			if (MarkupPropertyRules.IsCommand(member.Property)
				&& members.FirstOrDefault(other => IsSameType(other.Type, member.Type) && other.Property.Name == member.Property.Name + MarkupPropertyRules.CommandParameterSuffix) is LibraryMember parameter)
			{
				AddSetter(setters, member, MarkupPropertyRules.CreatePairSummary(cref, member.Property.Name, parameter.Property.Name), member, parameter);
			}
		}

		AddAttachedSetters(setters);

		// By property, so that one named by a row, its whole type and a hand-written setter gets one method. The row comes first, because it has the shipped names.
		foreach (var member in members.Concat(GetMembersOfHandWrittenSetters())
			.Where(static member => MarkupPropertyRules.CanHaveLightDarkSetter(member.Property))
			.GroupBy(static member => member.Property, SymbolEqualityComparer.Default)
			.Select(static group => group.First()))
		{
			AddLightDarkSetter(setters, member);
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
					NeedsClassDocumentation(group.Key),
					group.Select(static setter => setter.Setter)
						.OrderBy(static setter => setter.MethodName, StringComparer.Ordinal)
						.ThenBy(static setter => setter.Values.AsImmutableArray().Length)
						.ThenBy(static setter => setter.DeclaringTypeName, StringComparer.Ordinal)
						.ToImmutableArray()))
		];
	}

	// Markup's own TextColor(color) and PlaceholderColor(color) set the property of every type that implements their interface
	IEnumerable<LibraryMember> GetMembersOfHandWrittenSetters()
	{
		if (coverage is null || FindMauiControls() is not IAssemblySymbol mauiControls)
		{
			return [];
		}

		return from type in GetPublicClasses(mauiControls.GlobalNamespace)
			   where !type.IsGenericType
			   from property in type.GetMembers().OfType<IPropertySymbol>()
			   where MarkupPropertyRules.CanHaveLightDarkSetter(property)
				   && CanHaveSetter(type, property)
				   && FindHiddenMember(type, property.Name) is null
				   && coverage.IsCovered(property.Name, property.Type, type)
			   select new LibraryMember(type, property, property.Name, null, null, null, coverage.AcceptsNull(property.Name, property.Type, type));
	}

	IAssemblySymbol? FindMauiControls() => compilation.SourceModule.ReferencedAssemblySymbols.FirstOrDefault(static assembly => assembly.Name is "Microsoft.Maui.Controls");

	// Every MAUI control that implements ITextAlignment and whose base type doesn't, so that a new one is found.
	// SearchHandler implements only ITextAlignmentElement.
	ImmutableArray<TextAlignmentTypeModel> CreateTextAlignmentTypes()
	{
		if (textAlignmentRow is null
			|| compilation.GetTypeByMetadataName("Microsoft.Maui.ITextAlignment") is not INamedTypeSymbol textAlignment
			|| FindMauiControls() is not IAssemblySymbol mauiControls)
		{
			return ImmutableArray<TextAlignmentTypeModel>.Empty;
		}

		var textAlignmentElement = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.ITextAlignmentElement");
		var types = new List<TextAlignmentTypeModel>();

		foreach (var type in GetPublicClasses(mauiControls.GlobalNamespace)
			.Where(type => HasTextAlignment(type) && !(type.BaseType is INamedTypeSymbol baseType && HasTextAlignment(baseType)))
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

			types.Add(new(
				type.Name,
				MarkupPropertyRules.GetTypeName(type),
				MarkupPropertyRules.GetCref(type),
				type.IsSealed,
				GetDeclaringCref(type, "HorizontalTextAlignment"),
				GetDeclaringCref(type, "VerticalTextAlignment"),
				NeedsClassDocumentation(type.Name + "Extensions"),
				attributes));
		}

		return types.ToImmutableArray();

		bool HasTextAlignment(INamedTypeSymbol type) => Implements(type, textAlignment) || (textAlignmentElement is not null && Implements(type, textAlignmentElement));
	}

	// Every event of MAUI's bindable types, so that a new one is found
	ImmutableArray<EventTypeModel> CreateEventTypes()
	{
		var types = GetEventTypes().Where(static type => GetPublicEvents(type).Any()).ToList();

		foreach (var (type, eventName, attribute) in eventRows.Where(row => !types.Any(type => IsSameType(type, row.Type)) || !GetPublicEvents(row.Type).Any(eventSymbol => eventSymbol.Name == row.EventName)))
		{
			AddError(attribute, Describe(type, eventName), "the row must name an event that Markup generates methods for, and the type that declares it");
		}

		return
		[
			.. types.Select(type => new EventTypeModel(
				type.Name,
				MarkupPropertyRules.GetTypeName(type),
				MarkupPropertyRules.GetCref(type),
				type.IsSealed ? null : "T" + type.Name,
				MarkupPropertyRules.GetParameterName(type.Name),
				NeedsClassDocumentation(type.Name + "Extensions"),
				GetPublicEvents(type).Select(eventSymbol => CreateEvent(type, eventSymbol)).ToImmutableArray()))
		];
	}

	IEnumerable<INamedTypeSymbol> GetEventTypes()
	{
		if (!hasEventsRow
			|| compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.BindableObject") is not INamedTypeSymbol bindableObject
			|| compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.IGestureRecognizer") is not INamedTypeSymbol gestureRecognizer)
		{
			return [];
		}

		// The base types, because a method can't take MultiPage<T>, only the MultiPage<Page> that TabbedPage derives from.
		// MAUI raises a gesture recognizer's events with the view as the sender, so they need methods of their own (#577).
		return GetPublicClasses(bindableObject.ContainingAssembly.GlobalNamespace)
			.Where(static type => !type.IsGenericType && !MarkupPropertyRules.IsObsolete(type))
			.SelectMany(static type => GetBaseTypes(type).Prepend(type))
			.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
			.Where(type => GetBaseTypes(type).Prepend(type).Contains(bindableObject, SymbolEqualityComparer.Default)
				&& HasWidestTypeArguments(type)
				&& !Implements(type, gestureRecognizer)
				&& !MarkupPropertyRules.IsObsolete(type))
			.OrderBy(static type => type.Name, StringComparer.Ordinal);
	}

	// MAUI has a TableSectionBase<Cell> and a TableSectionBase<TableSection>, and one class can't have the same method for both
	static bool HasWidestTypeArguments(INamedTypeSymbol type) =>
		type.TypeParameters.Zip(type.TypeArguments, static (parameter, argument) => parameter.ConstraintTypes.Contains(argument, SymbolEqualityComparer.Default)).All(static isConstraint => isConstraint);

	EventModel CreateEvent(INamedTypeSymbol type, IEventSymbol eventSymbol)
	{
		var argsType = GetArgsType(eventSymbol) ?? throw new InvalidOperationException($"{eventSymbol} has no event args");
		var row = eventRows.FirstOrDefault(row => IsSameType(row.Type, type) && row.EventName == eventSymbol.Name).Attribute;

		return new(
			eventSymbol.Name,
			MarkupPropertyRules.GetTypeName(argsType),
			HasData(argsType),
			row?.NamedArguments.Any(static argument => argument is { Key: "HasAsyncMethods", Value.Value: false }) is not true,
			row?.NamedArguments.Any(static argument => argument is { Key: "IsWeak", Value.Value: true }) is true,
			row is null ? null : GetNamedArgument(row, "Remarks"),
			MarkupPropertyRules.GetPlatformAttributes(eventSymbol, type));
	}

	static IEnumerable<IEventSymbol> GetPublicEvents(INamedTypeSymbol type) => type.GetMembers().OfType<IEventSymbol>()
		.Where(static eventSymbol => eventSymbol is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsOverride: false }
			&& GetArgsType(eventSymbol) is not null
			&& !MarkupPropertyRules.IsObsolete(eventSymbol)
			&& !MarkupPropertyRules.IsNeverBrowsable(eventSymbol))
		.OrderBy(static eventSymbol => eventSymbol.Name, StringComparer.Ordinal);

	static ITypeSymbol? GetArgsType(IEventSymbol eventSymbol) =>
		eventSymbol.Type is INamedTypeSymbol { DelegateInvokeMethod: { ReturnsVoid: true, Parameters: [{ Type.SpecialType: SpecialType.System_Object }, IParameterSymbol args] } } ? args.Type : null;

	static bool HasData(ITypeSymbol argsType)
	{
		for (var type = argsType; type is not null; type = type.BaseType)
		{
			if (type.GetMembers().Any(static member => member is IPropertySymbol { DeclaredAccessibility: Accessibility.Public, IsStatic: false }))
			{
				return true;
			}
		}

		return false;
	}

	// A class can have parts in several files, and only one of them may document it
	bool NeedsClassDocumentation(string className) =>
		compilation.Assembly.GetTypeByMetadataName($"{markupNamespaceName}.{className}") is null && documentedClasses.Add(className);

	// A cref doesn't find an inherited member through the derived type
	static string GetDeclaringCref(INamedTypeSymbol type, string propertyName) => MarkupPropertyRules.GetCref(
		GetBaseTypes(type).Prepend(type).FirstOrDefault(declaringType => !declaringType.GetMembers(propertyName).IsEmpty) ?? type);

	static bool Implements(INamedTypeSymbol type, INamedTypeSymbol interfaceType) => type.AllInterfaces.Contains(interfaceType, SymbolEqualityComparer.Default);

	static IEnumerable<INamedTypeSymbol> GetPublicClasses(INamespaceSymbol namespaceSymbol) => namespaceSymbol.GetTypeMembers()
		.Where(static type => type is { TypeKind: TypeKind.Class, DeclaredAccessibility: Accessibility.Public })
		.Concat(namespaceSymbol.GetNamespaceMembers().SelectMany(GetPublicClasses));

	// The names come from the member that the method is named after; each value has the names of its own member
	void AddSetter(List<(string ClassName, INamedTypeSymbol Type, MarkupSetterModel Setter)> setters, LibraryMember member, string summary, params LibraryMember[] values)
	{
		if (TryCreateAttributes(member, values, out var attributes, out var usesObsoleteMember))
		{
			var setter = MarkupPropertyRules.CreateSetter(
				member.Type,
				member.MethodName,
				[.. values.Select(CreateValue)],
				summary,
				attributes,
				member.ReceiverName);

			setter = setter with { UsesObsoleteMember = usesObsoleteMember };
			setters.Add((member.Type.Name + "Extensions", member.Type, setter));

			if (values is [LibraryMember { Property: IPropertySymbol property }] && MarkupPropertyRules.IsTemplate(property.Type))
			{
				setters.Add((member.Type.Name + "Extensions", member.Type, MarkupPropertyRules.CreateTemplateLambdaSetter(setter, property.Type)));
			}
		}
	}

	void AddLightDarkSetter(List<(string ClassName, INamedTypeSymbol Type, MarkupSetterModel Setter)> setters, LibraryMember member)
	{
		if (TryCreateAttributes(member, [member], out var attributes, out var usesObsoleteMember))
		{
			var setter = MarkupPropertyRules.CreateLightDarkSetter(member.Type, member.MethodName, member.Property, CreateValue(member), attributes, member.ReceiverName);
			setters.Add((member.Type.Name + "Extensions", member.Type, setter with { UsesObsoleteMember = usesObsoleteMember }));
		}
	}

	// False when MAUI has made a member obsolete and no row says what to do with its method
	bool TryCreateAttributes(LibraryMember member, LibraryMember[] values, out ImmutableArray<string> attributes, out bool usesObsoleteMember)
	{
		var type = member.Type;
		attributes = MarkupPropertyRules.GetPlatformAttributes([.. values.Select(static value => value.Property), type]);
		var obsoleteMember = values.FirstOrDefault(value => MarkupPropertyRules.IsObsolete(value.Property) || MarkupPropertyRules.IsObsolete(type));
		usesObsoleteMember = obsoleteMember is not null;

		if (obsoleteMember is not null)
		{
			var propertyName = obsoleteMember.Property.Name;
			var obsoletion = obsoletions.Where(row => IsSameType(row.Type, type) && (row.PropertyName is null || row.PropertyName == propertyName))
				.Select(static row => row.DiagnosticId)
				.FirstOrDefault();

			if (obsoletion is null)
			{
				AddError(member.Attribute, Describe(type, propertyName), "MAUI has made it obsolete. If the method has shipped, add a MarkupObsoletion row to keep it. If not, remove its MarkupSetter row or add a MarkupSkip row.");
				return false;
			}

			var message = GetObsoleteMessage(obsoleteMember.Property) ?? GetObsoleteMessage(obsoleteMember.Property.SetMethod) ?? GetObsoleteMessage(type);
			attributes = attributes.Add(MarkupObsoletionText.CreateAttribute(message, obsoletion));
		}

		return true;
	}

	MarkupValueModel CreateValue(LibraryMember member)
	{
		var value = MarkupPropertyRules.CreateValue(member.Property, compilation);
		value = value with
		{
			ParameterName = member.ParameterName ?? value.ParameterName,
			ParameterTypeName = member.AcceptsNull ? value.ParameterTypeName : MarkupPropertyRules.GetTypeName(member.Property.Type)
		};

		// Without a row, the setter is hand-written, and its own parameter says whether null works
		var allowsNull = member.Attribute is AttributeData attribute ? AllowsNull(attribute) : member.AcceptsNull;

		return allowsNull
			? value with { ParameterTypeName = value.ParameterTypeName.TrimEnd('?') + "?", NeedsNullForgiving = true }
			: value;
	}

	// Every property that the type declares and that Markup has nothing for yet. A row for a member takes its place.
	// An open generic type, typeof(Chart<>), has no members, so it gets no method: calls to one would not compile.
	IEnumerable<LibraryMember> GetWholeTypeMembers(INamedTypeSymbol type, AttributeData attribute)
	{
		var properties = type.GetMembers().OfType<IPropertySymbol>()
			.Where(property => CanHaveSetter(type, property) && !HasRow(type, property.Name))
			.ToList();

		return properties.Where(property => FindHiddenMember(type, property.Name) is null)
			.Select(property => new LibraryMember(type, property, MarkupPropertyRules.GetLibraryMethodName(property), null, null, attribute))
			.Where(member => !MarkupPropertyRules.HasMethodOrEvent(type, member.MethodName)
				&& coverage?.IsCovered(member.MethodName, MarkupPropertyRules.GetParameterType(member.Property, compilation), type) is not true);
	}

	// An obsolete property is included even when MAUI hides it from IntelliSense, because its method may have shipped
	bool CanHaveSetter(INamedTypeSymbol type, IPropertySymbol property) =>
		MarkupPropertyRules.IsPublicDeclaration(property)
		&& MarkupPropertyRules.HasUsableSetter(property)
		&& (MarkupPropertyRules.IsObsolete(property) || MarkupPropertyRules.CanBeSet(property))
		&& !skips.Any(skip => IsSameType(skip.Type, type) && skip.PropertyName == property.Name);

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

	void AddError(AttributeData? attribute, string subject, string problem)
	{
		var reference = attribute?.ApplicationSyntaxReference;

		diagnostics.Add(new(
			MarkupDiagnosticIds.InvalidLibrarySetup,
			reference?.SyntaxTree.FilePath ?? "",
			reference?.Span ?? default,
			ImmutableArray.Create(subject, problem)));
	}

	static string Describe(INamedTypeSymbol type, string memberName) => $"{type.ToDisplayString()}.{memberName}";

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

	static bool AllowsNull(AttributeData attribute) => attribute.NamedArguments.Any(static argument => argument is { Key: "AllowsNull", Value.Value: true });

	static string? GetNamedArgument(AttributeData? attribute, string name) =>
		attribute?.NamedArguments.FirstOrDefault(argument => argument.Key == name).Value.Value as string;

	static string? GetObsoleteMessage(ISymbol? symbol) => symbol?.GetAttributes()
		.Where(static attribute => attribute.AttributeClass?.ToDisplayString() is "System.ObsoleteAttribute")
		.Select(static attribute => attribute.ConstructorArguments is [{ Value: string message }, ..] ? message : null)
		.FirstOrDefault();

	sealed record LibraryMember(INamedTypeSymbol Type, IPropertySymbol Property, string MethodName, string? ReceiverName, string? ParameterName, AttributeData? Attribute, bool AcceptsNull = true);
}