using System.Xml.Linq;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class DocumentationText
{
	/// <returns>The content of <paramref name="element"/> on one line, with its inner tags.</returns>
	public static string GetContent(XElement element)
	{
		var content = string.Concat(element.Nodes().Select(static node => node.ToString(SaveOptions.DisableFormatting)));

		return string.Join(" ", content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
	}
}