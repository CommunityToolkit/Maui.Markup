using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// Library mode: public Markup methods in CommunityToolkit.Maui.Markup.dll. It runs on Markup's own build only.
[Generator(LanguageNames.CSharp)]
sealed class MarkupLibraryGenerator : IIncrementalGenerator
{
	const string documentationFileName = "Microsoft.Maui.Controls.xml";
	const string shippedApiFileName = "PublicAPI.Shipped.txt";

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var documentation = context.AdditionalTextsProvider
			.Where(static file => HasName(file, documentationFileName))
			.Select(static (file, token) => file.GetText(token) is SourceText text ? MauiDocumentation.Parse(text.ToString()) : null)
			.WithTrackingName("Documentation");

		var shippedApi = context.AdditionalTextsProvider
			.Where(static file => HasName(file, shippedApiFileName))
			.Select(static (file, token) => file.GetText(token) is SourceText text ? ShippedApi.Parse(text.ToString()) : null)
			.WithTrackingName("ShippedApi");

		var library = context.CompilationProvider
			.Combine(documentation.Collect())
			.Combine(shippedApi.Collect())
			.Select(static (input, token) => LibraryAnalyzer.Analyze(input.Left.Left, input.Left.Right.FirstOrDefault(), input.Right.FirstOrDefault(), token))
			.WithTrackingName("Library");

		var classes = library.SelectMany(static (model, _) => model.Classes.AsImmutableArray()).WithTrackingName("Classes");

		context.RegisterSourceOutput(classes, static (output, model) =>
			output.AddSource(model.ClassName + ".g.cs", SourceText.From(MarkupEmitter.EmitClass(model, shouldDisableWarnings: false), Encoding.UTF8)));

		var textAlignmentTypes = library.SelectMany(static (model, _) => model.TextAlignmentTypes.AsImmutableArray()).WithTrackingName("TextAlignment");

		// A class can get methods from rows too, so these files have names of their own
		context.RegisterSourceOutput(textAlignmentTypes, static (output, model) =>
			output.AddSource(model.TypeName + "TextAlignment.g.cs", SourceText.From(TextAlignmentEmitter.EmitMethods(model), Encoding.UTF8)));

		var diagnostics = library.SelectMany(static (model, _) => model.Diagnostics.AsImmutableArray()).WithTrackingName("Diagnostics");

		context.RegisterSourceOutput(diagnostics.Combine(context.CompilationProvider), static (output, diagnostic) =>
			output.ReportDiagnostic(diagnostic.Left.ToDiagnostic(diagnostic.Right)));
	}

	static bool HasName(AdditionalText file, string fileName) => Path.GetFileName(file.Path).Equals(fileName, StringComparison.OrdinalIgnoreCase);
}