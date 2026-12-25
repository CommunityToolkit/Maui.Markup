using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a selector lambda that creates its templates itself. A list reuses rows per template object, so it can never reuse the rows of such a template.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NewTemplatePerItemAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM016";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm016";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.NewTemplatePerItemTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.NewTemplatePerItemMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.NewTemplatePerItemDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeNode(nodeContext, symbols), SyntaxKind.InvocationExpression, SyntaxKind.ObjectCreationExpression, SyntaxKind.ImplicitObjectCreationExpression);
			}
		});
	}

	static void AnalyzeNode(SyntaxNodeAnalysisContext context, MarkupSymbols symbols)
	{
		if (SelectorLambda.TryFindWithNewTemplates(context.Node, context.SemanticModel, symbols, context.CancellationToken, out var found))
		{
			var locations = found.Value.NewTemplates.Select(static template => TemplateContentAnalyzer.GetTypeName(template).GetLocation()).ToList();
			context.ReportDiagnostic(Diagnostic.Create(rule, locations[0], additionalLocations: locations.Skip(1), messageArgs: MarkupSymbols.GetDisplayName(found.Value.ItemType)));
		}
	}
}
