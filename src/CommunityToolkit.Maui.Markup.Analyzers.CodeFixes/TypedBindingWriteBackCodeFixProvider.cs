using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Fixes MCTM008, MCTM010, MCTM012 and MCTM013. A fix is offered only when the changed call compiles without new warnings and the analyzer no longer reports the binding.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(TypedBindingWriteBackCodeFixProvider)), Shared]
public sealed class TypedBindingWriteBackCodeFixProvider : CodeFixProvider
{
	public const string UseBindTwoWayEquivalenceKey = nameof(BindingFixes.UseBindTwoWay);
	public const string PassSetterEquivalenceKey = nameof(BindingFixes.PassSetter);
	public const string RemoveSetterEquivalenceKey = nameof(BindingFixes.RemoveSetter);
	public const string UseOneWayEquivalenceKey = nameof(BindingFixes.UseOneWay);
	public const string UseBindToOnlyReadEquivalenceKey = nameof(BindingFixes.UseBindToOnlyRead);
	public const string UseBindEquivalenceKey = nameof(BindingFixes.UseBind);
	public const string UseBindWithSetterEquivalenceKey = nameof(BindingFixes.UseBindWithSetter);
	public const string RemoveCastEquivalenceKey = nameof(BindingFixes.RemoveCast);
	public const string UseSelectedItemEquivalenceKey = nameof(BindingFixes.UseSelectedItem);

	public override ImmutableArray<string> FixableDiagnosticIds { get; } =
	[
		TypedBindingWriteBackAnalyzer.NothingToWriteBackDiagnosticId,
		TypedBindingWriteBackAnalyzer.NeverWritesBackDiagnosticId,
		TypedBindingWriteBackAnalyzer.UnwritableSourceDiagnosticId,
		TypedBindingWriteBackAnalyzer.ControlCannotBindTwoWayDiagnosticId
	];

	public override FixAllProvider GetFixAllProvider() => FixAllProvider.Create(static async (context, document, diagnostics) =>
		Enum.TryParse<BindingFixes>(context.CodeActionEquivalenceKey, out var fix)
			? await FixAsync(document, diagnostics, fix, context.CancellationToken).ConfigureAwait(false) ?? document
			: document);

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var cancellationToken = context.CancellationToken;

