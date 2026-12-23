using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// A diagnostic as a pipeline value: a Location would keep its syntax tree alive
sealed record DiagnosticInfo(string DescriptorId, string FilePath, TextSpan TextSpan, EquatableArray<string> MessageArguments)
{
	public Diagnostic ToDiagnostic(Compilation compilation)
	{
		// A location in the compilation's own tree obeys #pragma warning disable and .editorconfig
		var tree = compilation.SyntaxTrees.FirstOrDefault(syntaxTree => syntaxTree.FilePath == FilePath);
		var location = tree is null ? Location.None : Location.Create(tree, TextSpan);

		return Diagnostic.Create(MarkupDiagnostics.GetDescriptor(DescriptorId), location, [.. MessageArguments]);
	}
}