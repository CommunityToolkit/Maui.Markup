using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds the class's own code that sets a control's property, which makes a two-way binding of it useful.</summary>
static class ControlPropertyAssignments
{
	public static bool IsSetByTheCallingClass(in TypedBindingArguments call, ControlProperty property)
	{
		var (invocation, semanticModel, symbols, cancellationToken) = (call.Invocation, call.SemanticModel, call.Symbols, call.CancellationToken);
		var chain = FluentChain.FromCall(invocation);
		var controlNames = GetControlNames(chain);
		var bindableType = call.GetBindableType();

		foreach (var node in GetClassParts(invocation, semanticModel, cancellationToken).SelectMany(static part => part.DescendantNodes()))
		{
			switch (node)
			{
				// An object initializer only gives the first value, which the binding replaces.
				case AssignmentExpressionSyntax { Parent: not InitializerExpressionSyntax } assignment
					when GetName(assignment.Left) is string assignedName && string.Equals(assignedName, property.Name, StringComparison.Ordinal):
					return true;
				case InvocationExpressionSyntax other when GetName(other.Expression) is string methodName:
					if (methodName is "SetValue"
						&& other.ArgumentList.Arguments is [ArgumentSyntax first, ..]
						&& GetName(first.Expression) is string fieldName && string.Equals(fieldName, property.Field.Name, StringComparison.Ordinal))
					{
						return true;
					}

					if (IsOnTheControl(other) && (IsMarkupSetter(other, methodName) || IsSetWithTheProperty(other, methodName)))
					{
						return true;
					}

					break;
			}
		}

		return false;

		bool IsOnTheControl(InvocationExpressionSyntax other)
		{
			if (chain.Calls.Contains(other))
			{
				return true;
			}

			return controlNames.Overlaps(GetControlNames(FluentChain.FromCall(other)));
		}

		// Markup's Set(property, value) names the property in its argument instead of its own name.
		bool IsSetWithTheProperty(InvocationExpressionSyntax other, string methodName)
			=> methodName is "Set"
				&& other.ArgumentList.Arguments is [ArgumentSyntax first, ..]
				&& string.Equals(GetName(first.Expression), property.Field.Name, StringComparison.Ordinal)
				&& (other.SyntaxTree != semanticModel.SyntaxTree
					|| (semanticModel.GetSymbolInfo(other, cancellationToken).Symbol is IMethodSymbol method && symbols.IsMarkupFluentMethod(method)));

		bool IsMarkupSetter(InvocationExpressionSyntax other, string methodName)
		{
			// Only the call's own file has a semantic model here; in another part, a setter is found by the property's own name.
			if (other.SyntaxTree != semanticModel.SyntaxTree)
			{
				return string.Equals(methodName, property.Name, StringComparison.Ordinal);
			}

			return bindableType is not null
				&& semanticModel.GetSymbolInfo(other, cancellationToken).Symbol is IMethodSymbol method
				&& symbols.IsMarkupFluentMethod(method)
				&& MarkupMethodProperties.FindSetProperties(method, bindableType, symbols).Any(set => string.Equals(set.Name, property.Name, StringComparison.Ordinal));
		}
	}

	static IEnumerable<SyntaxNode> GetClassParts(InvocationExpressionSyntax invocation, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> invocation.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault() is TypeDeclarationSyntax declaration
			&& semanticModel.GetDeclaredSymbol(declaration, cancellationToken) is INamedTypeSymbol type
				? type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(cancellationToken))
				: [invocation.SyntaxTree.GetRoot(cancellationToken)];

	/// <summary>Names the variables, fields and properties that hold the chain's control, when the code gives it any.</summary>
	static HashSet<string> GetControlNames(FluentChain chain)
	{
		var owner = FluentChain.GetContainingNode(chain.Outermost, out _);
		var assignedName = owner switch
		{
			EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax variable } => variable.Identifier.ValueText,
			EqualsValueClauseSyntax { Parent: PropertyDeclarationSyntax declaredProperty } => declaredProperty.Identifier.ValueText,
			AssignmentExpressionSyntax assignment => GetName(assignment.Left),
			_ => null
		};

		var names = new HashSet<string>(StringComparer.Ordinal);
		if ((assignedName ?? GetName(chain.Root)) is string holderName)
		{
			names.Add(holderName);
		}

		foreach (var call in chain.Calls)
		{
			if (GetName(call.Expression) is "Assign"
				&& call.ArgumentList.Arguments.FirstOrDefault(static argument => argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)) is ArgumentSyntax assigned
				&& (assigned.Expression is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax designation }
					? designation.Identifier.ValueText
					: GetName(assigned.Expression)) is string outName)
			{
				names.Add(outName);
			}
		}

		return names;
	}

	static string? GetName(ExpressionSyntax expression) => expression switch
	{
		SimpleNameSyntax name => name.Identifier.ValueText,
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
		PostfixUnaryExpressionSyntax postfix => GetName(postfix.Operand),
		ParenthesizedExpressionSyntax parenthesized => GetName(parenthesized.Expression),
		_ => null
	};
}