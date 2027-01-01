using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a Markup call that .NET MAUI does nothing with on a platform that the code runs on (MCTM022).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnsupportedCallAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM022";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm022";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.UnsupportedCallTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.UnsupportedCallDescription), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.UnsupportedCallMessageFormat), Resources.ResourceManager, typeof(Resources));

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
				compilationContext.RegisterOperationAction(operationContext => AnalyzeCall(operationContext, symbols), OperationKind.Invocation);
			}
		});
	}

	static void AnalyzeCall(OperationAnalysisContext context, MarkupSymbols symbols)
	{
		var call = (IInvocationOperation)context.Operation;
		if (!SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingAssembly, symbols.MarkupAssembly)
			|| HiddenPropertyAnalyzer.GetReceiverType(call) is not INamedTypeSymbol receiverType
			|| UnsupportedCall.Find(call.TargetMethod.Name, receiverType, symbols) is not UnsupportedCall unsupportedCall
			|| call.Arguments.FirstOrDefault(static argument => argument.Parameter?.Ordinal is 1)?.Value is not IOperation value
			|| (unsupportedCall.OnlyFalseDoesNothing && value.ConstantValue is not { HasValue: true, Value: false }))
		{
			return;
		}

		var platformsThatRun = PlatformChecks.FindPlatformsThatRun(value.Syntax, context.GetControlFlowGraph());
		// A value that a check makes false there is already limited
		var platformsThatDoNothing = platformsThatRun & unsupportedCall.PlatformsWithout & PlatformChecks.GetCompiledPlatforms(call.Syntax.SyntaxTree) & ~PlatformChecks.FindPlatformsWhereChecksMakeFalse(value);
		if (platformsThatDoNothing is MauiPlatforms.None)
		{
			return;
		}

		var location = HiddenPropertyAnalyzer.GetMethodNameLocation(call.Syntax);
		var condition = PlatformChecks.CreateLimitCondition(platformsThatRun, MauiPlatforms.All & ~unsupportedCall.PlatformsWithout, call.Syntax.SyntaxTree, location.SourceSpan.Start);
		context.ReportDiagnostic(Diagnostic.Create(rule, location,
			PlatformChecks.CreateProperties(condition),
			call.TargetMethod.Name,
			// A message is one line
			value.Syntax.NormalizeWhitespace(indentation: string.Empty, eol: " ").ToString(),
			MarkupSymbols.GetDisplayName(receiverType),
			PlatformChecks.GetDisplayNames(platformsThatDoNothing),
			condition is null ? string.Empty : string.Format(CultureInfo.InvariantCulture, Resources.UnsupportedCallLimitAdvice, condition)));
	}
}