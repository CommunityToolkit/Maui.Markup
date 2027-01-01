using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Code that sets a BindingContext: an assignment, or Markup's <c>BindingContext(value)</c>.</summary>
/// <param name="Expression">The assignment or the call.</param>
/// <param name="Value">The new context, when the code settles it.</param>
/// <param name="IsSimpleWriteOfThis">Whether it replaces the context of the object that the code is in.</param>
/// <param name="Statement">The statement or constructor expression body that is nothing but this write, with the calls chained to it.</param>
readonly record struct BindingContextWrite(ExpressionSyntax Expression, ExpressionSyntax? Value, bool IsSimpleWriteOfThis, SyntaxNode? Statement);

sealed partial class BindingContextResolver
{
	const string bindingContextMethodName = "BindingContext";

	static bool IsNamedBindingContext(InvocationExpressionSyntax call)
		=> call.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: bindingContextMethodName }
			or MemberBindingExpressionSyntax { Name.Identifier.ValueText: bindingContextMethodName };

	static ExpressionSyntax? GetContextArgument(InvocationExpressionSyntax? contextCall)
		=> contextCall?.ArgumentList.Arguments is [ArgumentSyntax argument] ? argument.Expression : null;

	static ExpressionSyntax? GetExpression(SyntaxNode statement)
		=> statement switch
		{
			ExpressionStatementSyntax expressionStatement => expressionStatement.Expression,
			ArrowExpressionClauseSyntax expressionBody => expressionBody.Expression,
			_ => null
		};

	// The statement or expression body that is nothing but this expression
	static SyntaxNode? GetOwnStatement(ExpressionSyntax expression)
		=> expression.Parent is ExpressionStatementSyntax or ArrowExpressionClauseSyntax ? expression.Parent : null;

	bool IsBindingContextCall(InvocationExpressionSyntax call)
		=> IsNamedBindingContext(call)
			&& semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
			&& symbols.IsMarkupFluentMethod(method);

	/// <summary>Whether this call replaces the context of an object that other code holds, unlike <c>new Label().BindingContext(company)</c>.</summary>
	bool IsBindingContextCallOnExistingObject(InvocationExpressionSyntax call)
		=> IsBindingContextCall(call)
			&& !(FluentChain.FromCall(call).Root is BaseObjectCreationExpressionSyntax creation && !GetsExistingView(creation));

	// `this.BindingContext(person).UseCompany(company)`
	bool CouldChainedCallChangeContext(SyntaxNode contextStatement)
		=> GetExpression(contextStatement) is InvocationExpressionSyntax lastCall
			&& !AreCallsSafe(FluentChain.FromCall(lastCall).Calls.Where(call => !IsBindingContextCall(call)));

	IEnumerable<BindingContextWrite> FindBindingContextWrites(SyntaxNode code)
	{
		foreach (var node in code.DescendantNodes())
		{
			if (node is AssignmentExpressionSyntax assignment && IsBindingContextWrite(assignment))
			{
				var isSimpleWriteOfThis = assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsThisMember(assignment.Left);
				yield return new(assignment, assignment.Right, isSimpleWriteOfThis, GetOwnStatement(assignment));
			}
			else if (node is InvocationExpressionSyntax call && IsBindingContextCallOnExistingObject(call))
			{
				var chain = FluentChain.FromCall(call);
				yield return new(call, GetContextArgument(call), chain.Root is ThisExpressionSyntax or BaseExpressionSyntax, GetOwnStatement(chain.Outermost));
			}
		}
	}

	/// <summary>Whether these calls keep the context of their object, except for one <c>BindingContext(value)</c> at most.</summary>
	/// <param name="calls">The calls of one chain.</param>
	/// <param name="contextCall">The <c>BindingContext(value)</c> call, or null when there is none.</param>
	bool TryGetSingleContextCall(IEnumerable<InvocationExpressionSyntax> calls, out InvocationExpressionSyntax? contextCall)
	{
		var foundCall = calls.FirstOrDefault(IsBindingContextCall);
		contextCall = foundCall;
		return AreCallsSafe(calls.Where(call => call != foundCall));
	}

	/// <summary>Whether this statement only sets the context of a local: <c>label.BindingContext = person;</c> or <c>label.BindingContext(person).FontSize(12);</c></summary>
	bool TryGetContextWriteToLocal(StatementSyntax statement, [NotNullWhen(true)] out IdentifierNameSyntax? target, [NotNullWhen(true)] out ExpressionSyntax? value)
	{
		target = null;
		value = null;

		switch ((statement as ExpressionStatementSyntax)?.Expression)
		{
			case AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax assignedLocal } } assignment
				when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsBindingContextWrite(assignment):
				target = assignedLocal;
				value = assignment.Right;
				return true;

			case InvocationExpressionSyntax lastCall:
				var chain = FluentChain.FromCall(lastCall);
				if (chain.Root is not IdentifierNameSyntax calledLocal
					// TryGetSingleContextCall looks up every call, which is too slow for the chains that set no context
					|| !chain.Calls.Any(IsNamedBindingContext)
					|| !TryGetSingleContextCall(chain.Calls, out var contextCall)
					|| chain.Calls.Any(IsAssignCall))
				{
					return false;
				}

				target = calledLocal;
				value = GetContextArgument(contextCall);
				return value is not null;

			default:
				return false;
		}
	}

	/// <summary>The context of a new object whose chain calls <c>BindingContext(value)</c>. The binding follows that value, wherever the call is in the chain.</summary>
	bool TryGetContextOfBindingContextCall(BaseObjectCreationExpressionSyntax creation, FluentChain chain, InvocationExpressionSyntax contextCall, ITypeSymbol? createdType, bool isParent, SyntaxNode parentContent, out ProvenBindingContext context)
	{
		context = default;

		return FindObjectInitializerAssignment(creation, bindingContextMethodName) is null
			&& contextCall.ArgumentList.Arguments is [ArgumentSyntax argument]
			&& !HasMembersThatCouldChangeContext(createdType as INamedTypeSymbol)
			// A second BindingContext call isn't safe either, so it's unknown which value stays
			&& AreCallsSafe(chain.Calls.Where(call => call != contextCall))
			&& !(isParent && CouldChangeContext(parentContent, ContextChangeQuestion.ContextInContent))
			&& TryGetAssignedType(argument.Expression, isParent ? BindingContextOrigin.Inherited : BindingContextOrigin.SetOnObject, MarkupSymbols.GetDisplayName(createdType), out context);
	}
}