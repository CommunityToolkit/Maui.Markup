using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

// The attributes of MarkupSetters.cs. [Conditional] keeps their uses out of the DLL, because only the generator reads them, from source.

[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
sealed class MarkupSetterAttribute(Type declaringType, string propertyName) : Attribute
{
	public Type DeclaringType { get; } = declaringType;

	public string PropertyName { get; } = propertyName;

	public string? MethodName { get; init; }

	public string? ReceiverName { get; init; }

	public string? ParameterName { get; init; }

	// Replaces MAUI's summary of the property, for a row where that summary misleads
	public string? Description { get; init; }
}

[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
sealed class MarkupSkipAttribute(Type declaringType, string propertyName) : Attribute
{
	public Type DeclaringType { get; } = declaringType;

	public string PropertyName { get; } = propertyName;
}

[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly)]
sealed class MarkupTextAlignmentAttribute : Attribute;

[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
sealed class MarkupObsoletionAttribute(Type declaringType, string diagnosticId) : Attribute
{
	public Type DeclaringType { get; } = declaringType;

	public string DiagnosticId { get; } = diagnosticId;

	public string? PropertyName { get; init; }
}