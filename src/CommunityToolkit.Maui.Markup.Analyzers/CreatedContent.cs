using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>What a template creates: its type, and the code that names or creates it.</summary>
/// <param name="Template">The template, or the lambda that a Markup method makes one of.</param>
readonly record struct CreatedContent(ITypeSymbol Type, ExpressionSyntax Creator, ExpressionSyntax Template)
{
	/// <summary>Finds everything that a value for a template property creates. It finds nothing for a template from elsewhere, such as a field.</summary>
	/// <param name="parameterType">The type of the property or parameter that takes the value.</param>
	public static IEnumerable<CreatedContent> Find(ExpressionSyntax value, ITypeSymbol parameterType, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		var template = FluentChain.StripParentheses(value);

		if (parameterType.TypeKind is TypeKind.Delegate)
		{
			return FindReturned(template, template, semanticModel, cancellationToken);
		}

		var chain = template is InvocationExpressionSyntax lastCall ? FluentChain.FromCall(lastCall) : FluentChain.FromRoot(template);
		if (chain.Root is not BaseObjectCreationExpressionSyntax { Initializer: null } creation
			|| semanticModel.GetTypeInfo(creation, cancellationToken).Type is not INamedTypeSymbol templateType)
		{
			return [];
		}

		if (symbols.IsTemplateSelector(templateType))
		{
			return chain.Calls
				.SelectMany(call => semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { Parameters: [.., IParameterSymbol templateParameter] } method
					&& symbols.IsTemplateSelector(method.ContainingType)
					&& TypedBindingCall.FindArgument(call, method, templateParameter.Name) is ArgumentSyntax templateArgument
					? Find(templateArgument.Expression, templateParameter.Type, semanticModel, symbols, cancellationToken)
					: []);
		}

		if (creation is ObjectCreationExpressionSyntax { Type: TypeSyntax createdType } && symbols.IsTemplateOfContentType(templateType))
		{
			return [new(templateType.TypeArguments[0], GetTypeArgument(createdType), template)];
		}

		if (creation.ArgumentList?.Arguments is not [var argument]
			|| !symbols.IsDataTemplateOrControlTemplate(templateType))
		{
			return [];
		}

		return FluentChain.StripParentheses(argument.Expression) is TypeOfExpressionSyntax typeOf
			? semanticModel.GetTypeInfo(typeOf.Type, cancellationToken).Type is ITypeSymbol contentType ? [new(contentType, typeOf.Type, template)] : []
			: FindReturned(argument.Expression, template, semanticModel, cancellationToken);
	}

	static IEnumerable<CreatedContent> FindReturned(ExpressionSyntax createContent, ExpressionSyntax template, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		var strippedCreateContent = FluentChain.StripParentheses(createContent);

		return strippedCreateContent switch
		{
			AnonymousFunctionExpressionSyntax => GetReturnedValues(strippedCreateContent)
				.SelectMany(returned => GetChoices(returned, semanticModel, cancellationToken))
				.Select(returned => (Value: returned, semanticModel.GetTypeInfo(returned, cancellationToken).Type))
				.Where(static returned => returned.Type is not null)
				.Select(returned => new CreatedContent(returned.Type!, returned.Value, template)),
			// Only a method name: for a call, the symbol is the called method, whose return type is the function itself
			SimpleNameSyntax or MemberAccessExpressionSyntax when semanticModel.GetSymbolInfo(strippedCreateContent, cancellationToken).Symbol is IMethodSymbol method
				=> [new(method.ReturnType, strippedCreateContent, template)],
			_ => []
		};
	}

	// A conditional or switch expression whose values share no type has none of its own, so each value counts
	static IEnumerable<ExpressionSyntax> GetChoices(ExpressionSyntax returned, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		IEnumerable<ExpressionSyntax> choices = returned switch
		{
			ConditionalExpressionSyntax conditional => [conditional.WhenTrue, conditional.WhenFalse],
			SwitchExpressionSyntax switchExpression => switchExpression.Arms.Select(static arm => arm.Expression),
			_ => []
		};

		return choices.Any() && semanticModel.GetTypeInfo(returned, cancellationToken).Type is null
			? choices.SelectMany(choice => GetChoices(FluentChain.StripParentheses(choice), semanticModel, cancellationToken))
			: [returned];
	}

	static IEnumerable<ExpressionSyntax> GetReturnedValues(ExpressionSyntax function) => function switch
	{
		LambdaExpressionSyntax { ExpressionBody: ExpressionSyntax value } => [FluentChain.StripParentheses(value)],
		AnonymousFunctionExpressionSyntax { Block: BlockSyntax body } => body
			.DescendantNodes(static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
			.OfType<ReturnStatementSyntax>()
			.Select(static statement => statement.Expression)
			.OfType<ExpressionSyntax>()
			.Select(FluentChain.StripParentheses),
		_ => []
	};

	static TypeSyntax GetTypeArgument(TypeSyntax genericType)
		=> genericType.DescendantNodesAndSelf().OfType<GenericNameSyntax>().First().TypeArgumentList.Arguments[0];
}