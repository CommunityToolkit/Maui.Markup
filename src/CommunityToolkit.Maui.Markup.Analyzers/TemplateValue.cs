using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A value that code gives to a template property, and the type of the property or parameter that takes it.</summary>
readonly record struct TemplateValue(TemplateProperty Property, ExpressionSyntax Expression, ITypeSymbol ParameterType)
{
	/// <summary>Finds what this value creates that its property can never use.</summary>
	public IEnumerable<CreatedContent> FindWrongContent(SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
		=> Property.ContentTypeName is string contentTypeName && symbols.FindControlsType(contentTypeName) is INamedTypeSymbol neededType
			? CreatedContent.Find(Expression, ParameterType, semanticModel, symbols, cancellationToken)
				.Where(content => BindingContextResolver.IsProvableType(content.Type) && !semanticModel.Compilation.ClassifyConversion(content.Type, neededType).Exists)
			: [];

	/// <summary>Whether this is a template for a property that takes what it shows itself, as in <c>.Header(new DataTemplate(...))</c>. .NET MAUI never creates its content.</summary>
	public bool IsTemplateForValueProperty(SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
		=> Property.ContentTypeName is null
			&& symbols.DerivesFrom(semanticModel.GetTypeInfo(Expression, cancellationToken).Type, symbols.DataTemplate);

	/// <summary>Whether this is a function for a property that takes what it shows itself, as in <c>.Header(() => new Label())</c>. It converts to object, so the compiler accepts it.</summary>
	public bool IsFunctionForValueProperty(SemanticModel semanticModel, CancellationToken cancellationToken)
		=> Property.ContentTypeName is null
			&& FluentChain.StripParentheses(Expression) is ExpressionSyntax function
			&& (function is AnonymousFunctionExpressionSyntax || (function is SimpleNameSyntax or MemberAccessExpressionSyntax && !semanticModel.GetMemberGroup(function, cancellationToken).IsEmpty));

	/// <summary>Whether this is a DataTemplateSelector for a layout's ItemTemplate, which only takes one as its ItemTemplateSelector.</summary>
	public bool IsSelectorForItemTemplateOfLayout(SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
		=> Property is { OwnerName: "BindableLayout", Name: "ItemTemplate" }
			&& symbols.DerivesFrom(semanticModel.GetTypeInfo(Expression, cancellationToken).Type, symbols.DataTemplateSelector);
}