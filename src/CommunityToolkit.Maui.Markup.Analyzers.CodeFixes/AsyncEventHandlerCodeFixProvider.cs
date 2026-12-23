using System.Collections.Immutable;
using System.Composition;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers one fix for MCTM011: remove <c>async</c> from a handler that has nothing to await, or else add the handler to the event itself.
/// It offers none when the handler could set a value after its first await, because .NET MAUI ignores that value either way.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AsyncEventHandlerCodeFixProvider)), Shared]
public sealed class AsyncEventHandlerCodeFixProvider : CodeFixProvider
{
	public const string RemoveAsyncEquivalenceKey = "RemoveAsync";
	public const string AddHandlerInInvokeEquivalenceKey = "AddHandlerInInvoke";

	const string discard = "_";
	const string argsName = "e";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [AsyncEventHandlerAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
		var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return;
		}

		foreach (var diagnostic in context.Diagnostics)
		{
			if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is not ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } argument)
			{
				continue;
			}

			var handler = FluentChain.StripParentheses(argument.Expression);
			if (handler is LambdaExpressionSyntax asyncLambda && asyncLambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword) && FindFirstAwait(asyncLambda.Body) is null
				// `async e => SaveAsync()` lacks an await, and without `async` it would still be reported
				&& AsyncEventHandlerAnalyzer.FindDroppedTask(asyncLambda, semanticModel, context.CancellationToken) is null)
			{
				Register(CodeFixResources.RemoveAsyncTitle, RemoveAsyncEquivalenceKey, asyncLambda, RemoveAsync(asyncLambda));
			}
			// A call such as `WebViewExtensions.OnNavigating(webView, ...)` has no place for Invoke
			else if (call.ArgumentList.Arguments.Count is 1
				&& AsyncEventHandlerAnalyzer.TryGetCall(call, semanticModel, symbols, context.CancellationToken, out var method, out var handledEvent)
				&& TryAddInInvoke(call, argument, handler, method.Parameters[0].Name, handledEvent.Name, semanticModel, context.CancellationToken, out var invokeCall))
			{
				Register(CodeFixResources.AddHandlerInInvokeTitle, AddHandlerInInvokeEquivalenceKey, call, invokeCall);
			}

			void Register(string title, string equivalenceKey, SyntaxNode oldNode, SyntaxNode newNode)
				=> context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(oldNode, newNode))), equivalenceKey), diagnostic);
		}
	}

	static LambdaExpressionSyntax RemoveAsync(LambdaExpressionSyntax lambda)
	{
		var modifiers = lambda.Modifiers.Remove(lambda.AsyncKeyword);
		return ((LambdaExpressionSyntax)lambda.WithModifiers(modifiers)).WithTriviaFrom(lambda);
	}

	/// <summary>Changes <c>.OnNavigating(async e => ...)</c> to <c>.Invoke(webView => webView.Navigating += async (_, e) => ...)</c>.</summary>
	static bool TryAddInInvoke(InvocationExpressionSyntax call, ArgumentSyntax argument, ExpressionSyntax handler, string receiverName, string eventName, SemanticModel semanticModel, CancellationToken cancellationToken, [NotNullWhen(true)] out InvocationExpressionSyntax? invokeCall)
	{
		invokeCall = null;

		// The handler can use the control already: inside `previewView.OnNavigating(...)`, `webView` can be another one.
		var controlName = GetUnusedName(receiverName, handler);
		var modifier = string.Empty;
		ExpressionSyntax eventHandler;

		switch (handler)
		{
			case LambdaExpressionSyntax lambda:
				string[] parameterNames = lambda switch
				{
					SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.Text],
					ParenthesizedLambdaExpressionSyntax parenthesized => [.. parenthesized.ParameterList.Parameters.Select(static parameter => parameter.Identifier.Text)],
					_ => []
				};
				var eventArgsName = parameterNames.LastOrDefault() ?? discard;
				// `await viewModel?.SaveAsync()` throws when viewModel is null
				if (lambda.Body is ConditionalAccessExpressionSyntax
					|| (parameterNames is not ([] or [discard, discard]) && CanSetValueTooLate(lambda.Body, eventArgsName, semanticModel)))
				{
					return false;
				}

				if (parameterNames is [not discard and string senderName, _])
				{
					controlName = senderName;
				}

				// The handler uses the control through the lambda around it, so only that one can stay static.
				modifier = lambda.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static " : string.Empty;
				eventHandler = CreateHandler(eventArgsName, lambda.Body is ExpressionSyntax value && FindFirstAwait(value) is null ? Await(value) : lambda.Body).WithArrowToken(lambda.ArrowToken);
				break;

			case var _ when AsyncEventHandlerAnalyzer.FindMethod(handler, semanticModel, cancellationToken) is IMethodSymbol method && !CanSetValueTooLate(method, semanticModel.Compilation, cancellationToken):
				eventHandler = (method.ReturnsVoid, method.Parameters) switch
				{
					(true, [{ Type.SpecialType: SpecialType.System_Object }, _]) => handler.WithoutTrivia(),
					(_, []) => CallHandler(discard, string.Empty),
					(_, [_]) => CallHandler(argsName, argsName),
					_ => CallHandler(argsName, $"{controlName}, {argsName}")
				};
				break;

				ExpressionSyntax CallHandler(string eventArgsName, string arguments)
					=> SyntaxFactory.ParseExpression($"{(method.ReturnsVoid ? string.Empty : "async ")}({discard}, {eventArgsName}) => {(method.ReturnsVoid ? string.Empty : "await ")}{handler.WithoutTrivia()}({arguments})");

			default:
				return false;
		}

		var addHandler = SyntaxFactory.ParseExpression($"{modifier}{controlName} => {controlName}.{eventName} += {discard}");
		var newArgument = SyntaxFactory.Argument(addHandler.ReplaceNode(addHandler.DescendantNodes().OfType<AssignmentExpressionSyntax>().Single().Right, eventHandler)).WithTriviaFrom(argument);
		var methodName = call.Expression is MemberAccessExpressionSyntax memberAccess ? memberAccess.Name : ((MemberBindingExpressionSyntax)call.Expression).Name;

		invokeCall = call.ReplaceNodes(new SyntaxNode[] { methodName, argument }, (oldNode, _) => oldNode == argument ? newArgument : SyntaxFactory.IdentifierName("Invoke").WithTriviaFrom(methodName));
		return true;
	}

	static ParenthesizedLambdaExpressionSyntax CreateHandler(string eventArgsName, CSharpSyntaxNode body)
	{
		// In `(_, e) => ...`, `_` is a parameter, so `out _` in the body would no longer discard
		var senderName = eventArgsName is not discard && GetNames(body).Contains(discard) ? GetUnusedName("sender", body) : discard;

		return ((ParenthesizedLambdaExpressionSyntax)SyntaxFactory.ParseExpression($"async ({senderName}, {eventArgsName}) => {discard}")).WithBody(body);
	}

	static AwaitExpressionSyntax Await(ExpressionSyntax task)
	{
		// `await viewModel?.SaveAsync() ?? Task.CompletedTask` awaits only the left side
		var awaited = task is BinaryExpressionSyntax or ConditionalExpressionSyntax or SwitchExpressionSyntax
			? SyntaxFactory.ParenthesizedExpression(task.WithoutTrivia()).WithTrailingTrivia(task.GetTrailingTrivia())
			: task.WithoutLeadingTrivia();

		return SyntaxFactory.AwaitExpression(SyntaxFactory.Token(SyntaxKind.AwaitKeyword).WithTrailingTrivia(SyntaxFactory.Space), awaited).WithLeadingTrivia(task.GetLeadingTrivia());
	}

	static ImmutableHashSet<string> GetNames(SyntaxNode code)
		=> code.DescendantTokens().Where(static token => token.IsKind(SyntaxKind.IdentifierToken)).Select(static token => token.ValueText).ToImmutableHashSet(StringComparer.Ordinal);

	static string GetUnusedName(string name, SyntaxNode code)
	{
		var usedNames = GetNames(code);
		var unusedName = name;
		for (var number = 1; usedNames.Contains(unusedName); number++)
		{
			unusedName = FormattableString.Invariant($"{name}{number}");
		}

		return unusedName;
	}

	static bool CanSetValueTooLate(IMethodSymbol method, Compilation compilation, CancellationToken cancellationToken)
		=> !method.Parameters.IsEmpty
			// The code of an interface or another project can't be read
			&& (method.IsAbstract || method.DeclaringSyntaxReferences.IsEmpty || method.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax(cancellationToken) is SyntaxNode declaration
				&& CanSetValueTooLate(declaration, method.Parameters.Last().Name, compilation.GetSemanticModel(declaration.SyntaxTree))));

	/// <summary>Whether the handler does more with its event args than read a number or text once it has started to wait.</summary>
	static bool CanSetValueTooLate(SyntaxNode body, string eventArgsName, SemanticModel semanticModel)
	{
		// The method that a lambda without await calls can wait at any time
		var waitsFrom = FindFirstAwait(body)?.SpanStart ?? body.SpanStart;

		return body.DescendantNodesAndSelf()
			.OfType<IdentifierNameSyntax>()
			// A symbol's name has no `@`, a lambda parameter's text can have one
			.Where(identifier => string.Equals(identifier.Identifier.ValueText, eventArgsName.TrimStart('@'), StringComparison.Ordinal))
			.Any(eventArgs => !ReadsNumberOrText(eventArgs, semanticModel) && (IsInNestedFunction(eventArgs, body) || GetOutermostExpression(eventArgs).Span.End > waitsFrom));
	}

	static bool ReadsNumberOrText(IdentifierNameSyntax eventArgs, SemanticModel semanticModel)
		=> eventArgs.Parent is MemberAccessExpressionSyntax property
			&& property.Expression == eventArgs
			&& !(property.Parent is AssignmentExpressionSyntax assignment && assignment.Left == property)
			&& semanticModel.GetTypeInfo(property).Type is { IsValueType: true } or { SpecialType: SpecialType.System_String };

	static bool IsInNestedFunction(SyntaxNode node, SyntaxNode body) => node.Ancestors().TakeWhile(ancestor => ancestor != body).Any(static ancestor => IsFunction(ancestor));

	// In `e.Cancel = !await ConfirmAsync()`, the assignment runs after the await
	static SyntaxNode GetOutermostExpression(SyntaxNode expression) => expression.AncestorsAndSelf().TakeWhile(static node => node is ExpressionSyntax or ArgumentSyntax or BaseArgumentListSyntax).Last();

	static SyntaxToken? FindFirstAwait(SyntaxNode body)
		=> body.DescendantTokens(node => node == body || !IsFunction(node)).Where(static token => token.IsKind(SyntaxKind.AwaitKeyword)).Select(static token => (SyntaxToken?)token).FirstOrDefault();

	static bool IsFunction(SyntaxNode node) => node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax;
}