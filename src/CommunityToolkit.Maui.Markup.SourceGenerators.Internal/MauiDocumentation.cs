using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// The summaries of Microsoft.Maui.Controls.xml. Compared by reference, because the file is parsed again only when it changes.
sealed class MauiDocumentation
{
	readonly Dictionary<string, string> summaries;

	MauiDocumentation(Dictionary<string, string> summaries) => this.summaries = summaries;

	public static MauiDocumentation Parse(string documentation)
	{
		var summaries = new Dictionary<string, string>(StringComparer.Ordinal);

		foreach (var member in XDocument.Parse(documentation, LoadOptions.PreserveWhitespace).Descendants("member"))
		{
			if ((string?)member.Attribute("name") is string name && member.Element("summary") is XElement summary)
			{
				summaries[name] = DocumentationText.GetContent(summary);
			}
		}

		return new(summaries);
	}

	public string? GetSummary(IPropertySymbol property) =>
		property.OriginalDefinition.GetDocumentationCommentId() is string id && summaries.TryGetValue(id, out var summary) ? summary : null;
}