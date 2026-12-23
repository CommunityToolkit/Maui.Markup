using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// For each registered name: the type that Markup's setters give the property, and the setters that look it up
sealed record RegisteredProperty(string Name, string TypeName, ImmutableArray<string> SetterNames);

static class RegisteredProperties
{
	const string colorTypeName = "global::Microsoft.Maui.Graphics.Color";
	const string stringTypeName = "string";

	static readonly Dictionary<string, RegisteredProperty> properties = new RegisteredProperty[]
	{
		new(RegisteredPropertyNames.Aspect, "global::Microsoft.Maui.Aspect", ["Aspect"]),
		new(RegisteredPropertyNames.FontAttributes, "global::Microsoft.Maui.Controls.FontAttributes", ["Bold", "Italic", "Font"]),
		new(RegisteredPropertyNames.FontFamily, stringTypeName, ["Font"]),
		new(RegisteredPropertyNames.FontSize, "double", ["FontSize", "Font"]),
		new(RegisteredPropertyNames.IsOpaque, "bool", ["IsOpaque"]),
		new(RegisteredPropertyNames.Padding, "global::Microsoft.Maui.Thickness", ["Padding", "Paddings"]),
		new(RegisteredPropertyNames.Placeholder, stringTypeName, ["Placeholder"]),
		new(RegisteredPropertyNames.PlaceholderColor, colorTypeName, ["PlaceholderColor"]),
		new(RegisteredPropertyNames.SafeAreaEdges, "global::Microsoft.Maui.SafeAreaEdges", ["SafeAreaEdges"]),
		new(RegisteredPropertyNames.Source, "global::Microsoft.Maui.Controls.ImageSource", ["Source"]),
		new(RegisteredPropertyNames.Text, stringTypeName, ["Text"]),
		new(RegisteredPropertyNames.TextColor, colorTypeName, ["TextColor"])
	}.ToDictionary(static property => property.Name, StringComparer.Ordinal);

	public static bool TryGet(string propertyName, [NotNullWhen(true)] out RegisteredProperty? registeredProperty) => properties.TryGetValue(propertyName, out registeredProperty);
}