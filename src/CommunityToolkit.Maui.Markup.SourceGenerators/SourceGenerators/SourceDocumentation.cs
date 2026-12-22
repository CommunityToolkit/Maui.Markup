using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// Read from the syntax, because the compiler only parses documentation comments when the app turns on GenerateDocumentationFile
static class SourceDocumentation
{
	/// <returns>The content of the property's summary on one line, or <see langword="null"/> when the app's source has none.</returns>
	public static string? GetSummary(IPropertySymbol property, CancellationToken token)
	{
		foreach (var reference in property.DeclaringSyntaxReferences)
		{
			// The text of an inactive #if can document another property
			var activeTrivia = reference.GetSyntax(token).GetLeadingTrivia().Where(static trivia => !trivia.IsKind(SyntaxKind.DisabledTextTrivia));
			var lines = string.Concat(activeTrivia.Select(static trivia => trivia.ToFullString()))
				.Split('\n')
				.Select(static line => line.Trim())
				.Where(static line => line.StartsWith("///", StringComparison.Ordinal) && !line.StartsWith("////", StringComparison.Ordinal))
				.Select(static line => line.Substring(3));

			if (ParseSummary(string.Join("\n", lines), property.ContainingType) is string summary)
			{
				return summary;
			}
		}

		return null;
	}

	static string? ParseSummary(string documentation, INamedTypeSymbol containingType)
	{
		try
		{
			var summary = XElement.Parse($"<documentation>{documentation}</documentation>", LoadOptions.PreserveWhitespace).Elements("summary").LastOrDefault();
			if (summary is null)
			{
				return null;
			}

			QualifyPropertyReferences(summary, containingType);

			return DocumentationText.GetContent(summary);
		}
		catch (XmlException)
		{
			// The template summary is used instead
			return null;
		}
	}

	// As written, a cref to a property of the control would bind to the generated method of the same name
	static void QualifyPropertyReferences(XElement summary, INamedTypeSymbol containingType)
	{
		foreach (var cref in summary.Descendants().Attributes("cref"))
		{
			if (containingType.GetMembers(cref.Value).OfType<IPropertySymbol>().Any())
			{
				cref.Value = $"{MarkupPropertyRules.GetCref(containingType)}.{cref.Value}";
			}
		}
	}
}