		foreach (var diagnostic in context.Diagnostics)
		{
			foreach (var (_, problem) in await FindProblemsAsync(context.Document, [diagnostic], cancellationToken).ConfigureAwait(false))
			{
				// The order is the order in the editor's menu: the fixes that keep writing back come first.
				foreach (var fix in new[] { BindingFixes.RemoveCast, BindingFixes.UseSelectedItem, BindingFixes.UseBindTwoWay, BindingFixes.PassSetter, BindingFixes.RemoveSetter, BindingFixes.UseOneWay, BindingFixes.UseBindToOnlyRead, BindingFixes.UseBind, BindingFixes.UseBindWithSetter })
				{
					if (problem.Fixes.HasFlag(fix) && await FixAsync(context.Document, [diagnostic], fix, cancellationToken).ConfigureAwait(false) is Document fixedDocument)
					{
						var controlName = fix is BindingFixes.UseSelectedItem ? await GetControlTypeNameAsync(context.Document, diagnostic, cancellationToken).ConfigureAwait(false) : string.Empty;
						context.RegisterCodeFix(CodeAction.Create(GetTitle(problem, fix, controlName), _ => Task.FromResult(fixedDocument), fix.ToString()), diagnostic);
					}
				}
			}
		}
	}

	static async Task<string> GetControlTypeNameAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

		return root?.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault() is InvocationExpressionSyntax invocation
			&& semanticModel?.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol method
			&& GetControlType(method) is ITypeSymbol controlType
				? controlType.Name
				: string.Empty;
	}

	static ITypeSymbol? GetControlType(IMethodSymbol method)
	{
		var position = method.OriginalDefinition.TypeParameters.Select(static parameter => parameter.Name).ToList().IndexOf("TBindable");

		return position < 0 ? null : method.TypeArguments[position];
	}

	static string GetTitle(BindingProblem problem, BindingFixes fix, string controlName)
	{
		var (format, first, second) = fix switch
		{
			BindingFixes.UseBindTwoWay => (CodeFixResources.UseBindTwoWayTitle, string.Empty, string.Empty),
			BindingFixes.PassSetter => (CodeFixResources.PassSetterTitle, problem.SetterParameterName, string.Empty),
			BindingFixes.RemoveSetter when problem.WritesBack => (CodeFixResources.RemoveSetterAndUseOneWayTitle, problem.SetterParameterName, problem.ModeParameterName),
			BindingFixes.RemoveSetter => (CodeFixResources.RemoveSetterTitle, problem.SetterParameterName, string.Empty),
			BindingFixes.UseOneWay => (CodeFixResources.UseOneWayTitle, problem.ModeParameterName, string.Empty),
			BindingFixes.UseBindToOnlyRead => (CodeFixResources.UseBindToOnlyReadTitle, string.Empty, string.Empty),
			BindingFixes.UseBind => (CodeFixResources.UseBindTitle, string.Empty, string.Empty),
			BindingFixes.RemoveCast => (CodeFixResources.RemoveCastTitle, string.Empty, string.Empty),
			BindingFixes.UseSelectedItem => (CodeFixResources.UseSelectedItemTitle, controlName, string.Empty),
			_ => (CodeFixResources.UseBindWithSetterTitle, string.Empty, string.Empty)
		};

		return string.Format(CultureInfo.InvariantCulture, format, first, second);
	}

	internal static async Task<IReadOnlyList<(InvocationExpressionSyntax Invocation, BindingProblem Problem)>> FindProblemsAsync(Document document, IReadOnlyList<Diagnostic> diagnostics, CancellationToken cancellationToken)
	{
		var found = new List<(InvocationExpressionSyntax, BindingProblem)>();
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return found;
		}

		var registrations = new AppDefaultPropertyRegistrations(semanticModel.Compilation);

		foreach (var diagnostic in diagnostics)
		{
			if (diagnostic.Properties.TryGetValue(TypedBindingWriteBackAnalyzer.GetterParameterNameProperty, out var getterName)
				&& root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault() is InvocationExpressionSyntax invocation
				&& TypedBindingWriteBack.Find(invocation, semanticModel, symbols, registrations, cancellationToken).FirstOrDefault(problem => string.Equals(problem.GetterParameterName, getterName, StringComparison.Ordinal)) is BindingProblem bindingProblem)
			{
				found.Add((invocation, bindingProblem));
			}
		}

		return found;
	}

	/// <summary>Applies one kind of fix to every binding it can fix. Returns null when it changes nothing.</summary>
	static async Task<Document?> FixAsync(Document document, IReadOnlyList<Diagnostic> diagnostics, BindingFixes fix, CancellationToken cancellationToken)
	{
		var found = await FindProblemsAsync(document, diagnostics, cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		if (semanticModel is null || root is null)
		{
			return null;
		}

		var changes = new Dictionary<SyntaxNode, SyntaxNode>();

		foreach (var call in found.GroupBy(static item => item.Invocation, static item => item.Problem))
		{
			var invocation = call.Key;
			var method = (IMethodSymbol)semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol!;

			// An untyped getter can depend on a removed argument for its type, and a binding can need its mode named to keep what it did. The first attempt that works wins.
			foreach (var (doesTypeGetter, doesNameMode) in new[] { (false, false), (true, false), (false, true), (true, true) })
			{
				var argumentList = invocation.ArgumentList;
				var methodName = method.Name;
				var getterNames = new List<string>();

				foreach (var problem in call.Where(problem => problem.Fixes.HasFlag(fix)))
				{
					var change = fix switch
					{
						BindingFixes.UseBindTwoWay => (ChangeToBindTwoWay(argumentList, method, semanticModel, invocation.SpanStart), "BindTwoWay"),
						BindingFixes.UseBindToOnlyRead or BindingFixes.UseBind or BindingFixes.UseBindWithSetter => (ChangeToBind(argumentList, method, problem, fix, doesNameMode, semanticModel, invocation.SpanStart), "Bind"),
						BindingFixes.RemoveCast => (RemoveCast(argumentList, method, problem.GetterParameterName), method.Name),
						BindingFixes.UseSelectedItem => (UseSelectedItem(argumentList, method, semanticModel, invocation.SpanStart), method.Name),
						_ => (ChangeArguments(argumentList, method, problem, fix, doesTypeGetter, semanticModel, invocation.SpanStart), method.Name)
					};

					if (change is (ArgumentListSyntax changed, string changedName))
					{
						argumentList = changed;
						methodName = changedName;
						getterNames.Add(changedName == method.Name ? problem.GetterParameterName : string.Empty);
					}
				}

				if (getterNames.Count is 0 || GetName(invocation) is not SimpleNameSyntax name)
				{
					continue;
				}

				var newName = methodName == method.Name ? name : Rename(name, methodName);
				var changedInvocation = invocation.ReplaceNodes([name, (SyntaxNode)invocation.ArgumentList], (original, _) => original == name ? newName : argumentList);

				if (await IsFixedAsync(document, root, invocation, changedInvocation, getterNames, cancellationToken).ConfigureAwait(false))
				{
					changes[invocation.ArgumentList] = argumentList;
					changes[name] = newName;
					break;
				}
			}
		}

		return changes.Count is 0
			? null
			: document.WithSyntaxRoot(root.ReplaceNodes(changes.Keys, (original, _) => changes[original]));
	}

	static SimpleNameSyntax? GetName(InvocationExpressionSyntax invocation) => invocation.Expression switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
		_ => invocation.Expression as SimpleNameSyntax
	};

	static SimpleNameSyntax Rename(SimpleNameSyntax name, string methodName)
		=> name.WithIdentifier(SyntaxFactory.Identifier(methodName).WithTriviaFrom(name.Identifier));

	static string GetParameterName(ArgumentListSyntax argumentList, IMethodSymbol method, ArgumentSyntax argument)
		=> argument.NameColon?.Name.Identifier.ValueText ?? method.Parameters[argumentList.Arguments.IndexOf(argument)].Name;

	/// <summary>Changes a Bind whose arguments the analyzer found BindTwoWay takes.</summary>
	static ArgumentListSyntax ChangeToBindTwoWay(ArgumentListSyntax argumentList, IMethodSymbol method, SemanticModel semanticModel, int position)
	{
		var dropped = argumentList.Arguments
			.Select((argument, index) => (Argument: argument, Index: index))
			.Where(item => GetParameterName(argumentList, method, item.Argument) is "mode" || TypedBindingCall.IsNullOrDefaultLiteral(item.Argument.Expression))
			.Select(static item => item.Index)
			.ToList();

		var changed = TypeGetterParameter(argumentList, method, "getter", semanticModel, position) ?? argumentList;

		foreach (var index in Enumerable.Reverse(dropped))
		{
			changed = ArgumentListEditor.Delete(changed, changed.Arguments[index]);
		}

		return changed.Arguments.FirstOrDefault(static argument => argument.NameColon?.Name.Identifier.ValueText is "getter") is ArgumentSyntax getter
			? ArgumentListEditor.Name(changed, getter, "sourceProperty")
			: changed;
	}

	static ArgumentListSyntax? ChangeToBind(ArgumentListSyntax argumentList, IMethodSymbol method, BindingProblem problem, BindingFixes fix, bool doesNameMode, SemanticModel semanticModel, int position)
	{
		var isWithSetter = fix is BindingFixes.UseBindWithSetter;
		if (isWithSetter && problem.PassSetterLambda is null)
		{
			return null;
		}

		var changed = argumentList;
		var getterIndex = -1;

		for (var index = argumentList.Arguments.Count - 1; index >= 0; index--)
		{
			var argument = changed.Arguments[index];
			var parameterName = GetParameterName(argumentList, method, argumentList.Arguments[index]);

			switch (parameterName)
			{
				case "sourceProperty":
					getterIndex = index;
					if (argument.NameColon is not null)
					{
						changed = ArgumentListEditor.Name(changed, argument, "getter");
					}

					break;
				case "targetProperty":
					break;
				// A binding that only reads never calls convertBack.
				case "convertBack" when !isWithSetter:
					changed = ArgumentListEditor.Delete(changed, argument);
					break;
				// Bind's parameters after the getter come in another order.
				default:
					changed = ArgumentListEditor.Name(changed, argument, parameterName);
					break;
			}
		}

		if (getterIndex < 0)
		{
			return null;
		}

		if (isWithSetter)
		{
			changed = ArgumentListEditor.Insert(changed, changed.Arguments[getterIndex], "setter", SyntaxFactory.ParseExpression(problem.PassSetterLambda!));
		}

		var needsMode = isWithSetter ? problem.NeedsTwoWayMode : problem.NeedsOneWayMode;
		if (!doesNameMode && !needsMode)
		{
			return changed;
		}

		var parameter = method.Parameters.FirstOrDefault(static item => item.Name is "source");
		var bindingModeType = semanticModel.Compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.BindingMode");
		if (parameter is null || bindingModeType is null)
		{
			return null;
		}

		var mode = SyntaxFactory.ParseExpression($"{bindingModeType.ToMinimalDisplayString(semanticModel, position)}.{(isWithSetter ? "TwoWay" : "OneWay")}");
		var after = isWithSetter ? changed.Arguments[getterIndex + 1] : null;

		return ArgumentListEditor.Insert(changed, after, "mode", mode);
	}

	static ArgumentListSyntax? RemoveCast(ArgumentListSyntax argumentList, IMethodSymbol method, string getterName)
	{
		if (TypedBindingCall.FindArgument(argumentList, method, getterName) is not { Expression: LambdaExpressionSyntax { ExpressionBody: ExpressionSyntax body } lambda } getter)
		{
			return null;
		}

		var cast = body.DescendantNodesAndSelf().OfType<CastExpressionSyntax>().FirstOrDefault();

		return cast is null
			? null
			: ArgumentListEditor.Replace(argumentList, getter, lambda.ReplaceNode(body, cast.Expression.WithTriviaFrom(body)));
	}

	static ArgumentListSyntax? UseSelectedItem(ArgumentListSyntax argumentList, IMethodSymbol method, SemanticModel semanticModel, int position)
	{
		if (GetControlType(method) is not ITypeSymbol controlType)
		{
			return null;
		}

		var property = SyntaxFactory.ParseExpression($"{controlType.ToMinimalDisplayString(semanticModel, position)}.SelectedItemProperty");

		return TypedBindingCall.FindArgument(argumentList, method, "targetProperty") is ArgumentSyntax target
			? ArgumentListEditor.Replace(argumentList, target, property)
			: ArgumentListEditor.InsertFirst(argumentList, property);
	}

	static ArgumentListSyntax? ChangeArguments(ArgumentListSyntax argumentList, IMethodSymbol method, BindingProblem problem, BindingFixes fix, bool doesTypeGetter, SemanticModel semanticModel, int position)
	{
		ArgumentSyntax? Find(string parameterName) => TypedBindingCall.FindArgument(argumentList, method, parameterName);

		ArgumentListSyntax UseOneWay(ArgumentListSyntax list)
		{
			var modeType = method.Parameters.First(parameter => string.Equals(parameter.Name, problem.ModeParameterName, StringComparison.Ordinal)).Type;
			var oneWay = SyntaxFactory.ParseExpression($"{modeType.ToMinimalDisplayString(semanticModel, position)}.OneWay");

			return TypedBindingCall.FindArgument(list, method, problem.ModeParameterName) is ArgumentSyntax mode
				? ArgumentListEditor.Replace(list, mode, oneWay)
				: ArgumentListEditor.Insert(list, null, problem.ModeParameterName, oneWay);
		}

		switch (fix)
		{
			case BindingFixes.PassSetter when problem.PassSetterLambda is string lambda:
				var setter = SyntaxFactory.ParseExpression(lambda);
				return Find(problem.SetterParameterName) is ArgumentSyntax existing
					? ArgumentListEditor.Replace(argumentList, existing, setter)
					: ArgumentListEditor.Insert(argumentList, FindArgumentBeforeSetter(argumentList, Find(problem.GetterParameterName)!), problem.SetterParameterName, setter);

			case BindingFixes.RemoveSetter:
				var changed = ArgumentListEditor.Remove(argumentList, Find(problem.SetterParameterName)!);
				if (problem.SetterParameterName is "setter" && TypedBindingCall.FindArgument(changed, method, "convertBack") is ArgumentSyntax convertBack
					&& !TypedBindingCall.IsNullOrDefaultLiteral(convertBack.Expression))
				{
					changed = ArgumentListEditor.Remove(changed, convertBack);
				}

				if (problem.WritesBack)
				{
					changed = UseOneWay(changed);
				}

				return doesTypeGetter ? TypeGetterParameter(changed, method, problem.GetterParameterName, semanticModel, position) : changed;

			case BindingFixes.UseOneWay:
				return UseOneWay(argumentList);

			default:
				return null;
		}
	}

	// A named argument can't stand before a positional one, such as the handlers.
	static ArgumentSyntax FindArgumentBeforeSetter(ArgumentListSyntax argumentList, ArgumentSyntax getter)
	{
		var lastPositional = argumentList.Arguments.LastOrDefault(static argument => argument.NameColon is null);

		return lastPositional is not null && argumentList.Arguments.IndexOf(lastPositional) > argumentList.Arguments.IndexOf(getter)
			? lastPositional
			: getter;
	}

	static ArgumentListSyntax? TypeGetterParameter(ArgumentListSyntax argumentList, IMethodSymbol method, string getterName, SemanticModel semanticModel, int position)
	{
		var getterType = (INamedTypeSymbol)method.Parameters.First(parameter => string.Equals(parameter.Name, getterName, StringComparison.Ordinal)).Type;
		if (getterType.TypeArguments is not [INamedTypeSymbol { TypeArguments: [ITypeSymbol itemType, ..] }]
			|| TypedBindingCall.FindArgument(argumentList, method, getterName) is not { Expression: LambdaExpressionSyntax lambda } getter)
		{
			return null;
		}

		var parameter = lambda switch
		{
			SimpleLambdaExpressionSyntax simple => simple.Parameter,
			ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [{ Type: null } only] } => only,
			_ => null
		};

		if (parameter is null || lambda.ExpressionBody is not ExpressionSyntax body)
		{
			return null;
		}

		var typeName = itemType.ToMinimalDisplayString(semanticModel, position);
		var typed = SyntaxFactory.ParenthesizedLambdaExpression(
				SyntaxFactory.ParameterList(SyntaxFactory.SingletonSeparatedList(parameter.WithoutTrivia().WithType(SyntaxFactory.ParseTypeName(typeName).WithTrailingTrivia(SyntaxFactory.Space))))
					.WithTrailingTrivia(SyntaxFactory.Space),
				body)
			.WithModifiers(lambda.Modifiers)
			.WithArrowToken(lambda.ArrowToken)
			.WithTriviaFrom(lambda);

		return ArgumentListEditor.Replace(argumentList, getter, typed);
	}

	/// <param name="getterNames">The getters whose problems must be gone; an empty name stands for every binding of a call whose method changed.</param>
	static async Task<bool> IsFixedAsync(Document document, SyntaxNode root, InvocationExpressionSyntax invocation, InvocationExpressionSyntax changedCall, IReadOnlyList<string> getterNames, CancellationToken cancellationToken)
	{
		var annotation = new SyntaxAnnotation();
		var changedDocument = document.WithSyntaxRoot(root.ReplaceNode(invocation, changedCall.WithAdditionalAnnotations(annotation)));
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var changedSemanticModel = await changedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var changedRoot = await changedDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

		if (semanticModel is null
			|| changedSemanticModel is null
			|| changedRoot?.GetAnnotatedNodes(annotation).FirstOrDefault() is not InvocationExpressionSyntax changedInvocation
			|| !MarkupSymbols.TryCreate(changedSemanticModel.Compilation, out var symbols)
			|| changedSemanticModel.GetSymbolInfo(changedInvocation, cancellationToken).Symbol is null)
		{
			return false;
		}

		return !HasNewWarnings(semanticModel, invocation, changedSemanticModel, changedInvocation, cancellationToken)
			&& !TypedBindingWriteBack.Find(changedInvocation, changedSemanticModel, symbols, new AppDefaultPropertyRegistrations(changedSemanticModel.Compilation), cancellationToken)
				.Any(problem => getterNames.Contains(string.Empty) || getterNames.Contains(problem.GetterParameterName));
	}

	internal static bool HasNewWarnings(SemanticModel semanticModel, SyntaxNode node, SemanticModel changedSemanticModel, SyntaxNode changedNode, CancellationToken cancellationToken)
	{
		var problems = CountProblems(semanticModel, node);

		return CountProblems(changedSemanticModel, changedNode).Any(problem => !problems.TryGetValue(problem.Key, out var count) || problem.Value > count);

		Dictionary<string, int> CountProblems(SemanticModel model, SyntaxNode counted)
			=> model.GetDiagnostics(counted.Span, cancellationToken)
				.Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
				.GroupBy(static diagnostic => diagnostic.Id, StringComparer.Ordinal)
				.ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);
	}
}