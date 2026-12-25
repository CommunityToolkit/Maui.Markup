using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds a null that is written in the code, also as one result of <c>?:</c> or <c>switch</c>. MCTM018 and MCTM007 share it, so that MCTM007's fix never writes a call that MCTM018 reports.</summary>
static class NullArgumentFinder
{
	public static IEnumerable<IOperation> FindNulls(IOperation value) => value switch
	{
		{ ConstantValue: { HasValue: true, Value: null } } => [value],
		// A type's own conversion can turn null into an object, as ImageSource's does for a string
		IConversionOperation { OperatorMethod: null } conversion => FindNulls(conversion.Operand),
		// Like the compiler, which gives no warning for the side that a constant condition never picks
		IConditionalOperation { Condition.ConstantValue: { HasValue: true, Value: bool isTrue }, WhenFalse: IOperation whenFalse } conditional => FindNulls(isTrue ? conditional.WhenTrue : whenFalse),
		IConditionalOperation { WhenFalse: IOperation whenFalse } conditional => [.. FindNulls(conditional.WhenTrue), .. FindNulls(whenFalse)],
		ISwitchExpressionOperation choice => choice.Arms.SelectMany(static arm => FindNulls(arm.Value)),
		_ => []
	};

	/// <summary>Finds the items of a list that is written in the code, also of each list that <c>?:</c> or <c>switch</c> chooses between.</summary>
	public static IEnumerable<IOperation> FindItems(IOperation value) => value switch
	{
		ICollectionExpressionOperation list => list.Elements,
		IConversionOperation { OperatorMethod: null } conversion => FindItems(conversion.Operand),
		IConditionalOperation { Condition.ConstantValue: { HasValue: true, Value: bool isTrue }, WhenFalse: IOperation whenFalse } conditional => FindItems(isTrue ? conditional.WhenTrue : whenFalse),
		IConditionalOperation { WhenFalse: IOperation whenFalse } conditional => [.. FindItems(conditional.WhenTrue), .. FindItems(whenFalse)],
		ISwitchExpressionOperation choice => choice.Arms.SelectMany(static arm => FindItems(arm.Value)),
		_ => []
	};

	public static bool HasNull(ExpressionSyntax value, SemanticModel semanticModel, CancellationToken cancellationToken)
		// Roslyn has no operation for `null!`, only for the null in it
		=> semanticModel.GetOperation(StripNullForgiving(value), cancellationToken) is IOperation operation && FindNulls(operation).Any();

	/// <summary>Gets <c>null</c> for <c>null!</c>, and <c>flag ? view : null</c> for <c>(flag ? view : null)!</c>.</summary>
	public static ExpressionSyntax StripNullForgiving(ExpressionSyntax value)
	{
		var stripped = FluentChain.StripParentheses(value);
		return stripped is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } forgiven ? StripNullForgiving(forgiven.Operand) : stripped;
	}
}