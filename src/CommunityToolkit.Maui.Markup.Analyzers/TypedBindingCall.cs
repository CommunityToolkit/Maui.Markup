using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>One binding that a typed Bind, BindCommand or gesture call creates, and the type it expects its BindingContext to be.</summary>
readonly record struct TypedBindingContextUse(string TypeParameterName, ITypeSymbol BindingContextType, Location TypeLocation, string GetterParameterName, string SourceParameterName, bool CanBeTheBoundObject, bool CanUseAncestorSource, string BindingContextTypeCode);

static class TypedBindingCall
{
	public const string BindingContextTypeParameter = "TBindingContext";
	public const string CommandBindingContextTypeParameter = "TCommandBindingContext";
	public const string ParameterBindingContextTypeParameter = "TParameterBindingContext";

	const int defaultMode = 0;
	const int oneWayToSourceMode = 3;
	const int defaultBindingModeArgumentIndex = 4;

	public static bool IsCandidateName(string name)
		=> name is "Bind" or "BindTwoWay" or "BindCommand" or "BindTapGesture" or "BindSwipeGesture";

	public static bool IsTypedBindingMethod(IMethodSymbol method, MarkupSymbols symbols)
		=> method.ContainingType is INamedTypeSymbol containingType
			&& symbols.IsTypedBindingExtensionsType(containingType)
			&& IsCandidateName(method.Name);

	/// <summary>Gets each binding of the call that reads the target's own BindingContext; bindings given a source don't.</summary>
	public static IReadOnlyList<TypedBindingContextUse> GetBindingContextUses(InvocationExpressionSyntax invocation, IMethodSymbol method, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		var uses = new List<TypedBindingContextUse>();

		if (method.Name is "Bind" or "BindTwoWay" && IsBindingContextTarget(invocation, method, semanticModel, symbols, cancellationToken))
		{
			return uses;
		}

		var definitionTypeParameters = method.OriginalDefinition.TypeParameters;
		for (var index = 0; index < definitionTypeParameters.Length; index++)
		{
			var typeParameterName = definitionTypeParameters[index].Name;
			var (getterParameterName, sourceParameterName) = typeParameterName switch
			{
				BindingContextTypeParameter or CommandBindingContextTypeParameter => (method.Name is "BindTwoWay" ? "sourceProperty" : "getter", "source"),
				ParameterBindingContextTypeParameter => ("parameterGetter", "parameterSource"),
				_ => (null, null)
			};

			if (getterParameterName is null || sourceParameterName is null)
			{
				continue;
			}

			var getterArgument = FindArgument(invocation, method, getterParameterName);
			if (getterArgument is null || IsNullOrDefaultLiteral(getterArgument.Expression)
				|| (FindArgument(invocation, method, sourceParameterName) is ArgumentSyntax sourceArgument && !IsNullOrDefaultLiteral(sourceArgument.Expression)))
			{
				continue;
			}

			if (!IsBindingCreated(invocation, method, typeParameterName, semanticModel, symbols, cancellationToken))
			{
				continue;
			}

			var bindingContextType = method.TypeArguments[index];
			uses.Add(new(typeParameterName, bindingContextType, GetTypeLocation(invocation, index, getterArgument), getterParameterName, sourceParameterName, CanBeTheBoundObject(method, bindingContextType, symbols), CanUseAncestorSource(method, symbols), bindingContextType.WithNullableAnnotation(NullableAnnotation.None).ToMinimalDisplayString(semanticModel, getterArgument.SpanStart)));
		}

		return uses;
	}

	public static ArgumentSyntax? FindArgument(InvocationExpressionSyntax invocation, IMethodSymbol method, string parameterName)
		=> FindArgument(invocation.ArgumentList, method, parameterName);

	public static ArgumentSyntax? FindArgument(ArgumentListSyntax argumentList, IMethodSymbol method, string parameterName)
	{
		var parameters = method.Parameters;
		var arguments = argumentList.Arguments;

		for (var position = 0; position < arguments.Count; position++)
		{
			var argument = arguments[position];
			if (argument.NameColon is NameColonSyntax nameColon)
			{
				if (string.Equals(nameColon.Name.Identifier.ValueText, parameterName, StringComparison.Ordinal))
				{
					return argument;
				}

				continue;
			}

			if (position < parameters.Length && string.Equals(parameters[position].Name, parameterName, StringComparison.Ordinal))
			{
				return argument;
			}
		}

		return null;
	}

	public static bool IsNullOrDefaultLiteral(ExpressionSyntax expression)
		=> expression.IsKind(SyntaxKind.NullLiteralExpression)
			|| expression.IsKind(SyntaxKind.DefaultLiteralExpression)
			|| expression is DefaultExpressionSyntax;

	// The gesture methods bind the recognizer they create, not the view they are called on.
	static bool CanBeTheBoundObject(IMethodSymbol method, ITypeSymbol bindingContextType, MarkupSymbols symbols)
		=> method.Name is "Bind" or "BindTwoWay" or "BindCommand"
			&& bindingContextType is INamedTypeSymbol boundType
			&& symbols.DerivesFrom(boundType, symbols.BindableObject)
			&& IsBuiltInImplicitConversion(symbols.Compilation, method.TypeArguments[0], boundType);

	// Relative.Self hands the getter the object itself, so an operator the type declares never runs
	static bool IsBuiltInImplicitConversion(Compilation compilation, ITypeSymbol from, ITypeSymbol to)
		=> compilation.ClassifyCommonConversion(from, to) is { IsImplicit: true, IsUserDefined: false };

