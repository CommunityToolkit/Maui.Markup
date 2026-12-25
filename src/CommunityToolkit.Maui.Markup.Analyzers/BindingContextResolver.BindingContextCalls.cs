using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Code that sets a BindingContext: an assignment, or Markup's <c>BindingContext(value)</c>.</summary>
/// <param name="Expression">The assignment or the call.</param>
/// <param name="Value">The new context, when the code settles it.</param>
/// <param name="IsSimpleWriteOfThis">Whether it replaces the context of the object that the code is in.</param>
/// <param name="Statement">The statement that is nothing but this write, with the calls chained to it.</param>
readonly record struct BindingContextWrite(ExpressionSyntax Expression, ExpressionSyntax? Value, bool IsSimpleWriteOfThis, ExpressionStatementSyntax? Statement);

sealed partial class BindingContextResolver
{
	const string bindingContextMethodName = "BindingContext";

	static bool IsNamedBindingContext(InvocationExpressionSyntax call)
		=> call.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: bindingContextMethodName }
			or MemberBindingExpressionSyntax { Name.Identifier.ValueText: bindingContextMethodName };

	bool IsBindingContextCall(InvocationExpressionSyntax call)
		=> IsNamedBindingContext(call)
			&& semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
			&& symbols.IsMarkupFluentMethod(method);

	/// <summary>Whether this call replaces the context of an object that other code holds, unlike <c>new Label().BindingContext(company)</c>.</summary>
	bool IsBindingContextCallOnExistingObject(InvocationExpressionSyntax call)
		=> IsBindingContextCall(call)
			&& !(FluentChain.FromCall(call).Root is BaseObjectCreationExpressionSyntax creation && !GetsExistingView(creation));

	// `this.BindingContext(person).UseCompany(company)`
	bool CouldChainedCallChangeContext(ExpressionStatementSyntax contextStatement)
		=> contextStatement.Expression is InvocationExpressionSyntax lastCall
			&& !AreCallsSafe(FluentChain.FromCall(lastCall).Calls.Where(call => !IsBindingContextCall(call)));

	IEnumerable<BindingContextWrite> FindBindingContextWrites(SyntaxNode code)
	{
		foreach (var node in code.DescendantNodes())
		{
			if (node is AssignmentExpressionSyntax assignment && IsBindingContextWrite(assignment))
			{
				var isSimpleWriteOfThis = assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsThisMember(assignment.Left);
				yield return new(assignment, assignment.Right, isSimpleWriteOfThis, assignment.Parent as ExpressionStatementSyntax);
			}
			else if (node is InvocationExpressionSyntax call && IsBindingContextCallOnExistingObject(call))
			{
				var chain = FluentChain.FromCall(call);
				var value = call.ArgumentList.Arguments is [ArgumentSyntax argument] ? argument.Expression : null;
				yield return new(call, value, chain.Root is ThisExpressionSyntax or BaseExpressionSyntax, chain.Outermost.Parent as ExpressionStatementSyntax);
			}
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