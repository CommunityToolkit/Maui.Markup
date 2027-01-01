namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// Only strings, booleans, numbers and EquatableArray<T>: a symbol or syntax node here would keep old compilations alive and defeat caching
sealed record MarkupClassModel(string ClassName, string Accessibility, string DeclaringTypeName, string CrefTypeName, bool NeedsClassDocumentation, EquatableArray<MarkupSetterModel> Setters);

// ThemedBindableProperty: for a (light, dark) method, the C# expression of the BindableProperty that it sets. An attached property's owner is another type than the receiver.
sealed record MarkupSetterModel(string MethodName, string DeclaringTypeName, string CrefTypeName, string? TypeParameterName, string ReceiverName, string Summary, EquatableArray<string> CopiedAttributes, EquatableArray<MarkupValueModel> Values, EquatableArray<HidingTypeModel> HidingTypes, bool UsesObsoleteMember = false, string? ThemedBindableProperty = null)
{
	public AttachedPropertyModel? Attached { get; init; }
}

// The method calls {OwnerTypeName}.{SetMethodName}(receiver, value)
sealed record AttachedPropertyModel(string OwnerTypeName, string SetMethodName, string FieldCref);

// InheritanceDepth puts the most derived control first in the type tests
sealed record HidingTypeModel(string TypeName, int InheritanceDepth);

// TemplateTypeName is set when the parameter is a lambda that creates the content of a new template of that type
sealed record MarkupValueModel(string PropertyName, string ParameterName, string ParameterTypeName, string? CastTypeName, string? TemplateTypeName = null, bool NeedsNullForgiving = false);

sealed record TextAlignmentTypeModel(string TypeName, string FullTypeName, string CrefTypeName, bool IsSealed, string HorizontalCrefTypeName, string VerticalCrefTypeName, bool NeedsClassDocumentation, EquatableArray<string> CopiedAttributes);

// An app's own ITextAlignment control. Name is the last part of its class names: the simple name, or FullIdentifier when several controls have that simple name.
sealed record AppTextAlignmentModel(string Name, string FullIdentifier, string Accessibility, string FullTypeName, bool IsSealed, EquatableArray<string> TypeParameterNames, string Constraints, bool CanSetHorizontal, bool CanSetVertical);

sealed record ControlContribution(string DeclaringTypeName, string CrefTypeName, string ClassName, EquatableArray<MarkupMemberModel> Members);

// IsBlocked: on this control, a method with this name would be ambiguous or would set another property
sealed record MarkupMemberModel(MarkupSetterModel Setter, bool IsBlocked);

// ReflectionName is null when it isn't known at build time
sealed record MarkupRegistrationModel(string DeclaringTypeName, string Identifier, string? ReflectionName, bool CanBeRenamed, string PropertyName);

sealed record MarkupDiagnosticModel(string DescriptorId, EquatableArray<string> MessageArguments);