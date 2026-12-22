using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class MarkupDiagnostics
{
	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#";

	public static readonly DiagnosticDescriptor MarkupMethodDoesNotSetProperty = new(
		MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty,
		"Markup's method doesn't set this property",
		"Markup's {0}() doesn't set '{1}.{2}'. Set the property directly or use {3}.",
		category,
		DiagnosticSeverity.Warning,
		isEnabledByDefault: true,
		helpLinkUri: helpLinkUri + MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty.ToLowerInvariant());

	public static readonly DiagnosticDescriptor NothingGenerated = new(
		MarkupDiagnosticIds.NothingGenerated,
		"[GenerateMarkupExtensions] generated nothing",
		"No methods were generated for '{0}': {1}",
		category,
		DiagnosticSeverity.Warning,
		isEnabledByDefault: true,
		helpLinkUri: helpLinkUri + MarkupDiagnosticIds.NothingGenerated.ToLowerInvariant());

	public static readonly DiagnosticDescriptor InvalidLibrarySetup = new(
		MarkupDiagnosticIds.InvalidLibrarySetup,
		"Markup's library generator can't emit a method",
		"{0} can't be generated: {1}",
		category,
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);

	public static readonly DiagnosticDescriptor HiddenMemberSkipped = new(
		MarkupDiagnosticIds.HiddenMemberSkipped,
		"No method was generated for a hidden member",
		"No method was generated for '{0}.{1}', because it hides '{2}.{1}' and Markup's {3}() sets the hidden property. Use .Set({0}.{1}Property, value).",
		category,
		DiagnosticSeverity.Info,
		isEnabledByDefault: true,
		helpLinkUri: helpLinkUri + MarkupDiagnosticIds.HiddenMemberSkipped.ToLowerInvariant());

	public static DiagnosticDescriptor GetDescriptor(string id) => id switch
	{
		MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty => MarkupMethodDoesNotSetProperty,
		MarkupDiagnosticIds.HiddenMemberSkipped => HiddenMemberSkipped,
		MarkupDiagnosticIds.NothingGenerated => NothingGenerated,
		MarkupDiagnosticIds.InvalidLibrarySetup => InvalidLibrarySetup,
		_ => throw new ArgumentOutOfRangeException(nameof(id), id, "No descriptor has this id")
	};
}