	// A relative source other than Relative.Self searches the parents of the bound object, which only an Element has
	static bool CanUseAncestorSource(IMethodSymbol method, MarkupSymbols symbols)
		=> method.TypeArguments[0] is not INamedTypeSymbol boundType || symbols.DerivesFrom(boundType, symbols.Element);

	/// <summary>
	/// Whether Markup creates this binding at run time, and so checks its BindingContext. It creates none when the mode is OneWayToSource and nothing can write back.
	/// A mode or target property the code doesn't settle counts as "not created", because the diagnostic is an error by default.
	/// </summary>
	static bool IsBindingCreated(InvocationExpressionSyntax invocation, IMethodSymbol method, string typeParameterName, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		// BindTwoWay is two-way whatever the target property's default.
		if (method.Name is "BindTwoWay")
		{
			return true;
		}

		var isParameterBinding = string.Equals(typeParameterName, ParameterBindingContextTypeParameter, StringComparison.Ordinal);
		var setterName = isParameterBinding ? "parameterSetter" : "setter";

		var hasSetter = FindArgument(invocation, method, setterName) is ArgumentSyntax setterArgument && !IsNullOrDefaultLiteral(setterArgument.Expression);
		var hasConverterThatBlocksWriteBack = !isParameterBinding
			&& (HasArgument(invocation, method, "converter")
				|| (HasArgument(invocation, method, "convert") && !HasArgument(invocation, method, "convertBack")));

		if (hasSetter && !hasConverterThatBlocksWriteBack)
		{
			return true;
		}

		var modeArgument = isParameterBinding
			? FindArgument(invocation, method, "parameterBindingMode")
			: FindArgument(invocation, method, "mode") ?? FindArgument(invocation, method, "commandBindingMode");

		if (modeArgument is null || IsNullOrDefaultLiteral(modeArgument.Expression))
		{
			return TargetPropertyNeverDefaultsToOneWayToSource(invocation, method, semanticModel, symbols, cancellationToken);
		}

		if (semanticModel.GetConstantValue(modeArgument.Expression, cancellationToken) is not { HasValue: true, Value: int mode })
		{
			return false;
		}

		return mode is defaultMode
			? TargetPropertyNeverDefaultsToOneWayToSource(invocation, method, semanticModel, symbols, cancellationToken)
			: mode is not oneWayToSourceMode;
	}

	static bool HasArgument(InvocationExpressionSyntax invocation, IMethodSymbol method, string parameterName)
		=> FindArgument(invocation, method, parameterName) is ArgumentSyntax argument && !IsNullOrDefaultLiteral(argument.Expression);

	static bool TargetPropertyNeverDefaultsToOneWayToSource(InvocationExpressionSyntax invocation, IMethodSymbol method, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		// These calls bind a default property, or Command and CommandParameter, and none of the built-in ones defaults to OneWayToSource.
		if (FindArgument(invocation, method, "targetProperty") is not ArgumentSyntax targetArgument)
		{
			return true;
		}

		if (semanticModel.GetSymbolInfo(targetArgument.Expression, cancellationToken).Symbol is not IFieldSymbol { IsStatic: true } field
			|| !field.Name.EndsWith("Property", StringComparison.Ordinal))
		{
			return false;
		}

		return symbols.IsControlsType(field.ContainingType)
			? symbols.IsControlsPropertyThatNeverDefaultsToOneWayToSource(field)
			: IsAppPropertyThatNeverDefaultsToOneWayToSource(field, cancellationToken);
	}

	// Only BindableProperty.Create and CreateAttached can be read here; they default to OneWay unless a defaultBindingMode says otherwise.
	static bool IsAppPropertyThatNeverDefaultsToOneWayToSource(IFieldSymbol field, CancellationToken cancellationToken)
	{
		if (field.DeclaringSyntaxReferences is not [var reference]
			|| reference.GetSyntax(cancellationToken) is not VariableDeclaratorSyntax { Initializer.Value: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Create" or "CreateAttached" } } createCall })
		{
			return false;
		}

		var arguments = createCall.ArgumentList.Arguments;
		var modeArgument = arguments.FirstOrDefault(static argument => argument.NameColon is NameColonSyntax nameColon && string.Equals(nameColon.Name.Identifier.ValueText, "defaultBindingMode", StringComparison.Ordinal))
			?? (arguments.Count > defaultBindingModeArgumentIndex && arguments.Take(defaultBindingModeArgumentIndex + 1).All(static argument => argument.NameColon is null) ? arguments[defaultBindingModeArgumentIndex] : null);

		return modeArgument is null
			|| (modeArgument.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Default" or "OneWay" or "TwoWay" or "OneTime" });
	}

	static bool IsBindingContextTarget(InvocationExpressionSyntax invocation, IMethodSymbol method, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
		=> FindArgument(invocation, method, "targetProperty") is ArgumentSyntax targetArgument
			&& symbols.IsBindingContextProperty(semanticModel.GetSymbolInfo(targetArgument.Expression, cancellationToken).Symbol);

	static Location GetTypeLocation(InvocationExpressionSyntax invocation, int typeParameterIndex, ArgumentSyntax getterArgument)
	{
		if (GetMethodName(invocation) is GenericNameSyntax genericName && typeParameterIndex < genericName.TypeArgumentList.Arguments.Count)
		{
			return genericName.TypeArgumentList.Arguments[typeParameterIndex].GetLocation();
		}

		if (getterArgument.Expression is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [{ Type: TypeSyntax parameterType }, ..] })
		{
			return parameterType.GetLocation();
		}

		return GetMethodName(invocation)?.GetLocation() ?? invocation.GetLocation();
	}

	static SimpleNameSyntax? GetMethodName(InvocationExpressionSyntax invocation)
		=> invocation.Expression switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
			SimpleNameSyntax simpleName => simpleName,
			_ => null
		};
}