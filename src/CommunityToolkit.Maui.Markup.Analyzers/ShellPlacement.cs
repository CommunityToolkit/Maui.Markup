using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds the object that a page or a Shell item is placed in.</summary>
static class ShellPlacement
{
	/// <summary>Finds the <c>Items(...)</c> or <c>Content(...)</c> call that gets the object, also inside a list or on one side of <c>?:</c>.</summary>
	public static InvocationExpressionSyntax? FindPlacingCall(ExpressionSyntax child, SemanticModel semanticModel, MarkupSymbols symbols)
	{
		var container = child.Parent;
		while (container is ParenthesizedExpressionSyntax or ConditionalExpressionSyntax or CollectionElementSyntax or CollectionExpressionSyntax)
		{
			container = container.Parent;
		}

		return container is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax } call }
			&& semanticModel.GetSymbolInfo(call).Symbol is IMethodSymbol { Name: "Items" or "Content", ContainingType.Name: "ShellExtensions" or "ShellItemExtensions" or "ShellSectionExtensions" or "ShellContentExtensions" } method
			&& symbols.IsMarkupFluentMethod(method) ? call : null;
	}
}