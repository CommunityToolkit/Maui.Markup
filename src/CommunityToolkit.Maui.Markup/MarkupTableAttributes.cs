using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

// The attributes of MarkupSetters.cs and MarkupEvents.cs. [Conditional] keeps their uses out of the DLL, because only the generator reads them, from source.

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

	// For a property that MAUI marks as never null, although null is its default and works
	public bool AllowsNull { get; init; }
}

// An attached property, named by its owner's BindableProperty field. The method calls the owner's Set<Name> method.
[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
sealed class MarkupAttachedAttribute(Type ownerType, string fieldName, Type receiverType) : Attribute
{
	public Type OwnerType { get; } = ownerType;

	public string FieldName { get; } = fieldName;

	public Type ReceiverType { get; } = receiverType;

	// Only for a name that isn't the owner, without a trailing "Properties", plus the property
	public string? MethodName { get; init; }

	public string? ReceiverName { get; init; }

	public string? ParameterName { get; init; }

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

// Every public event of MAUI's bindable types gets On<Event> methods
[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly)]
sealed class MarkupEventsAttribute : Attribute;

// What the generator can't read from an event's declaration
[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
sealed class MarkupEventAttribute(Type declaringType, string eventName) : Attribute
{
	public Type DeclaringType { get; } = declaringType;

	public string EventName { get; } = eventName;

	// False for an event whose args MAUI reads as soon as the handler returns: an async handler would set them too late
	public bool HasAsyncMethods { get; init; } = true;

	// True for an event that MAUI keeps in a WeakEventManager
	public bool IsWeak { get; init; }

	public string? Remarks { get; init; }
}