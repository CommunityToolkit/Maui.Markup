using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// The MarkupAttached rows: methods for attached properties, which call the owner's Set<Name> method
sealed partial class LibraryAnalyzer
{
	const string bindableFieldSuffix = "Property";
	const string ownerSuffix = "Properties";

	readonly List<(INamedTypeSymbol OwnerType, string FieldName, AttributeData Attribute)> attachedRows = [];

	void AddAttachedSetters(List<(string ClassName, INamedTypeSymbol Type, MarkupSetterModel Setter)> setters)
	{
		foreach (var (ownerType, fieldName, attribute) in attachedRows)
		{
			token.ThrowIfCancellationRequested();

			foreach (var setter in CreateAttachedSetters(ownerType, fieldName, attribute))
			{
				setters.Add((ownerType.Name + "Extensions", ownerType, setter));
			}
		}
	}

	IEnumerable<MarkupSetterModel> CreateAttachedSetters(INamedTypeSymbol ownerType, string fieldName, AttributeData attribute)
	{
		if (attribute.ConstructorArguments is not [_, _, { Value: INamedTypeSymbol receiverType }])
		{
			return [];
		}

		if (ownerType.IsUnboundGenericType || receiverType.IsUnboundGenericType)
		{
			return Reject("the row names an open generic type");
		}

		if (ownerType.GetMembers(fieldName).OfType<IFieldSymbol>().FirstOrDefault(static field => field is { IsStatic: true, DeclaredAccessibility: Accessibility.Public }
			&& field.Type.ToDisplayString() is "Microsoft.Maui.Controls.BindableProperty") is not IFieldSymbol field
			|| !fieldName.EndsWith(bindableFieldSuffix, StringComparison.Ordinal))
		{
			return Reject("the type has no public static BindableProperty field with this name that ends in 'Property'");
		}

		var propertyName = fieldName.Substring(0, fieldName.Length - bindableFieldSuffix.Length);
		var setMethodName = "Set" + propertyName;
		var methodName = GetNamedArgument(attribute, "MethodName") ?? GetOwnerPrefix(ownerType) + propertyName;
		var setMethods = ownerType.GetMembers(setMethodName).OfType<IMethodSymbol>()
			.Where(static method => method is { IsStatic: true, IsGenericMethod: false, DeclaredAccessibility: Accessibility.Public, Parameters.Length: 2 })
			.ToList();

		if (setMethods.Count is 0)
		{
			return Reject($"the type has no public static {setMethodName}(target, value) method");
		}

		if (setMethods.FirstOrDefault(method => compilation.HasImplicitConversion(receiverType, method.Parameters[0].Type)) is not IMethodSymbol setMethod)
		{
			return Reject($"{receiverType.ToDisplayString()} can't be passed to {setMethodName}");
		}

		// The analyzers would take the method for the setter of that property
		if (GetBaseTypes(receiverType).Prepend(receiverType).Any(type => type.GetMembers(methodName).OfType<IPropertySymbol>().Any(static property => !property.IsStatic)))
		{
			return Reject($"{receiverType.ToDisplayString()} has a property named {methodName}, so the method needs another name");
		}

		var attributes = MarkupPropertyRules.GetPlatformAttributes(field, setMethod, ownerType, receiverType);
		ISymbol[] symbols = [field, setMethod, ownerType, receiverType];
		var obsoleteSymbol = symbols.FirstOrDefault(static symbol => MarkupPropertyRules.IsObsolete(symbol));

		if (obsoleteSymbol is not null)
		{
			var obsoletion = obsoletions.Where(row => IsSameType(row.Type, ownerType) && (row.PropertyName is null || row.PropertyName == propertyName))
				.Select(static row => row.DiagnosticId)
				.FirstOrDefault();

			if (obsoletion is null)
			{
				return Reject("MAUI has made it obsolete. If the method has shipped, add a MarkupObsoletion row to keep it. If not, remove the row.");
			}

			attributes = attributes.Add(MarkupObsoletionText.CreateAttribute(GetObsoleteMessage(obsoleteSymbol), obsoletion));
		}

		var cref = MarkupPropertyRules.GetCref(ownerType);
		var parameterName = GetNamedArgument(attribute, "ParameterName") ?? MarkupPropertyRules.GetParameterName(propertyName);
		var value = MarkupPropertyRules.CreateValue(propertyName, parameterName, setMethod.Parameters[1], compilation);
		var setter = MarkupPropertyRules.CreateSetter(
			receiverType,
			methodName,
			[value],
			MarkupPropertyRules.CreateSummary(cref, fieldName, GetNamedArgument(attribute, "Description")),
			attributes,
			GetNamedArgument(attribute, "ReceiverName"));

		setter = setter with
		{
			UsesObsoleteMember = obsoleteSymbol is not null,
			Attached = new(MarkupPropertyRules.GetTypeName(ownerType), setMethodName, $"{cref}.{fieldName}")
		};

		var valueType = setMethod.Parameters[1].Type;
		if (MarkupPropertyRules.IsTemplate(valueType))
		{
			return [setter, MarkupPropertyRules.CreateTemplateLambdaSetter(setter, valueType)];
		}

		// The receiver counts here, not the owner, because the receiver holds the value and has to hear of a new theme
		if (MarkupPropertyRules.IsColorOrBrush(valueType) && MarkupPropertyRules.IsElement(receiverType))
		{
			var lightDarkSetter = MarkupPropertyRules.CreateLightDarkSetter(receiverType, methodName, $"{MarkupPropertyRules.GetTypeName(ownerType)}.{fieldName}", $"{cref}.{fieldName}", value, attributes, GetNamedArgument(attribute, "ReceiverName"));
			return [setter, lightDarkSetter with { UsesObsoleteMember = setter.UsesObsoleteMember }];
		}

		return [setter];

		MarkupSetterModel[] Reject(string problem)
		{
			AddError(attribute, Describe(ownerType, fieldName), problem);
			return [];
		}
	}

	// HandlerProperties.DisconnectPolicy becomes HandlerDisconnectPolicy, as the shipped SemanticDescription did
	static string GetOwnerPrefix(INamedTypeSymbol ownerType)
		=> ownerType.Name.EndsWith(ownerSuffix, StringComparison.Ordinal) ? ownerType.Name.Substring(0, ownerType.Name.Length - ownerSuffix.Length) : ownerType.Name;
}