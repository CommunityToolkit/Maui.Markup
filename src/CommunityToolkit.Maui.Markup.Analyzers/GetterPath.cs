using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>One property or field that a getter reads, and the type of the expression it is read from.</summary>
readonly record struct GetterMember(ISymbol Symbol, ITypeSymbol? Type, ITypeSymbol? OwnerType, ExpressionSyntax? Owner, bool IsOwnerNullable);

/// <summary>What a getter lambda reads: its item itself, or a path of properties and fields. A getter with any other logic has no path.</summary>
sealed class GetterPath
{
	GetterPath(string? itemName, bool startsAtItem, IReadOnlyList<GetterMember> members, SemanticModel semanticModel)
	{
		ItemName = itemName;
		StartsAtItem = startsAtItem;
		Members = members;
		this.semanticModel = semanticModel;
	}

	readonly SemanticModel semanticModel;

	public string? ItemName { get; }

	public bool StartsAtItem { get; }

	/// <summary>The member the getter returns comes first.</summary>
	public IReadOnlyList<GetterMember> Members { get; }

	public bool IsItemItself => StartsAtItem && Members.Count is 0;

	public static GetterPath? Create(LambdaExpressionSyntax lambda, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		var parameter = lambda switch
		{
			SimpleLambdaExpressionSyntax simple => simple.Parameter,
			ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [ParameterSyntax only] } => only,
			_ => null
		};

		if (parameter is null || lambda.ExpressionBody is not ExpressionSyntax body || semanticModel.GetDeclaredSymbol(parameter, cancellationToken) is not IParameterSymbol item)
		{
			return null;
		}

		var members = new List<GetterMember>();
		var current = Unwrap(body);

		while (true)
		{
			var symbol = semanticModel.GetSymbolInfo(current, cancellationToken).Symbol;
			if (SymbolEqualityComparer.Default.Equals(symbol, item))
			{
				return new(item.Name, true, members, semanticModel);
			}

			// The compiler replaces a constant with its value, so the getter's expression reads nothing.
			if (symbol is IFieldSymbol { IsConst: true } or ILocalSymbol { IsConst: true })
			{
				return null;
			}

			if (current is ThisExpressionSyntax or BaseExpressionSyntax || symbol is ILocalSymbol or IParameterSymbol)
			{
				// A captured variable is a field of a compiler-made object, which Markup never writes.
				return new(item.Name, false, members, semanticModel);
			}

			if (symbol is not (IPropertySymbol { IsIndexer: false } or IFieldSymbol))
			{
				return null;
			}

			var ownerExpression = current switch
			{
				MemberAccessExpressionSyntax memberAccess => memberAccess.Expression,
				MemberBindingExpressionSyntax memberBinding => GetConditionalOwner(memberBinding),
				_ => null
			};
			var owner = ownerExpression is null ? null : Unwrap(ownerExpression);
			var ownerType = owner is null ? null : semanticModel.GetTypeInfo(owner, cancellationToken).Type;
			var isOwnerNullable = current is MemberBindingExpressionSyntax
				|| ownerExpression is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression }
				|| (ownerExpression is not null && semanticModel.GetTypeInfo(ownerExpression, cancellationToken).Nullability.Annotation is NullableAnnotation.Annotated);

			members.Add(new(symbol, symbol is IPropertySymbol property ? property.Type : ((IFieldSymbol)symbol).Type, ownerType, owner, isOwnerNullable));

			if (owner is null || symbol.IsStatic)
			{
				return new(item.Name, false, members, semanticModel);
			}

