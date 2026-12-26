using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds a null that is written in the code, also as one result of <c>?:</c> or <c>switch</c>. MCTM018 and MCTM007 share it, so that MCTM007's fix never writes a call that MCTM018 reports.</summary>
static class NullArgumentFinder
{
	const string controlsNamespace = "Microsoft.Maui.Controls";

	public static IEnumerable<IOperation> FindNulls(IOperation value) => value switch
	{
		{ ConstantValue: { HasValue: true, Value: null } } => [value],
		// A type's own conversion can turn null into an object, as ImageSource's does for a string
		IConversionOperation { OperatorMethod: null } conversion => FindNulls(conversion.Operand),
		// .NET MAUI's conversions to these from a page, a ShellContent, a ShellSection or a MenuItem throw NullReferenceException for null
		IConversionOperation { OperatorMethod.ContainingType: INamedTypeSymbol { Name: "ShellItem" or "ShellSection" or "ShellContent" } type } conversion when IsInNamespace(type, controlsNamespace) => FindNulls(conversion.Operand),
		_ => FindChoices(value).SelectMany(FindNulls)
	};

	/// <summary>Finds a written null <c>Color</c> that .NET MAUI makes a brush without a color from.</summary>
	public static IEnumerable<IOperation> FindNullColors(IOperation value) => value switch
	{
		IConversionOperation { OperatorMethod: null } conversion => FindNullColors(conversion.Operand),
		// Not an app's own Brush, whose conversion can give a null brush for a null Color
		IConversionOperation { OperatorMethod: { ContainingType: INamedTypeSymbol { Name: "Brush" } brush, Parameters: [{ Type: INamedTypeSymbol { Name: "Color" } color }] } } conversion
			when IsInNamespace(brush, controlsNamespace) && IsInNamespace(color, "Microsoft.Maui.Graphics") => FindNulls(conversion.Operand),
		_ => FindChoices(value).SelectMany(FindNullColors)
	};

	/// <summary>Gets the platform on which a brush without a color crashes the app when this parameter gets one, or <see langword="null"/> where it is harmless.</summary>
	// Remove this check when .NET MAUI fixes https://github.com/dotnet/maui/issues/42426
	public static string? FindPlatformThatCrashesOnNullColor(IParameterSymbol parameter)
	{
		if (parameter.ContainingSymbol is not IMethodSymbol method
			|| parameter.Type is not INamedTypeSymbol { Name: "Brush" } brush
			|| !IsInNamespace(brush, controlsNamespace)
			|| (method.ReducedFrom ?? method).OriginalDefinition is not { IsExtensionMethod: true, Parameters: [{ Type: ITypeSymbol receiver }, ..] })
		{
			return null;
		}

		var control = receiver is ITypeParameterSymbol typeParameter ? typeParameter.ConstraintTypes.FirstOrDefault() : receiver;

		return control is INamedTypeSymbol controlType && IsInNamespace(controlType, controlsNamespace)
			? (method.Name, controlType.Name) switch
			{
				("Stroke", "Border") => "Windows",
				("Brush", "Shadow") => "Android",
				_ => null
			}
			: null;
	}

	/// <summary>Finds the items of a list that is written in the code, also of each list that <c>?:</c> or <c>switch</c> chooses between.</summary>
	public static IEnumerable<IOperation> FindItems(IOperation value) => value switch
	{
		ICollectionExpressionOperation list => list.Elements,
		IConversionOperation { OperatorMethod: null } conversion => FindItems(conversion.Operand),
		_ => FindChoices(value).SelectMany(FindItems)
	};

	public static bool HasNull(ExpressionSyntax value, SemanticModel semanticModel, CancellationToken cancellationToken)
		// Roslyn has no operation for `null!`, only for the null in it
		=> semanticModel.GetOperation(StripNullForgiving(value), cancellationToken) is IOperation operation && FindNulls(operation).Any();

	public static bool HasNullColor(ExpressionSyntax value, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		var operation = semanticModel.GetOperation(StripNullForgiving(value), cancellationToken);
		// The value's own operation is still a Color: the conversion to a brush is its parent
		while (operation?.Parent is IConversionOperation conversion)
		{
			operation = conversion;
		}

		return operation is not null && FindNullColors(operation).Any();
	}

	/// <summary>Gets <c>null</c> for <c>null!</c>, and <c>flag ? view : null</c> for <c>(flag ? view : null)!</c>.</summary>
	public static ExpressionSyntax StripNullForgiving(ExpressionSyntax value)
	{
		var stripped = FluentChain.StripParentheses(value);
		return stripped is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } forgiven ? StripNullForgiving(forgiven.Operand) : stripped;
	}

	/// <summary>Gets the values that <c>?:</c> or <c>switch</c> chooses between, or none for any other value.</summary>
	static IEnumerable<IOperation> FindChoices(IOperation value) => value switch
	{
		// Like the compiler, which gives no warning for the side that a constant condition never picks
		IConditionalOperation { Condition.ConstantValue: { HasValue: true, Value: bool isTrue }, WhenFalse: IOperation whenFalse } conditional => [isTrue ? conditional.WhenTrue : whenFalse],
		IConditionalOperation { WhenFalse: IOperation whenFalse } conditional => [conditional.WhenTrue, whenFalse],
		ISwitchExpressionOperation choice => choice.Arms.Select(static arm => arm.Value),
		_ => []
	};

	static bool IsInNamespace(ITypeSymbol type, string name) => string.Equals(type.ContainingNamespace?.ToDisplayString(), name, StringComparison.Ordinal);
}