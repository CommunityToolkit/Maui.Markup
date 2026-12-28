using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds a style that is for another control. The analyzer, its code fix and MCTM007 share it. A style whose target the code doesn't prove, such as one from a resource, or a parameter or changeable member declared as Style, is never one.</summary>
sealed class StyleForAnotherControlFinder(SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
{
	const string bindablePropertySuffix = "Property";

	/// <summary>Finds the style that a call to one of Markup's Style methods passes, when it is for another control.</summary>
	public StyleForAnotherControl? FindInCall(InvocationExpressionSyntax call)
		=> MarkupSymbols.GetMethodName(call) is "Style"
			&& call.ArgumentList.Arguments.LastOrDefault() is ArgumentSyntax style
			// The method returns the control as the type that it is called on
			&& semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { IsExtensionMethod: true, ReturnType: INamedTypeSymbol controlType } method
			&& symbols.IsMarkupFluentMethod(method)
				? Find(style.Expression, controlType)
				: null;

	public StyleForAnotherControl? Find(ExpressionSyntax style, INamedTypeSymbol controlType)
	{
		style = FluentChain.StripParentheses(style);
		var (value, valueModel) = GetDeclaredValue(style);

		if ((FindTargetType(style, semanticModel) ?? FindTargetType(value, valueModel)) is not INamedTypeSymbol targetType || !CanNeverFit(targetType, controlType))
		{
			return null;
		}

		var missingPropertyName = FindMissingPropertyName(value, valueModel, targetType, controlType);

		// VisualElement's Style methods shipped before this rule. A style whose properties the control has too, such as an Entry style on an Editor, works in apps.
		return missingPropertyName is null && symbols.DerivesFrom(controlType, symbols.VisualElement)
			? null
			: new(style, targetType, controlType, missingPropertyName);
	}

	/// <summary>Finds the property of the style's own control that a field such as <c>Label.PaddingProperty</c> stands for, but none for an attached one such as <c>ToolTipProperties.TextProperty</c>.</summary>
	public static IPropertySymbol? FindSetProperty(ExpressionSyntax bindableProperty, SemanticModel model, MarkupSymbols symbols, INamedTypeSymbol targetType, CancellationToken cancellationToken)
		=> model.GetSymbolInfo(bindableProperty, cancellationToken).Symbol is IFieldSymbol { IsStatic: true } field
			&& field.Name.EndsWith(bindablePropertySuffix, StringComparison.Ordinal)
			&& field.Name.Substring(0, field.Name.Length - bindablePropertySuffix.Length) is var propertyName
			&& symbols.DerivesFrom(targetType, field.ContainingType.OriginalDefinition)
			// Shell has a FlyoutBehavior, and attaches one to pages too
			&& !field.ContainingType.GetMembers("Set" + propertyName).Any(static member => member.IsStatic)
				? MarkupMethodProperties.FindProperty(targetType, propertyName)
				: null;

	/// <summary>Gets the value that a property, a field or a local is declared with.</summary>
	public static ExpressionSyntax? GetInitialValue(SyntaxNode declaration) => declaration switch
	{
		PropertyDeclarationSyntax property => property.Initializer?.Value ?? property.ExpressionBody?.Expression,
		VariableDeclaratorSyntax variable => variable.Initializer?.Value,
		_ => null
	};

	// Both the control and the type that a Style<T> targets can be more derived at run time. A class has one base class, so two types on separate branches still never fit.
	bool CanNeverFit(INamedTypeSymbol targetType, INamedTypeSymbol controlType)
		// A type whose base type is missing doesn't lead to BindableObject
		=> symbols.DerivesFrom(targetType, symbols.BindableObject)
			// The Style property of an app's own class, such as a behavior, can be for another control
			&& MarkupMethodProperties.FindProperty(controlType, "Style") is IPropertySymbol styleProperty
			&& symbols.IsControlsType(styleProperty.ContainingType)
			&& !symbols.DerivesFrom(targetType, controlType.OriginalDefinition)
			&& !symbols.DerivesFrom(controlType, targetType.OriginalDefinition);

	INamedTypeSymbol? FindTargetType(ExpressionSyntax style, SemanticModel model)
		=> model.GetTypeInfo(style, cancellationToken).Type switch
		{
			INamedTypeSymbol type when symbols.IsMarkupStyle(type) => type.TypeArguments[0] as INamedTypeSymbol,
			not null when style is BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [{ Expression: TypeOfExpressionSyntax target }] } => model.GetTypeInfo(target.Type, cancellationToken).Type as INamedTypeSymbol,
			_ => null
		};

	/// <summary>Gets the code that creates the style: the initial value of a member that never gets another one, or else the style itself.</summary>
	(ExpressionSyntax Value, SemanticModel Model) GetDeclaredValue(ExpressionSyntax style)
		=> semanticModel.GetSymbolInfo(style, cancellationToken).Symbol is ISymbol member and (IFieldSymbol { IsReadOnly: true } or IPropertySymbol { SetMethod: null, IsVirtual: false, IsOverride: false })
			&& member.DeclaringSyntaxReferences is [SyntaxReference declaration]
			// In an editor, a member of another project has source too
			&& semanticModel.Compilation.ContainsSyntaxTree(declaration.SyntaxTree)
			&& GetInitialValue(declaration.GetSyntax(cancellationToken)) is ExpressionSyntax value
				? (FluentChain.StripParentheses(value), semanticModel.Compilation.GetSemanticModel(declaration.SyntaxTree))
				: (style, semanticModel);

	string? FindMissingPropertyName(ExpressionSyntax style, SemanticModel model, INamedTypeSymbol targetType, INamedTypeSymbol controlType)
		// An app's own method can take a property and not set it
		=> style is BaseObjectCreationExpressionSyntax || (style is InvocationExpressionSyntax call && FluentChain.FromCall(call).Root is BaseObjectCreationExpressionSyntax)
			? style.DescendantNodes()
				.OfType<MemberAccessExpressionSyntax>()
				.Select(member => FindSetProperty(member, model, symbols, targetType, cancellationToken)?.Name)
				.FirstOrDefault(name => name is not null && MarkupMethodProperties.FindProperty(controlType, name) is null)
			: null;
}