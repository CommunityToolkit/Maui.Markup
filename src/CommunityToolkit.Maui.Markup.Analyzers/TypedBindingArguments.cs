using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>What one typed binding call passes.</summary>
readonly record struct TypedBindingArguments(
	InvocationExpressionSyntax Invocation,
	IMethodSymbol Method,
	SemanticModel SemanticModel,
	MarkupSymbols Symbols,
	AppDefaultPropertyRegistrations Registrations,
	CancellationToken CancellationToken)
{
	public ArgumentSyntax? FindArgument(string parameterName) => TypedBindingCall.FindArgument(Invocation, Method, parameterName);

	public bool HasArgument(string parameterName)
		=> FindArgument(parameterName) is ArgumentSyntax argument && !TypedBindingCall.IsNullOrDefaultLiteral(argument.Expression);

	public bool HasExpressionParameter(string parameterName)
		=> Method.Parameters.Any(parameter => string.Equals(parameter.Name, parameterName, StringComparison.Ordinal) && parameter.Type.Name is "Expression");

	/// <returns>The mode, 0 for the default one, or null when the code doesn't settle it.</returns>
	public int? GetMode(string parameterName)
	{
		if (!HasArgument(parameterName))
		{
			return 0;
		}

		return SemanticModel.GetConstantValue(FindArgument(parameterName)!.Expression, CancellationToken) is { HasValue: true, Value: int mode }
			? mode
			: null;
	}

	public ITypeSymbol? GetSourceType(string getterName)
	{
		var getterType = (INamedTypeSymbol)Method.Parameters.First(parameter => string.Equals(parameter.Name, getterName, StringComparison.Ordinal)).Type;
		var function = getterType.Name is "Expression" ? getterType.TypeArguments[0] as INamedTypeSymbol : getterType;

		return function?.TypeArguments.LastOrDefault();
	}

	public bool IsFunction(ExpressionSyntax expression)
		=> expression is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax
			|| SemanticModel.GetSymbolInfo(expression, CancellationToken) is { Symbol: IMethodSymbol } or { CandidateSymbols: [IMethodSymbol, ..] };

	public INamedTypeSymbol? GetBindableType()
	{
		var typeParameters = Method.OriginalDefinition.TypeParameters;
		for (var position = 0; position < typeParameters.Length; position++)
		{
			if (typeParameters[position].Name is "TBindable")
			{
				return Method.TypeArguments[position] as INamedTypeSymbol;
			}
		}

		return null;
	}

	/// <summary>Gets the control's property that the call binds, or null when the code doesn't settle it.</summary>
	public ControlProperty? GetTargetProperty()
	{
		if (FindArgument("targetProperty") is ArgumentSyntax targetArgument)
		{
			return ControlProperty.FromArgument(targetArgument.Expression, SemanticModel, CancellationToken);
		}

		for (var type = GetBindableType(); type is not null; type = type.BaseType)
		{
			if (Registrations.MayRegister(type))
			{
				break;
			}

			if (MauiDefaultBindingModes.DefaultProperties.TryGetValue(type.ToDisplayString(), out var fieldKey))
			{
				return ControlProperty.FromKey(fieldKey, type.Name, SemanticModel.Compilation);
			}
		}

		return null;
	}
}