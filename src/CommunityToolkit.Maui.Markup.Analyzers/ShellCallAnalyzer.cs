using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a Markup call for Shell that makes .NET MAUI crash (MCTM019), or that .NET MAUI ignores (MCTM020). One analyzer has both, so that a call never gets the two of them.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ShellCallAnalyzer : DiagnosticAnalyzer
{
	public const string CrashDiagnosticId = "MCTM019";
	public const string IgnoredDiagnosticId = "MCTM020";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#";

	static readonly LocalizableString crashTitle = new LocalizableResourceString(nameof(Resources.ShellCallCrashTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString crashDescription = new LocalizableResourceString(nameof(Resources.ShellCallCrashDescription), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString noElementMessageFormat = new LocalizableResourceString(nameof(Resources.ShellCallNoElementMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString pageMessageFormat = new LocalizableResourceString(nameof(Resources.ShellCallPageMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString ignoredTitle = new LocalizableResourceString(nameof(Resources.ShellCallIgnoredTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString ignoredDescription = new LocalizableResourceString(nameof(Resources.ShellCallIgnoredDescription), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString ignoredMessageFormat = new LocalizableResourceString(nameof(Resources.ShellCallIgnoredMessageFormat), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor noElementRule = new(CrashDiagnosticId, crashTitle, noElementMessageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: crashDescription, helpLinkUri: helpLinkUri + "mctm019");
	static readonly DiagnosticDescriptor pageRule = new(CrashDiagnosticId, crashTitle, pageMessageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: crashDescription, helpLinkUri: helpLinkUri + "mctm019");
	static readonly DiagnosticDescriptor ignoredRule = new(IgnoredDiagnosticId, ignoredTitle, ignoredMessageFormat, category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: ignoredDescription, helpLinkUri: helpLinkUri + "mctm020");

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [noElementRule, pageRule, ignoredRule];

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
		if (!SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingAssembly, symbols.MarkupAssembly))
		{
			return;
		}

		if (call.TargetMethod is { Name: "Content" or "ContentTemplate", ContainingType.Name: "ShellContentExtensions" })
		{
			AnalyzePage(context, call, symbols);
		}
		else if (ShellSetting.TryFind(call.TargetMethod.Name, out var setting))
		{
			AnalyzeSetting(context, call, setting, symbols);
		}
	}

	static void AnalyzePage(OperationAnalysisContext context, IInvocationOperation call, MarkupSymbols symbols)
	{
		foreach (var (pageType, location) in FindPages(context, call, symbols))
		{
			for (var type = pageType; type is not null; type = type.BaseType)
			{
				if (symbols.IsControlsType(type) && type.Name is "NavigationPage" or "TabbedPage" or "FlyoutPage")
				{
					context.ReportDiagnostic(Diagnostic.Create(pageRule, location, MarkupSymbols.GetDisplayName(pageType)));
				}
			}
		}
	}

	static IEnumerable<(ITypeSymbol? Type, Location Location)> FindPages(OperationAnalysisContext context, IInvocationOperation call, MarkupSymbols symbols) => call switch
	{
		// ContentTemplate<TPage>() has no argument for the page
		{ Arguments.Length: 1 } => [(call.TargetMethod.TypeArguments.FirstOrDefault(), HiddenPropertyAnalyzer.GetMethodNameLocation(call.Syntax))],
		{ TargetMethod.Name: "ContentTemplate", SemanticModel: SemanticModel semanticModel } => CreatedContent
			.Find((ExpressionSyntax)call.Arguments[1].Value.Syntax, call.TargetMethod.Parameters[1].Type, semanticModel, symbols, context.CancellationToken)
			.Select(static content => ((ITypeSymbol?)content.Type, content.Creator.GetLocation())),
		_ => FindValues(call.Arguments[1].Value).Select(static page => (page.Type, page.Syntax.GetLocation()))
	};

	static void AnalyzeSetting(OperationAnalysisContext context, IInvocationOperation call, ShellSetting setting, MarkupSymbols symbols)
	{
		if (HiddenPropertyAnalyzer.GetReceiverType(call) is not INamedTypeSymbol receiverType)
		{
			return;
		}

		var platformsThatRead = setting.FindPlatforms(receiverType, symbols);
		if (platformsThatRead is MauiPlatforms.All)
		{
			return;
		}

		var graph = context.GetControlFlowGraph();
		var platformsThatRun = call.Arguments
			.Where(static argument => argument.Parameter?.Ordinal > 0)
			.SelectMany(static argument => FindValues(argument.Value))
			// With null and -1, .NET MAUI looks at the next object, as it does without the call
			.Where(static value => value.ConstantValue is not { HasValue: true, Value: null or -1 or -1f or -1d })
			.Aggregate(MauiPlatforms.None, (all, value) => all | PlatformChecks.FindPlatformsThatRun(value.Syntax, graph));
		var platformsThatIgnore = platformsThatRun & ~platformsThatRead & PlatformChecks.GetCompiledPlatforms(call.Syntax.SyntaxTree);
		if (platformsThatIgnore is MauiPlatforms.None)
		{
			return;
		}

		var location = HiddenPropertyAnalyzer.GetMethodNameLocation(call.Syntax);
		if (setting.NeedsElement && !symbols.DerivesFrom(receiverType, symbols.Element))
		{
			context.ReportDiagnostic(Diagnostic.Create(noElementRule, location, call.TargetMethod.Name, MarkupSymbols.GetDisplayName(receiverType), setting.PlaceThatWorks));
			return;
		}

		var condition = PlatformChecks.CreateLimitCondition(platformsThatRun, platformsThatRead, call.Syntax.SyntaxTree, location.SourceSpan.Start);
		context.ReportDiagnostic(Diagnostic.Create(ignoredRule, location,
			PlatformChecks.CreateProperties(condition),
			call.TargetMethod.Name,
			MarkupSymbols.GetDisplayName(receiverType),
			PlatformChecks.GetDisplayNames(platformsThatIgnore),
			setting.PlaceThatWorks,
			condition is null ? string.Empty : string.Format(CultureInfo.InvariantCulture, Resources.ShellCallIgnoredLimitAdvice, condition)));
	}

	// The whole of a `?:` or a switch has no constant value, and its type can be Page for a NavigationPage and a ContentPage
	// A cast can name a page type that its variable doesn't have, but around a `?:` or a switch each value still counts
	static IEnumerable<IOperation> FindValues(IOperation value) => value switch
	{
		IConversionOperation conversion when conversion.Conversion.IsImplicit || conversion.Operand is IConditionalOperation or ISwitchExpressionOperation => FindValues(conversion.Operand),
		IConditionalOperation { WhenFalse: IOperation whenFalse } conditional => FindValues(conditional.WhenTrue).Concat(FindValues(whenFalse)),
		ISwitchExpressionOperation switchExpression => switchExpression.Arms.SelectMany(static arm => FindValues(arm.Value)),
		_ => [value]
	};
}