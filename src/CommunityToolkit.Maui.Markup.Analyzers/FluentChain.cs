using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A fluent chain such as <c>new Label { ... }.Text("a").Bind(...)</c>: its root expression and its calls in the order they run.</summary>
sealed class FluentChain
{
	FluentChain(ExpressionSyntax root, IReadOnlyList<InvocationExpressionSyntax> calls)
	{
		Root = root;
		Calls = calls;
		Outermost = calls.Count > 0 ? calls[calls.Count - 1] : root;
	}

	public ExpressionSyntax Root { get; }

	public IReadOnlyList<InvocationExpressionSyntax> Calls { get; }

	/// <summary>The whole chain: the expression whose value is placed somewhere, such as in a parent's Content.</summary>
	public ExpressionSyntax Outermost { get; }

	public static FluentChain FromCall(InvocationExpressionSyntax call)
	{
		var calls = new List<InvocationExpressionSyntax>();
		var root = CollectCallsBelow(call, calls);
		calls.Reverse();
		CollectCallsAbove(call, calls);

		return new FluentChain(root, calls);
	}

	public static FluentChain FromRoot(ExpressionSyntax root)
	{
		var calls = new List<InvocationExpressionSyntax>();
		CollectCallsAbove(root, calls);

		return new FluentChain(root, calls);
	}

	/// <summary>Gets the expression a fluent call is made on: <c>label</c> in <c>label.Bind(...)</c>.</summary>
	public static ExpressionSyntax? GetReceiver(InvocationExpressionSyntax call)
		=> call.Expression is MemberAccessExpressionSyntax memberAccess && memberAccess.IsKind(SyntaxKind.SimpleMemberAccessExpression)
			? StripParentheses(memberAccess.Expression)
			: null;

	public int IndexOf(InvocationExpressionSyntax call)
	{
		for (var index = 0; index < Calls.Count; index++)
		{
			if (Calls[index] == call)
			{
				return index;
			}
		}

		return -1;
	}

	public static ExpressionSyntax StripParentheses(ExpressionSyntax expression)
	{
		while (expression is ParenthesizedExpressionSyntax parenthesized)
		{
			expression = parenthesized.Expression;
		}

		return expression;
	}

	// `#if IOS .Padding(20) #endif` as the last call is disabled text in front of the next token on the other platforms. A comment can stand in front of its dot.
	public static bool IsContinuedByCallOfAnotherPlatform(SyntaxNode chain)
		=> chain.GetLastToken().GetNextToken().LeadingTrivia.Any(static trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia)
			&& SyntaxFactory.ParseTokens(trivia.ToString()).FirstOrDefault().IsKind(SyntaxKind.DotToken));

	/// <summary>Gets the node that contains the expression, skipping any parentheses around it.</summary>
	public static SyntaxNode? GetContainingNode(ExpressionSyntax expression, out ExpressionSyntax outermostExpression)
	{
		outermostExpression = expression;
		while (outermostExpression.Parent is ParenthesizedExpressionSyntax parenthesized)
		{
			outermostExpression = parenthesized;
		}

		return outermostExpression.Parent;
	}

	static ExpressionSyntax CollectCallsBelow(InvocationExpressionSyntax call, List<InvocationExpressionSyntax> calls)
	{
		ExpressionSyntax current = call;
		while (current is InvocationExpressionSyntax invocation && GetReceiver(invocation) is ExpressionSyntax receiver)
		{
			calls.Add(invocation);
			current = receiver;
		}

		return current;
	}

	static void CollectCallsAbove(ExpressionSyntax expression, List<InvocationExpressionSyntax> calls)
	{
		var current = expression;
		while (GetContainingNode(current, out var outermost) is MemberAccessExpressionSyntax memberAccess
			&& memberAccess.IsKind(SyntaxKind.SimpleMemberAccessExpression)
			&& memberAccess.Expression == outermost
			&& memberAccess.Parent is InvocationExpressionSyntax invocation
			&& invocation.Expression == memberAccess)
		{
			calls.Add(invocation);
			current = invocation;
		}
	}
}