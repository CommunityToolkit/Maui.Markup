using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports an async handler that is passed to an On[Event] method without async overloads. .NET MAUI uses what the handler of such an event sets as soon as the handler returns.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncEventHandlerAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM011";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.AsyncEventHandlerTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.AsyncEventHandlerMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.AsyncEventHandlerDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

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
		var call = (InvocationExpressionSyntax)context.Node;

		if (call.ArgumentList.Arguments.LastOrDefault() is ArgumentSyntax handler
			&& GetMethodName(call)?.StartsWith(MarkupSymbols.EventMethodPrefix, StringComparison.Ordinal) is true
			&& TryGetCall(call, context.SemanticModel, symbols, context.CancellationToken, out var method, out var handledEvent)
			&& FindAsyncHandler(handler.Expression, context.SemanticModel, context.CancellationToken) is Location location)
		{
			context.ReportDiagnostic(Diagnostic.Create(rule, location, method.Name, $"{handledEvent.ContainingType.Name}.{handledEvent.Name}", method.Parameters[0].Name, handledEvent.Name));
		}
	}

	/// <summary>Finds the On[Event] method that a call uses and its event, when that method has no overload that awaits its handler.</summary>
	/// <param name="method">The extension method, with the control as its first parameter.</param>
	internal static bool TryGetCall(InvocationExpressionSyntax call, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken, [NotNullWhen(true)] out IMethodSymbol? method, [NotNullWhen(true)] out IEventSymbol? handledEvent)
	{
		// A method group that returns a Task doesn't compile here. The compiler's own error doesn't say why, and can even name Shell's OnNavigating for a WebView.
		var candidates = semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is ISymbol calledMethod ? [calledMethod] : semanticModel.GetMemberGroup(call.Expression, cancellationToken);

		method = candidates.OfType<IMethodSymbol>().FirstOrDefault(candidate => symbols.FindHandledEvent(candidate) is not null && !HasAsyncOverload(candidate));
		method = method?.ReducedFrom ?? method;
		handledEvent = method is null ? null : symbols.FindHandledEvent(method);

		return method is not null && handledEvent is not null;
	}

	static bool HasAsyncOverload(IMethodSymbol method) => method.ContainingType.GetMembers(method.Name).OfType<IMethodSymbol>().Any(TakesAsyncHandler);

	static bool TakesAsyncHandler(IMethodSymbol method) => method.Parameters.Last().Type is INamedTypeSymbol { DelegateInvokeMethod.ReturnsVoid: false };

	static Location? FindAsyncHandler(ExpressionSyntax handler, SemanticModel semanticModel, CancellationToken cancellationToken) => FluentChain.StripParentheses(handler) switch
	{
		AnonymousFunctionExpressionSyntax function when function.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword) => function.AsyncKeyword.GetLocation(),
		LambdaExpressionSyntax lambda => FindDroppedTask(lambda, semanticModel, cancellationToken)?.GetLocation(),
		var methodGroup when FindMethods(methodGroup, semanticModel, cancellationToken).FirstOrDefault() is IMethodSymbol method && (method.IsAsync || CanBeAwaited(method.ReturnType)) => methodGroup.GetLocation(),
		_ => null
	};

	/// <summary>Finds the task that a lambda such as <c>e => SaveAsync(e.Url)</c> starts and drops. A block body can set the value first and start the work after that.</summary>
	internal static ExpressionSyntax? FindDroppedTask(LambdaExpressionSyntax lambda, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> lambda.ExpressionBody is ExpressionSyntax body and not AssignmentExpressionSyntax
			&& semanticModel.GetTypeInfo(body, cancellationToken).Type is ITypeSymbol type
			&& CanBeAwaited(type)
				? body
				: null;

	/// <summary>Finds the method that a handler such as <c>HandleNavigatingAsync</c> names, or each overload when none compiles there because it returns a Task.</summary>
	internal static IEnumerable<IMethodSymbol> FindMethods(ExpressionSyntax methodGroup, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> methodGroup is SimpleNameSyntax or MemberAccessExpressionSyntax
			&& semanticModel.GetSymbolInfo(methodGroup, cancellationToken) is var symbolInfo
				? (symbolInfo.Symbol is ISymbol symbol ? [symbol] : symbolInfo.CandidateSymbols).OfType<IMethodSymbol>()
				: [];

	static string? GetMethodName(InvocationExpressionSyntax call) => call.Expression switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
		SimpleNameSyntax name => name.Identifier.ValueText,
		_ => null
	};

	// `e => viewModel?.SaveAsync()` is a `ValueTask?` when SaveAsync returns a ValueTask
	static bool CanBeAwaited(ITypeSymbol type)
		=> type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [ITypeSymbol valueType] }
			? CanBeAwaited(valueType)
			: !type.GetMembers("GetAwaiter").IsEmpty;
}