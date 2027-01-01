using System.Collections.Immutable;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a class with <c>[RebuildOnHotReload]</c> that gets no rebuild, and why.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RebuildOnHotReloadAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM024";

	const string category = "Usage";
	const string helpLink = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm024";

	static readonly LocalizableString title = Localize(nameof(Resources.RebuildTitle));
	static readonly LocalizableString description = Localize(nameof(Resources.RebuildDescription));

	static readonly DiagnosticDescriptor notPartialRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildNotPartialMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor fileLocalClassRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildFileLocalClassMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor keepInFieldRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildKeepInFieldMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor setBindingWithLambdaRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildSetBindingWithLambdaMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor fileLocalTypeUsedRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildFileLocalTypeUsedMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor baseClassWithoutAttributeRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildBaseClassWithoutAttributeMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor viewInHandlerRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildViewInHandlerMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor otherWorkRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildOtherWorkMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor asyncMethodRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildAsyncMethodMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor differentContentRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildDifferentContentMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);
	static readonly DiagnosticDescriptor noContentRule = new(DiagnosticId, title, Localize(nameof(Resources.RebuildNoContentMessageFormat)), category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: helpLink);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
	[
		notPartialRule,
		fileLocalClassRule,
		keepInFieldRule,
		setBindingWithLambdaRule,
		fileLocalTypeUsedRule,
		baseClassWithoutAttributeRule,
		viewInHandlerRule,
		otherWorkRule,
		asyncMethodRule,
		differentContentRule,
		noContentRule
	];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (compilationContext.Compilation.GetTypeByMetadataName(RebuildAnalysis.AttributeName) is not null)
			{
				compilationContext.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
			}
		});
	}

	static void AnalyzeType(SymbolAnalysisContext context)
	{
		if (context.Symbol is INamedTypeSymbol { TypeKind: TypeKind.Class } type
			&& RebuildAnalysis.HasAttribute(type)
			&& RebuildAnalysis.Analyze(type, context.Compilation, context.CancellationToken).Failure is RebuildFailure failure)
		{
			context.ReportDiagnostic(Diagnostic.Create(GetRule(failure.Reason), failure.Location, [.. failure.MessageArguments]));
		}
	}

	static DiagnosticDescriptor GetRule(RebuildFailureReason reason) => reason switch
	{
		RebuildFailureReason.NotPartial => notPartialRule,
		RebuildFailureReason.FileLocalClass => fileLocalClassRule,
		RebuildFailureReason.KeepInField => keepInFieldRule,
		RebuildFailureReason.SetBindingWithLambda => setBindingWithLambdaRule,
		RebuildFailureReason.FileLocalTypeUsed => fileLocalTypeUsedRule,
		RebuildFailureReason.BaseClassWithoutAttribute => baseClassWithoutAttributeRule,
		RebuildFailureReason.ViewInHandler => viewInHandlerRule,
		RebuildFailureReason.OtherWork => otherWorkRule,
		RebuildFailureReason.AsyncMethod => asyncMethodRule,
		RebuildFailureReason.DifferentContent => differentContentRule,
		RebuildFailureReason.NoContent => noContentRule,
		_ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
	};

	static LocalizableResourceString Localize(string resourceName) => new(resourceName, Resources.ResourceManager, typeof(Resources));
}