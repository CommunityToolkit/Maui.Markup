using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a style for another control that is passed to Markup's Style method, such as a <c>Style&lt;Label&gt;</c> on a Span. C# accepts it, and .NET MAUI only logs a warning before it applies the style.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StyleForAnotherControlAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM017";

	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm017";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.StyleForAnotherControlTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.StyleForAnotherControlMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString missingPropertyMessageFormat = new LocalizableResourceString(nameof(Resources.StyleForAnotherControlMissingPropertyMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.StyleForAnotherControlDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);
	static readonly DiagnosticDescriptor missingPropertyRule = new(DiagnosticId, title, missingPropertyMessageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule, missingPropertyRule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeCall(nodeContext, symbols), SyntaxKind.InvocationExpression);
			}
		});
	}

	static void AnalyzeCall(SyntaxNodeAnalysisContext context, MarkupSymbols symbols)
	{
		if (new StyleForAnotherControlFinder(context.SemanticModel, symbols, context.CancellationToken).FindInCall((InvocationExpressionSyntax)context.Node) is StyleForAnotherControl style)
		{
			var (targetName, controlName) = MarkupSymbols.GetDistinctDisplayNames(style.TargetType, style.ControlType);
			context.ReportDiagnostic(Diagnostic.Create(style.MissingPropertyName is null ? rule : missingPropertyRule, style.Style.GetLocation(), targetName, controlName, style.MissingPropertyName));
		}
	}
}
