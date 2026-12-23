using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Generates Markup extension methods for the properties of a control. The methods are <c>internal</c>, so each project that calls them opts the control in.</summary>
// Without [Conditional], every control named in an assembly-level attribute would survive trimming
[Conditional("MARKUP_GENERATOR_INPUT")]
[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class, AllowMultiple = true)]
public sealed class GenerateMarkupExtensionsAttribute : Attribute
{
	/// <summary>Generates methods for the class this attribute is placed on, for use in the same project.</summary>
	public GenerateMarkupExtensionsAttribute()
	{
	}

	/// <summary>Generates methods for <paramref name="controlType"/>; use <c>[assembly: ...]</c> for a control you don't own.</summary>
	/// <param name="controlType">The control to generate methods for.</param>
	public GenerateMarkupExtensionsAttribute(Type controlType)
	{
	}
}