namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// The properties that Markup's setters look up in MarkupPropertyRegistry. Markup compiles this file too, so that the two can't drift apart.
static class RegisteredPropertyNames
{
	public const string Aspect = "Aspect";
	public const string FontAttributes = "FontAttributes";
	public const string FontFamily = "FontFamily";
	public const string FontSize = "FontSize";
	public const string IsOpaque = "IsOpaque";
	public const string Padding = "Padding";
	public const string Placeholder = "Placeholder";
	public const string PlaceholderColor = "PlaceholderColor";
	public const string SafeAreaEdges = "SafeAreaEdges";
	public const string Source = "Source";
	public const string Text = "Text";
	public const string TextColor = "TextColor";
}