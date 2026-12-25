using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Writes a <c>Style&lt;Label&gt;</c> again for another control: <c>Label.TextColorProperty</c> becomes <c>Span.TextColorProperty</c>, and a setter for a property that the control doesn't have is left out.</summary>
sealed class StyleRewriter(SemanticModel semanticModel, MarkupSymbols symbols, INamedTypeSymbol targetType, INamedTypeSymbol controlType, int position, CancellationToken cancellationToken)
{
	readonly string controlName = controlType.ToMinimalDisplayString(semanticModel, position);
	readonly List<string> leftOutPropertyNames = [];
	bool hasSetter;

	/// <summary>The properties that the control doesn't have. Their setters never worked on it.</summary>
	public IReadOnlyList<string> LeftOutPropertyNames => leftOutPropertyNames;

	/// <summary>Fails for a style that does more than set properties of its own control. A base style, a behavior, a trigger and visual states are for the other control too.</summary>
	public bool TryRewrite(ExpressionSyntax style, [NotNullWhen(true)] out ExpressionSyntax? newStyle)
	{
		newStyle = null;

		var chain = style is InvocationExpressionSyntax lastCall ? FluentChain.FromCall(lastCall) : FluentChain.FromRoot(style);
		if (chain.Root is not BaseObjectCreationExpressionSyntax { Initializer: null, ArgumentList: ArgumentListSyntax setters } creation
			|| semanticModel.GetTypeInfo(creation, cancellationToken).Type is not ITypeSymbol createdType
			|| !symbols.IsMarkupStyle(createdType)
			// The setters for another platform aren't in this syntax tree
			|| style.ContainsDirectives
			|| style.GetLastToken().GetNextToken().ContainsDirectives
			|| RewriteSetters(setters) is not ArgumentListSyntax newSetters)
		{
			return false;
		}

		ExpressionSyntax rewrittenStyle = creation is ObjectCreationExpressionSyntax namedCreation
			? namedCreation.WithType(RewriteType(namedCreation.Type)).WithArgumentList(newSetters)
			: creation.WithArgumentList(newSetters);

		foreach (var call in chain.Calls)
		{
			var method = (MemberAccessExpressionSyntax)call.Expression;
			var newArguments = method.Name.Identifier.ValueText switch
			{
				"ApplyToDerivedTypes" or "CanCascade" => call.ArgumentList,
				"Add" or "AddAppThemeBinding" or "AddAppThemeBindings" => RewriteSetters(call.ArgumentList),
				_ => null
			};

			if (newArguments is null)
			{
				return false;
			}

			rewrittenStyle = newArguments.Arguments.Count is 0
				? rewrittenStyle.WithTrailingTrivia(JoinTrivia(rewrittenStyle.GetTrailingTrivia(), call.GetTrailingTrivia(), method.OperatorToken.LeadingTrivia))
				: call.WithExpression(method.WithExpression(rewrittenStyle)).WithArgumentList(newArguments);
		}

		newStyle = rewrittenStyle;
		return hasSetter;
	}

	/// <summary>Writes <c>Style&lt;Span&gt;</c> for <c>Style&lt;Label&gt;</c>, and keeps <c>Style</c> and <c>var</c>.</summary>
	public TypeSyntax RewriteType(TypeSyntax type)
		=> type.DescendantNodesAndSelf().OfType<GenericNameSyntax>().FirstOrDefault() is { TypeArgumentList.Arguments: [TypeSyntax target] }
			? type.ReplaceNode(target, SyntaxFactory.ParseTypeName(controlName).WithTriviaFrom(target))
			: type;

	/// <summary>Rewrites setters, written as <c>property, value</c> or as tuples. Returns <see langword="null"/> for anything else.</summary>
	ArgumentListSyntax? RewriteSetters(ArgumentListSyntax argumentList)
	{
		var arguments = argumentList.Arguments;
		if (arguments is [{ Expression: not TupleExpressionSyntax } property, ..])
		{
			return TryRewriteProperty(property.Expression, out var newProperty)
				? newProperty is null ? CreateEmptyArgumentList() : argumentList.WithArguments(arguments.Replace(property, property.WithExpression(newProperty)))
				: null;
		}

		var newArguments = arguments;
		var index = 0;
		foreach (var argument in arguments)
		{
			if (argument.Expression is not TupleExpressionSyntax { Arguments: [ArgumentSyntax setterProperty, ..] } setter || !TryRewriteProperty(setterProperty.Expression, out var newProperty))
			{
				return null;
			}

			if (newProperty is not null)
			{
				newArguments = newArguments.Replace(newArguments[index++], argument.WithExpression(setter.ReplaceNode(setterProperty.Expression, newProperty)));
				continue;
			}

			if (index > 0 && index == newArguments.Count - 1)
			{
				var lastSetter = newArguments[index - 1];
				var leftOutSetter = newArguments[index];
				newArguments = newArguments.Replace(lastSetter, lastSetter.WithTrailingTrivia(JoinTrivia(newArguments.GetSeparator(index - 1).TrailingTrivia, leftOutSetter.GetTrailingTrivia(), leftOutSetter.GetLeadingTrivia())));
			}

			newArguments = newArguments.RemoveAt(index);
		}

		return newArguments.Count is 0
			? CreateEmptyArgumentList()
			: argumentList.WithArguments(newArguments);

		ArgumentListSyntax CreateEmptyArgumentList() => SyntaxFactory.ArgumentList().WithTrailingTrivia(argumentList.GetTrailingTrivia());
	}

	// A comment belongs to the setter that it stands behind, so it stays with that setter or leaves with it
	static SyntaxTriviaList JoinTrivia(SyntaxTriviaList behindKeptSetter, SyntaxTriviaList behindLeftOutSetter, SyntaxTriviaList indentation)
	{
		var isLastOnItsLine = behindLeftOutSetter.Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));

		return behindKeptSetter.Any(static trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
			? isLastOnItsLine ? behindKeptSetter : behindKeptSetter.AddRange(indentation)
			: SyntaxFactory.TriviaList(behindLeftOutSetter.Where(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia)));
	}

	/// <param name="newProperty">The property for the control, or <see langword="null"/> when the control doesn't have it.</param>
	bool TryRewriteProperty(ExpressionSyntax property, out ExpressionSyntax? newProperty)
	{
		newProperty = null;

		if (StyleForAnotherControlFinder.FindSetProperty(property, semanticModel, symbols, targetType, cancellationToken) is not IPropertySymbol setProperty)
		{
			return false;
		}

		// A BoxView has a CornerRadius too, but not the int of a Button
		if (SymbolEqualityComparer.Default.Equals(MarkupMethodProperties.FindProperty(controlType, setProperty.Name)?.Type, setProperty.Type))
		{
			hasSetter = true;
			newProperty = SyntaxFactory.ParseExpression($"{controlName}.{setProperty.Name}Property").WithTriviaFrom(property);
		}
		else if (!leftOutPropertyNames.Contains(setProperty.Name))
		{
			leftOutPropertyNames.Add(setProperty.Name);
		}

		return true;
	}
}