			current = owner;
		}
	}

	/// <summary>Names the member that the getter returns, as a diagnostic quotes it.</summary>
	public string? GetMemberDisplayName()
	{
		if (Members.Count is 0)
		{
			return null;
		}

		var member = Members[0].Symbol;

		// Value alone doesn't say which member of the view model is meant.
		return member.ContainingType.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T && Members.Count > 1
			? $"{Members[1].Symbol.Name}.{member.Name}"
			: member.Name;
	}

	/// <summary>Writes the setter that the calling code could pass, or null when it can't use the setters on the path.</summary>
	public string? CreateSetterLambda(InvocationExpressionSyntax invocation, ITypeSymbol? valueType)
	{
		if (!StartsAtItem || Members.Count is 0 || valueType is null || !CanCallingCodeWrite(invocation))
		{
			return null;
		}

		var valueName = ItemName is "value" ? "newValue" : "value";
		var target = ItemName!;
		for (var index = Members.Count - 1; index >= 0; index--)
		{
			target += $"{(Members[index].IsOwnerNullable ? "?." : ".")}{GetIdentifier(Members[index].Symbol)}";
		}

		var memberType = Members[0].Type!;
		var assignment = $"{target} = {valueName}";

		if (memberType.TypeKind is TypeKind.Enum && !SymbolEqualityComparer.Default.Equals(memberType, valueType) && valueType.OriginalDefinition.SpecialType is not SpecialType.System_Nullable_T)
		{
			return $"static ({ItemName}, {valueName}) => {target} = ({memberType.ToMinimalDisplayString(semanticModel, invocation.SpanStart)}){valueName}";
		}

		if (!valueType.IsReferenceType || !memberType.IsReferenceType)
		{
			return $"static ({ItemName}, {valueName}) => {assignment}";
		}

		if (!SymbolEqualityComparer.Default.Equals(memberType, valueType) && !semanticModel.Compilation.ClassifyCommonConversion(valueType, memberType).IsImplicit)
		{
			var typeName = memberType.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToMinimalDisplayString(semanticModel, invocation.SpanStart);
			return $"static ({ItemName}, {valueName}) => {{ if ({valueName} is {typeName} typedValue) {target} = typedValue; }}";
		}

		return memberType.NullableAnnotation is NullableAnnotation.NotAnnotated
			? $"static ({ItemName}, {valueName}) => {{ if ({valueName} is not null) {assignment}; }}"
			: $"static ({ItemName}, {valueName}) => {assignment}";
	}

	bool CanCallingCodeWrite(InvocationExpressionSyntax invocation)
	{
		var within = (ISymbol?)semanticModel.GetEnclosingSymbol(invocation.SpanStart)?.ContainingType ?? semanticModel.Compilation.Assembly;

		foreach (var member in Members)
		{
			var isWritable = member.Symbol switch
			{
				IFieldSymbol field => !field.IsReadOnly && semanticModel.Compilation.IsSymbolAccessibleWithin(field, within),
				IPropertySymbol { SetMethod: IMethodSymbol setter } => !setter.IsInitOnly && semanticModel.Compilation.IsSymbolAccessibleWithin(setter, within, member.OwnerType),
				_ => false
			};

			if (!isWritable)
			{
				return false;
			}

			if (member.OwnerType?.IsValueType is not true)
			{
				break;
			}
		}

		return true;
	}

	static string GetIdentifier(ISymbol member)
		=> SyntaxFacts.GetKeywordKind(member.Name) is SyntaxKind.None ? member.Name : $"@{member.Name}";

	static ExpressionSyntax GetConditionalOwner(MemberBindingExpressionSyntax memberBinding)
		=> memberBinding.Ancestors().OfType<ConditionalAccessExpressionSyntax>().First(conditional => conditional.WhenNotNull.Span.Contains(memberBinding.Span)).Expression;

	// Casts, parentheses, ! and ?. leave no member of their own in the getter's path.
	static ExpressionSyntax Unwrap(ExpressionSyntax expression) => expression switch
	{
		ParenthesizedExpressionSyntax parenthesized => Unwrap(parenthesized.Expression),
		CastExpressionSyntax cast => Unwrap(cast.Expression),
		CheckedExpressionSyntax checkedExpression => Unwrap(checkedExpression.Expression),
		ConditionalAccessExpressionSyntax conditional => Unwrap(conditional.WhenNotNull),
		PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed => Unwrap(suppressed.Operand),
		_ => expression
	};
}