using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Code that can write a resource. Only the compilation knows where it writes, and the value of a key that isn't a literal.</summary>
sealed record ResourceWrite(SyntaxNode Member, ExpressionSyntax Key, ExpressionSyntax Value);

/// <summary>Finds every <c>Add(key, value)</c>, <c>{ key, value }</c> and <c>[key] = value</c> of one C# file. It needs no compilation, so the result can be kept for as long as the file doesn't change.</summary>
static class CSharpResourceReader
{
	public static ImmutableArray<ResourceWrite> Read(SyntaxTree tree)
	{
		var writes = ImmutableArray.CreateBuilder<ResourceWrite>();

		foreach (var node in tree.GetRoot().DescendantNodes())
		{
			switch (node)
			{
				case InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 2 } arguments } call when GetMethodName(call) is "Add":
					var isValueFirst = arguments[0].NameColon?.Name.Identifier.ValueText is "value";
					AddWrite(call, arguments[isValueFirst ? 1 : 0].Expression, arguments[isValueFirst ? 0 : 1].Expression);
					break;

				case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression):
					var indexArguments = assignment.Left switch
					{
						ElementAccessExpressionSyntax elementAccess => elementAccess.ArgumentList.Arguments,
						ImplicitElementAccessSyntax implicitAccess => implicitAccess.ArgumentList.Arguments,
						ElementBindingExpressionSyntax elementBinding => elementBinding.ArgumentList.Arguments,
						_ => default
					};

					if (indexArguments.Count is 1)
					{
						AddWrite(assignment.Left, indexArguments[0].Expression, assignment.Right);
					}

					break;

				case InitializerExpressionSyntax { Expressions: { Count: 2 } expressions, Parent: InitializerExpressionSyntax parent } element
					when element.IsKind(SyntaxKind.ComplexElementInitializerExpression) && parent.IsKind(SyntaxKind.CollectionInitializerExpression):
					AddWrite(element, expressions[0], expressions[1]);
					break;
			}
		}

		return writes.ToImmutable();

		void AddWrite(SyntaxNode member, ExpressionSyntax key, ExpressionSyntax value)
		{
			if (CanBeConstantString(key))
			{
				writes.Add(new ResourceWrite(member, key, value));
			}
		}
	}

	// Binding every other key, such as the index of an array, would cost on each edit
	static bool CanBeConstantString(ExpressionSyntax key) => key switch
	{
		LiteralExpressionSyntax literal => literal.Token.Value is string,
		IdentifierNameSyntax or MemberAccessExpressionSyntax or InterpolatedStringExpressionSyntax or BinaryExpressionSyntax => true,
		ParenthesizedExpressionSyntax or CastExpressionSyntax or ConditionalExpressionSyntax => true,
		PostfixUnaryExpressionSyntax postfix => postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression),
		InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } } => true,
		_ => false
	};

	static string? GetMethodName(InvocationExpressionSyntax call) => call.Expression switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
		SimpleNameSyntax name => name.Identifier.ValueText,
		_ => null
	};
}
