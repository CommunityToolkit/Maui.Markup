using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

	/// <summary>The diagnostic property with the condition that is true where the call works. It is missing when a condition can't help.</summary>
	internal const string ConditionKey = "Condition";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#";

	static readonly LocalizableString crashTitle = new LocalizableResourceString(nameof(Resources.ShellCallCrashTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString crashDescription = new LocalizableResourceString(nameof(Resources.ShellCallCrashDescription), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString noElementMessageFormat = new LocalizableResourceString(nameof(Resources.ShellCallNoElementMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString pageMessageFormat = new LocalizableResourceString(nameof(Resources.ShellCallPageMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString ignoredTitle = new LocalizableResourceString(nameof(Resources.ShellCallIgnoredTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString ignoredDescription = new LocalizableResourceString(nameof(Resources.ShellCallIgnoredDescription), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString ignoredMessageFormat = new LocalizableResourceString(nameof(Resources.ShellCallIgnoredMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString ownRouteMessageFormat = new LocalizableResourceString(nameof(Resources.ShellCallOwnRouteMessageFormat), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor noElementRule = new(CrashDiagnosticId, crashTitle, noElementMessageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: crashDescription, helpLinkUri: helpLinkUri + "mctm019");
	static readonly DiagnosticDescriptor pageRule = new(CrashDiagnosticId, crashTitle, pageMessageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: crashDescription, helpLinkUri: helpLinkUri + "mctm019");
	static readonly DiagnosticDescriptor ignoredRule = new(IgnoredDiagnosticId, ignoredTitle, ignoredMessageFormat, category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: ignoredDescription, helpLinkUri: helpLinkUri + "mctm020");
	static readonly DiagnosticDescriptor ownRouteRule = new(IgnoredDiagnosticId, ignoredTitle, ownRouteMessageFormat, category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: ignoredDescription, helpLinkUri: helpLinkUri + "mctm020");

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [noElementRule, pageRule, ignoredRule, ownRouteRule];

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

	/// <summary>Whether an app's control has a <c>Route</c> property of its own, which the developer then most likely meant.</summary>
	internal static bool HasOwnRoute(INamedTypeSymbol type, MarkupSymbols symbols)
	{
		if (symbols.DerivesFrom(type, symbols.FindControlsType("Page")) || symbols.DerivesFrom(type, symbols.FindControlsType("BaseShellItem")))
		{
			return false;
		}

		for (var current = type; current is not null && !symbols.IsControlsType(current); current = current.BaseType)
		{
			if (current.GetMembers("Route").OfType<IPropertySymbol>().Any(static property => property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false }))
			{
				return true;
			}
		}

		return false;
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
		_ => [((call.Arguments[1].Value as IConversionOperation)?.Operand.Type ?? call.Arguments[1].Value.Type, call.Arguments[1].Value.Syntax.GetLocation())]
	};

	static void AnalyzeSetting(OperationAnalysisContext context, IInvocationOperation call, ShellSetting setting, MarkupSymbols symbols)
	{
		if (HiddenPropertyAnalyzer.GetReceiverType(call) is not INamedTypeSymbol receiverType)
		{
			return;
		}

		var platformsThatRead = IsRouteOfPlacedPage(call, receiverType, symbols) ? MauiPlatforms.None : setting.FindPlatforms(receiverType, symbols);
		if (platformsThatRead is MauiPlatforms.All)
		{
			return;
		}

		var graph = context.GetControlFlowGraph();
		var platformsThatRun = call.Arguments
			.Where(static argument => argument.Parameter?.Ordinal > 0)
			.SelectMany(static argument => FindValuesThatChangeSomething((ExpressionSyntax)argument.Value.Syntax))
			.Aggregate(MauiPlatforms.None, (all, value) => all | PlatformChecks.FindPlatformsThatRun(value, graph));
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

		if (call.TargetMethod.Name is "Route" && HasOwnRoute(receiverType, symbols))
		{
			context.ReportDiagnostic(Diagnostic.Create(ownRouteRule, location, MarkupSymbols.GetDisplayName(receiverType)));
			return;
		}

		// Code that runs only where the value is ignored would never run with a check for the other platforms
		// In a chain, the call starts where the chain starts, often before the #if
		var condition = (platformsThatRun & platformsThatRead) is MauiPlatforms.None || PlatformChecks.IsInsideDirectiveForOnePlatform(call.Syntax.SyntaxTree, location.SourceSpan.Start)
			? null
			: PlatformChecks.CreateCondition(platformsThatRead);
		context.ReportDiagnostic(Diagnostic.Create(ignoredRule, location,
			condition is null ? ImmutableDictionary<string, string?>.Empty : ImmutableDictionary<string, string?>.Empty.Add(ConditionKey, condition),
			call.TargetMethod.Name,
			MarkupSymbols.GetDisplayName(receiverType),
			PlatformChecks.GetDisplayNames(platformsThatIgnore),
			setting.PlaceThatWorks,
			condition is null ? string.Empty : string.Format(CultureInfo.InvariantCulture, Resources.ShellCallIgnoredLimitAdvice, condition)));
	}

	// .NET MAUI makes a ShellContent with a route of its own out of a page in Items or in a cast, and never reads the route of a page in Content. Any other page can have a route.
	static bool IsRouteOfPlacedPage(IInvocationOperation call, INamedTypeSymbol receiverType, MarkupSymbols symbols)
		=> call.TargetMethod.Name is "Route" && symbols.DerivesFrom(receiverType, symbols.FindControlsType("Page"))
			&& call is { Syntax: InvocationExpressionSyntax syntax, SemanticModel: SemanticModel semanticModel }
			&& FluentChain.FromCall(syntax).Outermost is ExpressionSyntax page
			&& (ShellPlacement.FindPlacingCall(page, semanticModel, symbols) is not null
				|| (page.Parent is CastExpressionSyntax cast && symbols.DerivesFrom(semanticModel.GetTypeInfo(cast).Type, symbols.FindControlsType("BaseShellItem"))));

	/// <summary>Finds the values that a call can pass, without null and -1: with them, .NET MAUI looks at the next object, as it does without the call.</summary>
	static IEnumerable<ExpressionSyntax> FindValuesThatChangeSomething(ExpressionSyntax value) => FluentChain.StripParentheses(value) switch
	{
		ConditionalExpressionSyntax conditional => FindValuesThatChangeSomething(conditional.WhenTrue).Concat(FindValuesThatChangeSomething(conditional.WhenFalse)),
		LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression or (int)SyntaxKind.DefaultLiteralExpression } => [],
		PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression, Operand: LiteralExpressionSyntax { Token.ValueText: "1" } } => [],
		ExpressionSyntax other => [other]
	};
}