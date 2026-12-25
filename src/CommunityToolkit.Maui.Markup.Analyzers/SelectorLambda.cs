using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A lambda that chooses the template of each item: the one given to Markup's <c>ItemTemplateSelector</c> or to a <c>FuncDataTemplateSelector</c>.</summary>
/// <param name="Place">The call or creation that gets the lambda.</param>
/// <param name="NewTemplates">The returned values that create a template, in the order of the code.</param>
readonly record struct SelectorLambda(ExpressionSyntax Place, AnonymousFunctionExpressionSyntax Lambda, ITypeSymbol ItemType, IReadOnlyList<ExpressionSyntax> NewTemplates)
{
	const string itemTemplateSelector = "ItemTemplateSelector";
	const string funcDataTemplateSelector = "FuncDataTemplateSelector";

	/// <summary>Finds a lambda of this call or creation that returns a template that it creates itself.</summary>
	public static bool TryFindWithNewTemplates(SyntaxNode place, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken, [NotNullWhen(true)] out SelectorLambda? selectorLambda)
	{
		selectorLambda = null;

		// Names and syntax first, because almost no call in an app reaches the semantic model
		var arguments = place switch
		{
			InvocationExpressionSyntax call when IsNamed(call.Expression, itemTemplateSelector) => call.ArgumentList,
			ObjectCreationExpressionSyntax creation when IsNamed(creation.Type, funcDataTemplateSelector) => creation.ArgumentList,
			ImplicitObjectCreationExpressionSyntax creation => creation.ArgumentList,
			_ => null
		};

		if (arguments is null)
		{
			return false;
		}

		foreach (var argument in arguments.Arguments)
		{
			if (FluentChain.StripParentheses(argument.Expression) is not AnonymousFunctionExpressionSyntax lambda)
			{
				continue;
			}

			var createdValues = CreatedContent.GetReturnedValues(lambda)
				.SelectMany(CreatedContent.GetBranchesOrSelf)
				.Where(static returned => GetRoot(returned) is BaseObjectCreationExpressionSyntax)
				.ToList();

			if (createdValues.Count is 0
				|| semanticModel.GetSymbolInfo(place, cancellationToken).Symbol is not IMethodSymbol { Parameters: [.., IParameterSymbol parameter] } method
				|| !IsMarkupSelectorMethod(method, symbols)
				|| parameter.Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters: [var item, ..] })
			{
				continue;
			}

			var newTemplates = createdValues.Where(returned => IsNewTemplate(returned, semanticModel, symbols, cancellationToken)).ToList();
			if (newTemplates.Count > 0)
			{
				selectorLambda = new((ExpressionSyntax)place, lambda, item.Type, newTemplates);
				return true;
			}
		}

		return false;
	}

	static bool IsMarkupSelectorMethod(IMethodSymbol method, MarkupSymbols symbols)
		=> method.MethodKind is MethodKind.Constructor
			? SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, symbols.FuncDataTemplateSelector)
			: symbols.IsMarkupMethod(method, symbols.ItemsViewExtensions, itemTemplateSelector);

	static bool IsNewTemplate(ExpressionSyntax returned, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		var type = semanticModel.GetTypeInfo(GetRoot(returned), cancellationToken).Type;

		// A selector is a DataTemplate too, but .NET MAUI throws when a selector returns one
		return symbols.DerivesFrom(type, symbols.DataTemplate)
			&& !symbols.DerivesFrom(type, symbols.DataTemplateSelector)
			// Another method can return a template that it keeps
			&& (returned is not InvocationExpressionSyntax lastCall
				|| FluentChain.FromCall(lastCall).Calls.All(call => semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method && symbols.IsMarkupFluentMethod(method)
					// Assign and Invoke can store the template
					&& !SymbolEqualityComparer.Default.Equals(method.ContainingType, symbols.ObjectExtensions)));
	}

	static ExpressionSyntax GetRoot(ExpressionSyntax returned)
		=> returned is InvocationExpressionSyntax lastCall ? FluentChain.FromCall(lastCall).Root : returned;

	static bool IsNamed(ExpressionSyntax expression, string name)
		=> expression switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
			MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
			QualifiedNameSyntax qualifiedName => qualifiedName.Right,
			AliasQualifiedNameSyntax aliasQualifiedName => aliasQualifiedName.Name,
			_ => expression as SimpleNameSyntax
		} is SimpleNameSyntax simpleName && string.Equals(simpleName.Identifier.ValueText, name, StringComparison.Ordinal);
}