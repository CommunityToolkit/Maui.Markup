using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class MarkupPropertyRules
{
	public const string CommandSuffix = "Command";
	public const string CommandParameterSuffix = "Parameter";

	static readonly SymbolDisplayFormat annotatedTypeNameFormat = SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

	public static bool IsPublicDeclaration(IPropertySymbol property) => property is { Name.Length: > 0, DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false, IsOverride: false };

	// A delegate-typed property is left out because `control.Property(value)` would invoke the delegate
	public static bool HasUsableSetter(IPropertySymbol property) =>
		property is { SetMethod: { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false }, Type.TypeKind: not (TypeKind.Delegate or TypeKind.Pointer or TypeKind.FunctionPointer) };

	public static bool CanBeSet(IPropertySymbol property) =>
		HasUsableSetter(property)
		&& !IsObsolete(property)
		&& !IsNeverBrowsable(property)
		&& !IsUnusableType(property.Type);

	// CommunityToolkit.Maui's generator adds the field of a [BindableProperty] partial property, which this compilation can't see yet
	public static bool HasPublicBindableField(IPropertySymbol property) =>
		property.ContainingType.GetMembers(property.Name + "Property").OfType<IFieldSymbol>()
			.Any(static field => field is { IsStatic: true, DeclaredAccessibility: Accessibility.Public } && !IsObsoleteError(field) && field.Type.ToDisplayString() is "Microsoft.Maui.Controls.BindableProperty")
		|| (property is { IsPartialDefinition: true, SetMethod.DeclaredAccessibility: Accessibility.Public }
			&& property.GetAttributes().Any(static attribute => IsAttribute(attribute, "CommunityToolkit.Maui", "BindablePropertyAttribute")));

	// Library mode only: apps always get the property's own name
	public static string GetLibraryMethodName(IPropertySymbol property) => property.Name switch
	{
		"HeightRequest" => "Height",
		"WidthRequest" => "Width",
		"MinimumHeightRequest" => "MinHeight",
		"MinimumWidthRequest" => "MinWidth",
		"MaximumHeightRequest" => "MaxHeight",
		"MaximumWidthRequest" => "MaxWidth",
		"MinimumHeight" when IsMauiWindow(property.ContainingType) => "MinHeight",
		"MinimumWidth" when IsMauiWindow(property.ContainingType) => "MinWidth",
		"MaximumHeight" when IsMauiWindow(property.ContainingType) => "MaxHeight",
		"MaximumWidth" when IsMauiWindow(property.ContainingType) => "MaxWidth",
		_ => property.Name
	};

	public static bool IsCommand(IPropertySymbol property) =>
		property.Name.EndsWith(CommandSuffix, StringComparison.Ordinal) && property.Type.ToDisplayString() is "System.Windows.Input.ICommand" or "System.Windows.Input.ICommand?";

	public static string CreatePairSummary(string crefTypeName, string commandName, string parameterName) =>
		$"Sets <see cref=\"{crefTypeName}.{commandName}\"/> and <see cref=\"{crefTypeName}.{parameterName}\"/>. The parameter is set first, so <c>CanExecute</c> never runs without it.";

	// `control.Name(value)` would call the type's own member
	public static bool HasMethodOrEvent(INamedTypeSymbol type, string name)
	{
		for (var declaringType = type; declaringType is not null; declaringType = declaringType.BaseType)
		{
			if (declaringType.GetMembers(name).Any(static member => member is { IsStatic: false, DeclaredAccessibility: not Accessibility.Private } and (IMethodSymbol { MethodKind: MethodKind.Ordinary } or IEventSymbol)))
			{
				return true;
			}
		}

		return false;
	}

	public static bool IsObsolete(ISymbol symbol) => symbol.GetAttributes().Any(static attribute => IsAttribute(attribute, "System", "ObsoleteAttribute"));

	// MAUI can obsolete only the setter, which is the one member that a Markup method calls
	public static bool IsObsolete(IPropertySymbol property) =>
		IsObsolete((ISymbol)property) || (property.SetMethod is IMethodSymbol setMethod && IsObsolete(setMethod));

	public static bool IsObsoleteError(IPropertySymbol property) =>
		IsObsoleteError((ISymbol)property) || (property.SetMethod is IMethodSymbol setMethod && IsObsoleteError(setMethod));

	public static string GetParameterName(string memberName) => char.ToLowerInvariant(memberName[0]) + memberName.Substring(1);

	public static string GetTypeName(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

	// A cref can't name a constructed type: DataGridBase<string> is written DataGridBase{T}
	public static string GetCref(INamedTypeSymbol type) => GetTypeName(type.OriginalDefinition).Replace('<', '{').Replace('>', '}');

	public static ITypeSymbol GetParameterType(IPropertySymbol property, Compilation compilation) => GetParameterType(property.Type, compilation);

	// For a property that has a one-value method. MAUI's AppThemeBinding sets a BindableProperty, and only an Element can hear of a new theme: SearchHandler, which isn't one, would keep the old color.
	public static bool CanHaveLightDarkSetter(IPropertySymbol property) =>
		IsColorOrBrush(property.Type)
		&& HasPublicBindableField(property)
		&& IsElement(property.ContainingType);

	public static bool IsColorOrBrush(ITypeSymbol type) => GetTypeName(type) is "global::Microsoft.Maui.Graphics.Color" or "global::Microsoft.Maui.Controls.Brush";

	public static bool IsElement(INamedTypeSymbol type)
	{
		for (var baseType = type; baseType is not null; baseType = baseType.BaseType)
		{
			if (baseType.ToDisplayString() is "Microsoft.Maui.Controls.Element")
			{
				return true;
			}
		}

		return false;
	}

	// The summary of a property says what the property is, so the method's summary says that it sets it
	public static string CreateSummary(string crefTypeName, string propertyName, string? propertyDescription)
	{
		var target = $"<see cref=\"{crefTypeName}.{MarkupEmitter.EscapeKeyword(propertyName)}\"/>";
		var description = (propertyDescription ?? "").Replace("This is a bindable property.", "").Trim();

		if (description.Length is 0)
		{
			return $"Sets {target}.";
		}

		foreach (var getterAndSetter in new[] { "Gets or sets ", "Gets or set " })
		{
			if (description.StartsWith(getterAndSetter, StringComparison.Ordinal))
			{
				return $"Sets {target}: {description.Substring(getterAndSetter.Length)}";
			}
		}

		return $"Sets {target}. {description}";
	}

	public static MarkupValueModel CreateValue(IPropertySymbol property, Compilation compilation) =>
		CreateValue(property.Name, GetParameterName(property.Name), property.Type, AllowsNull(property), compilation);

	/// <summary>The value of an attached property, from the value parameter of its Set method.</summary>
	public static MarkupValueModel CreateValue(string propertyName, string parameterName, IParameterSymbol setMethodValue, Compilation compilation) =>
		CreateValue(propertyName, parameterName, setMethodValue.Type, AllowsNull(setMethodValue.GetAttributes()), compilation);

	public static MarkupSetterModel CreateSetter(INamedTypeSymbol declaringType, string methodName, ImmutableArray<MarkupValueModel> values, string summary, ImmutableArray<string> copiedAttributes, string? shippedReceiverName = null)
	{
		var receiverName = shippedReceiverName ?? GetParameterName(declaringType.Name);
		if (shippedReceiverName is null && values.Any(value => value.ParameterName == receiverName))
		{
			receiverName += "Control";
		}

		return new(
			methodName,
			GetTypeName(declaringType),
			GetCref(declaringType),
			declaringType.IsSealed ? null : "T" + declaringType.Name,
			receiverName,
			summary,
			copiedAttributes,
			values,
			ImmutableArray<HidingTypeModel>.Empty);
	}

	public static bool IsTemplate(ITypeSymbol type) => GetTypeName(type) is "global::Microsoft.Maui.Controls.DataTemplate" or "global::Microsoft.Maui.Controls.ControlTemplate";

	// MAUI's template constructors take the same Func<object>. The lower priority keeps `ItemTemplate(null)` on the method that takes a template.
	public static MarkupSetterModel CreateTemplateLambdaSetter(MarkupSetterModel setter, ITypeSymbol templateType) => setter with
	{
		CopiedAttributes = setter.CopiedAttributes.AsImmutableArray().Add("[global::System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]"),
		Values = ImmutableArray.Create(new MarkupValueModel(setter.Values.AsImmutableArray().Single().PropertyName, "loadTemplate", "global::System.Func<object>", null, GetTypeName(templateType)))
	};

	public static MarkupSetterModel CreateLightDarkSetter(INamedTypeSymbol declaringType, string methodName, IPropertySymbol property, MarkupValueModel value, ImmutableArray<string> copiedAttributes, string? shippedReceiverName = null) =>
		CreateLightDarkSetter(
			declaringType,
			methodName,
			$"{GetTypeName(declaringType)}.{property.Name}Property",
			$"{GetCref(declaringType)}.{MarkupEmitter.EscapeKeyword(property.Name)}",
			value,
			copiedAttributes,
			shippedReceiverName);

	public static MarkupSetterModel CreateLightDarkSetter(INamedTypeSymbol receiverType, string methodName, string bindableProperty, string propertyCref, MarkupValueModel value, ImmutableArray<string> copiedAttributes, string? shippedReceiverName = null)
	{
		var setter = CreateSetter(
			receiverType,
			methodName,
			[value with { ParameterName = "light" }, value with { ParameterName = "dark" }],
			$"Sets <see cref=\"{propertyCref}\"/> to <paramref name=\"light\"/> in the light theme and to <paramref name=\"dark\"/> in the dark theme. The value changes when the app's theme changes.",
			copiedAttributes,
			shippedReceiverName);

		return setter with { ThemedBindableProperty = bindableProperty };
	}

	public static ImmutableArray<string> GetPlatformAttributes(params ISymbol[] symbols) =>
	[
		.. symbols.SelectMany(static symbol => symbol.GetAttributes())
			.Where(static attribute => IsAttribute(attribute, "System.Runtime.Versioning", "SupportedOSPlatformAttribute") || IsAttribute(attribute, "System.Runtime.Versioning", "UnsupportedOSPlatformAttribute"))
			.Select(static attribute => $"[{attribute.AttributeClass?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}({string.Join(", ", attribute.ConstructorArguments.Select(static argument => argument.Value is string text ? SymbolDisplay.FormatLiteral(text, true) : "null"))})]")
			.Distinct(StringComparer.Ordinal)
	];

	public static bool IsUnusableType(ITypeSymbol type) => type switch
	{
		IArrayTypeSymbol array => IsUnusableType(array.ElementType),
		INamedTypeSymbol namedType => IsObsoleteError(namedType)
			|| namedType.TypeArguments.Any(IsUnusableType)
			|| (namedType.ContainingType is INamedTypeSymbol containingType && IsUnusableType(containingType)),
		_ => false
	};

	public static bool IsNeverBrowsable(ISymbol symbol) => symbol.GetAttributes().Any(static attribute =>
		IsAttribute(attribute, "System.ComponentModel", "EditorBrowsableAttribute") && attribute.ConstructorArguments is [{ Value: 1 }]);

	static ITypeSymbol GetParameterType(ITypeSymbol valueType, Compilation compilation) =>
		valueType.SpecialType is SpecialType.System_Single ? compilation.GetSpecialType(SpecialType.System_Double) : valueType;

	static MarkupValueModel CreateValue(string propertyName, string parameterName, ITypeSymbol valueType, bool allowsNull, Compilation compilation)
	{
		var parameterType = GetParameterType(valueType, compilation);

		// Code without nullable annotations doesn't say that null is rejected
		if (parameterType.IsReferenceType && (parameterType.NullableAnnotation is NullableAnnotation.None || allowsNull))
		{
			parameterType = parameterType.WithNullableAnnotation(NullableAnnotation.Annotated);
		}

		return new(
			propertyName,
			parameterName,
			parameterType.ToDisplayString(annotatedTypeNameFormat),
			valueType.SpecialType is SpecialType.System_Single ? "float" : null);
	}

	static bool IsAttribute(AttributeData attribute, string namespaceName, string typeName) =>
		attribute.AttributeClass is INamedTypeSymbol attributeClass && attributeClass.Name == typeName && attributeClass.ContainingNamespace.ToDisplayString() == namespaceName;

	// The compiler writes a property's [AllowNull] to its setter's parameter, so a control from a package has it only there
	static bool AllowsNull(IPropertySymbol property) => AllowsNull(property.GetAttributes().Concat(property.SetMethod?.Parameters.Last().GetAttributes() ?? []));

	static bool AllowsNull(IEnumerable<AttributeData> attributes) =>
		attributes.Any(static attribute => IsAttribute(attribute, "System.Diagnostics.CodeAnalysis", "AllowNullAttribute"));

	static bool IsMauiWindow(INamedTypeSymbol type) => type.Name is "Window" && type.ContainingNamespace.ToDisplayString() is "Microsoft.Maui.Controls";

	// [Obsolete(error: true)] is an error that the generated file's #pragma can't suppress
	static bool IsObsoleteError(ISymbol symbol) => symbol.GetAttributes()
		.Any(static attribute => IsAttribute(attribute, "System", "ObsoleteAttribute") && attribute.ConstructorArguments is [_, { Value: true }]);
}