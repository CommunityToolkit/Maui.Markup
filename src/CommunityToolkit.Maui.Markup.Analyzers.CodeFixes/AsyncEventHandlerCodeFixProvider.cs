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
/// It offers none when the code sets a value below its first await, because .NET MAUI can ignore that value either way.
/// It offers none either for a handler with <c>#if</c> code for another platform, or for a method that needs more than the control and the event args.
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
			if (HasCodeForAnotherPlatform(call.ArgumentList))
			{
				continue;
			}

			if (handler is LambdaExpressionSyntax asyncLambda && asyncLambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword) && FindFirstAwait(asyncLambda.Body) is null
				// `async e => SaveAsync()` lacks an await, and without `async` it would still be reported
				&& AsyncEventHandlerAnalyzer.FindDroppedTask(asyncLambda, semanticModel, context.CancellationToken) is null
				&& !CanNestedFunctionSetValue(asyncLambda, semanticModel))
			{
				Register(CodeFixResources.RemoveAsyncTitle, RemoveAsyncEquivalenceKey, asyncLambda, RemoveAsync(asyncLambda));
			}
			// A call such as `WebViewExtensions.OnNavigating(webView, ...)` has no place for Invoke
			else if (call.ArgumentList.Arguments.Count is 1
				&& AsyncEventHandlerAnalyzer.TryGetCall(call, semanticModel, symbols, context.CancellationToken, out var method, out var handledEvent)
				&& TryAddInInvoke(call, argument, handler, method.Parameters[0].Name, handledEvent, semanticModel, context.CancellationToken, out var invokeCall))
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
	static bool TryAddInInvoke(InvocationExpressionSyntax call, ArgumentSyntax argument, ExpressionSyntax handler, string receiverName, IEventSymbol handledEvent, SemanticModel semanticModel, CancellationToken cancellationToken, [NotNullWhen(true)] out InvocationExpressionSyntax? invokeCall)
	{
		invokeCall = null;

		// The handler can use the control already: inside `previewView.OnNavigating(...)`, `webView` can be another one.
		var controlName = GetUnusedName(receiverName, handler);
		var modifier = string.Empty;
		ExpressionSyntax? eventHandler;

		switch (handler)
		{
			case LambdaExpressionSyntax lambda:
				var parameterNames = GetParameterNames(lambda);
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

			case var _ when handledEvent.Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters: [_, IParameterSymbol eventArgs] }
				&& ChooseOverload(AsyncEventHandlerAnalyzer.FindMethods(handler, semanticModel, cancellationToken), eventArgs.Type, semanticModel.Compilation) is IMethodSymbol method
				&& TryCallMethod(handler, method, controlName, eventArgs.Type, semanticModel.Compilation, cancellationToken, out eventHandler):
				break;

			default:
				return false;
		}

		var addHandler = SyntaxFactory.ParseExpression($"{modifier}{controlName} => {controlName}.{handledEvent.Name} += {discard}");
		var newArgument = SyntaxFactory.Argument(addHandler.ReplaceNode(addHandler.DescendantNodes().OfType<AssignmentExpressionSyntax>().Single().Right, eventHandler)).WithTriviaFrom(argument);
		var methodName = call.Expression is MemberAccessExpressionSyntax memberAccess ? memberAccess.Name : ((MemberBindingExpressionSyntax)call.Expression).Name;

		invokeCall = call.ReplaceNodes(new SyntaxNode[] { methodName, argument }, (oldNode, _) => oldNode == argument ? newArgument : SyntaxFactory.IdentifierName("Invoke").WithTriviaFrom(methodName));
		return true;
	}

	/// <summary>Prefers the overload that takes the event args, because one without them can't set the value.</summary>
	static IMethodSymbol? ChooseOverload(IEnumerable<IMethodSymbol> overloads, ITypeSymbol eventArgsType, Compilation compilation)
		=> overloads.FirstOrDefault(method => method.Parameters.Any(parameter => TakesEventArgs(parameter, eventArgsType, compilation)))
			?? overloads.FirstOrDefault(static method => method.Parameters.All(static parameter => parameter.IsOptional));

	static bool TakesEventArgs(IParameterSymbol parameter, ITypeSymbol eventArgsType, Compilation compilation) => compilation.ClassifyCommonConversion(eventArgsType, parameter.Type).IsImplicit;

	/// <summary>Writes the handler for a method such as <c>SaveAsync</c>. It can't when the method needs more than the control and the event args, or could set a value too late.</summary>
	static bool TryCallMethod(ExpressionSyntax methodGroup, IMethodSymbol method, string controlName, ITypeSymbol eventArgsType, Compilation compilation, CancellationToken cancellationToken, [NotNullWhen(true)] out ExpressionSyntax? eventHandler)
	{
		// `Task SaveAsync(CancellationToken token = default)` is called without its token
		var parameters = method.Parameters.TakeWhile(parameter => !parameter.IsOptional || (parameter.Type.SpecialType is not SpecialType.System_Object && TakesEventArgs(parameter, eventArgsType, compilation))).ToImmutableArray();
		var eventArgsName = GetUnusedName(argsName, methodGroup);

		eventHandler = parameters switch
		{
			[] => CallMethod(discard, string.Empty),
			[.., IParameterSymbol last] when !TakesEventArgs(last, eventArgsType, compilation) || CanSetValueTooLate(method, last, compilation, cancellationToken) => null,
			// The event passes its sender as an `object?`, so `+=` warns about a method that takes an `object`
			[{ Type: { SpecialType: SpecialType.System_Object, NullableAnnotation: not NullableAnnotation.NotAnnotated } }, _] when method.ReturnsVoid => methodGroup.WithoutTrivia(),
			[_] => CallMethod(eventArgsName, eventArgsName),
			[_, _] => CallMethod(eventArgsName, $"{controlName}, {eventArgsName}"),
			_ => null
		};

		return eventHandler is not null;

		ExpressionSyntax CallMethod(string parameterName, string arguments)
			=> SyntaxFactory.ParseExpression($"{(method.ReturnsVoid ? string.Empty : "async ")}({discard}, {parameterName}) => {(method.ReturnsVoid ? string.Empty : "await ")}{methodGroup.WithoutTrivia()}({arguments})");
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

	static string[] GetParameterNames(LambdaExpressionSyntax lambda) => lambda switch
	{
		SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.Text],
		ParenthesizedLambdaExpressionSyntax parenthesized => [.. parenthesized.ParameterList.Parameters.Select(static parameter => parameter.Identifier.Text)],
		_ => []
	};

	static ImmutableHashSet<string> GetNames(SyntaxNode code)
		=> code.DescendantTokens().Where(static token => token.IsKind(SyntaxKind.IdentifierToken)).Select(static token => token.ValueText).ToImmutableHashSet(StringComparer.Ordinal);

	internal static string GetUnusedName(string name, SyntaxNode code)
	{
		var usedNames = GetNames(code);
		var unusedName = name;
		for (var number = 1; usedNames.Contains(unusedName); number++)
		{
			unusedName = FormattableString.Invariant($"{name}{number}");
		}

		return unusedName;
	}

	static bool CanSetValueTooLate(IMethodSymbol method, IParameterSymbol eventArgs, Compilation compilation, CancellationToken cancellationToken)
		// The code of an interface or another project can't be read
		=> method.IsAbstract || method.DeclaringSyntaxReferences.IsEmpty || method.DeclaringSyntaxReferences.Any(reference => !compilation.ContainsSyntaxTree(reference.SyntaxTree)
			|| (reference.GetSyntax(cancellationToken) is SyntaxNode declaration
				&& (HasCodeForAnotherPlatform(declaration) || CanSetValueTooLate(declaration, eventArgs.Name, compilation.GetSemanticModel(declaration.SyntaxTree)))));

	// Such code isn't in this syntax tree, so an await or a value in it can't be seen
	static bool HasCodeForAnotherPlatform(SyntaxNode code) => code.DescendantTrivia(code.Span).Any(static trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia));

	/// <summary>Whether a function inside the handler, such as the lambda in <c>Dispatcher.Dispatch(async () => ...)</c>, could set the value. It can run after the handler has returned.</summary>
	static bool CanNestedFunctionSetValue(LambdaExpressionSyntax lambda, SemanticModel semanticModel)
		=> GetParameterNames(lambda).LastOrDefault() is string eventArgsName and not discard
			&& FindUsesThatCanSetValue(lambda.Body, eventArgsName, semanticModel).Any(eventArgs => IsInNestedFunction(eventArgs, lambda.Body));

	/// <summary>Whether the handler does more with its event args than read a number, text or a page below its first await.</summary>
	static bool CanSetValueTooLate(SyntaxNode body, string eventArgsName, SemanticModel semanticModel)
	{
		var firstAwait = FindFirstAwait(body);
		// The second round of a loop runs after the await of the first one
		var loop = firstAwait?.Parent?.AncestorsAndSelf().TakeWhile(ancestor => ancestor != body).LastOrDefault(static ancestor => ancestor is CommonForEachStatementSyntax or ForStatementSyntax or WhileStatementSyntax or DoStatementSyntax);
		var waitsFrom = loop?.SpanStart ?? firstAwait?.SpanStart;

		return FindUsesThatCanSetValue(body, eventArgsName, semanticModel).Any(eventArgs => IsInNestedFunction(eventArgs, body)
			|| (waitsFrom is int start ? GetOutermostExpression(eventArgs).Span.End > start : IsInReturnedTask(eventArgs, body)));
	}

	static IEnumerable<IdentifierNameSyntax> FindUsesThatCanSetValue(SyntaxNode body, string eventArgsName, SemanticModel semanticModel)
	{
		var names = GetNamesOfEventArgs(body, eventArgsName, semanticModel);

		return body.DescendantNodesAndSelf()
			.OfType<IdentifierNameSyntax>()
			.Where(identifier => names.Contains(identifier.Identifier.ValueText) && !ReadsHarmlessValue(identifier, semanticModel));
	}

	/// <summary>Gets the name of the event args, and of each variable that can change them too, such as <c>state</c> in <c>var state = e.State;</c>.</summary>
	static HashSet<string> GetNamesOfEventArgs(SyntaxNode body, string eventArgsName, SemanticModel semanticModel)
	{
		// A symbol's name has no `@`, a lambda parameter's text can have one
		var names = new HashSet<string>(StringComparer.Ordinal) { eventArgsName.TrimStart('@') };

		foreach (var variable in body.DescendantNodes().OfType<VariableDeclaratorSyntax>())
		{
			if (variable.Initializer is EqualsValueClauseSyntax initializer
				&& !IsHarmlessValue(initializer.Value, semanticModel)
				&& initializer.DescendantNodes().OfType<IdentifierNameSyntax>().Any(identifier => names.Contains(identifier.Identifier.ValueText) && !ReadsHarmlessValue(identifier, semanticModel)))
			{
				names.Add(variable.Identifier.ValueText);
			}
		}

		return names;
	}

	static bool ReadsHarmlessValue(IdentifierNameSyntax eventArgs, SemanticModel semanticModel)
		=> eventArgs.Parent is MemberAccessExpressionSyntax property
			&& property.Expression == eventArgs
			&& !(property.Parent is AssignmentExpressionSyntax assignment && assignment.Left == property)
			&& IsHarmlessValue(property, semanticModel);

	/// <summary>Whether a value can't change the event args it comes from: a number, text, a <see cref="Uri"/>, or a page such as <c>e.Modal</c>.</summary>
	static bool IsHarmlessValue(ExpressionSyntax value, SemanticModel semanticModel)
		=> semanticModel.GetTypeInfo(value).Type is ITypeSymbol type
			// A struct can hold an object: the method behind a ValueTask, for example, can still change the event args
			&& (type is { IsUnmanagedType: true } or { SpecialType: SpecialType.System_String }
				|| SymbolEqualityComparer.Default.Equals(type, semanticModel.Compilation.GetTypeByMetadataName("System.Uri"))
				|| (semanticModel.Compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.BindableObject") is INamedTypeSymbol bindableObject && semanticModel.Compilation.ClassifyCommonConversion(type, bindableObject).IsImplicit));

	static bool IsInNestedFunction(SyntaxNode node, SyntaxNode body) => node.Ancestors().TakeWhile(ancestor => ancestor != body).Any(static ancestor => IsFunction(ancestor));

	// Without an await, only what the returned task does can come too late
	static bool IsInReturnedTask(SyntaxNode node, SyntaxNode body) => node.Ancestors().TakeWhile(ancestor => ancestor != body).OfType<StatementSyntax>().FirstOrDefault() is null or ReturnStatementSyntax;

	// In `e.Cancel = !await ConfirmAsync()`, the assignment runs after the await
	static SyntaxNode GetOutermostExpression(SyntaxNode expression) => expression.AncestorsAndSelf().TakeWhile(static node => node is ExpressionSyntax or ArgumentSyntax or BaseArgumentListSyntax).Last();

	static SyntaxToken? FindFirstAwait(SyntaxNode body)
		=> body.DescendantTokens(node => node == body || !IsFunction(node)).Where(static token => token.IsKind(SyntaxKind.AwaitKeyword)).Select(static token => (SyntaxToken?)token).FirstOrDefault();

	static bool IsFunction(SyntaxNode node) => node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax;
}