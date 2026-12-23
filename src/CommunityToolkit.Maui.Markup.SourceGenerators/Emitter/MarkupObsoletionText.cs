using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class MarkupObsoletionText
{
	// The .NET major upgrade changes this
	public const string RemovalRelease = ".NET 12";

	public static string CreateAttribute(string? mauiMessage, string diagnosticId)
	{
		var removal = $"This method will be removed in the {RemovalRelease} release.";
		var message = mauiMessage?.Trim() switch
		{
			null or "" => removal,
			var reason when reason.EndsWith(".", StringComparison.Ordinal) => $"{reason} {removal}",
			var reason => $"{reason}. {removal}"
		};

		return $"[global::System.Obsolete({SymbolDisplay.FormatLiteral(message, true)}, DiagnosticId = {SymbolDisplay.FormatLiteral(diagnosticId, true)}, UrlFormat = \"https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/obsoletions#{{0}}\")]";
	}
}