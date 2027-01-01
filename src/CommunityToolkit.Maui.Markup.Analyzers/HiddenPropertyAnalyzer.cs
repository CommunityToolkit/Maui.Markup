using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a Markup call that sets a property of a base type which the control hides with <see langword="new"/>, so the control's own property doesn't change.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HiddenPropertyAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM003";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.HiddenPropertyTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.HiddenPropertyMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.HiddenPropertyDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, "Usage", DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				compilationContext.RegisterOperationAction(operationContext => AnalyzeInvocation(operationContext, symbols), OperationKind.Invocation);
			}
		});
	}

	// A cast in the code stays: it says that the base type's property is meant
	internal static INamedTypeSymbol? GetReceiverType(IInvocationOperation invocation)
	{
		var receiver = invocation.Arguments.FirstOrDefault(static argument => argument.Parameter?.Ordinal is 0)?.Value;
		var type = receiver is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand.Type : receiver?.Type;

		while (type is ITypeParameterSymbol typeParameter)
		{
			type = typeParameter.ConstraintTypes.FirstOrDefault(static constraint => constraint.TypeKind is TypeKind.Class or TypeKind.TypeParameter);
		}

		return type as INamedTypeSymbol;
	}

	internal static Location GetMethodNameLocation(SyntaxNode invocation) => (invocation as InvocationExpressionSyntax)?.Expression switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.GetLocation(),
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.GetLocation(),
		SimpleNameSyntax name => name.Identifier.GetLocation(),
		_ => invocation.GetLocation()
	};

	static void AnalyzeInvocation(OperationAnalysisContext context, MarkupSymbols symbols)
	{
		var invocation = (IInvocationOperation)context.Operation;

		// MAUI's own properties never hide one with another BindableProperty, which a test checks
		if (!invocation.TargetMethod.IsExtensionMethod
			|| GetReceiverType(invocation) is not INamedTypeSymbol receiverType
			|| symbols.IsControlsType(receiverType)
			|| !symbols.IsMarkupFluentMethod(invocation.TargetMethod))
		{
			return;
		}

		foreach (var setProperty in MarkupMethodProperties.FindSetProperties(invocation.TargetMethod, receiverType, symbols))
		{
			if (!IsLeftOutOfFontCall(invocation, setProperty.Name)
				&& FindHidingProperty(receiverType, setProperty, symbols) is IPropertySymbol hidingProperty
				&& !ChecksForType(invocation.TargetMethod, hidingProperty.ContainingType, symbols))
			{
				context.ReportDiagnostic(CreateDiagnostic(invocation, setProperty, hidingProperty));
			}
		}
	}

	// Font() sets only the properties whose arguments the call passes. An app's Font(value) has none of these parameters
	static bool IsLeftOutOfFontCall(IInvocationOperation invocation, string propertyName)
	{
		var arguments = invocation.Arguments.Where(argument => (propertyName, argument.Parameter?.Name) is ("FontFamily", "family") or ("FontSize", "size") or ("FontAttributes", "bold" or "italic")).ToList();

		return invocation.TargetMethod.Name is "Font" && arguments.Count > 0 && arguments.All(static argument => argument.ArgumentKind is ArgumentKind.DefaultValue);
	}

	static IPropertySymbol? FindHidingProperty(INamedTypeSymbol receiverType, IPropertySymbol setProperty, MarkupSymbols symbols)
	{
		var isBindable = HasBindableField(setProperty);

		for (var type = receiverType; type is not null && !symbols.IsControlsType(type) && !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, setProperty.ContainingType); type = type.BaseType)
		{
			if (type.GetMembers(setProperty.Name).OfType<IPropertySymbol>().FirstOrDefault(static property => property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsOverride: false }) is IPropertySymbol property
				// Without a field of its own, it reads and writes the BindableProperty of the property it hides
				&& (!isBindable || HasBindableField(property)))
			{
				return property.SetMethod is { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false } ? property : null;
			}
		}

		return null;
	}

	static bool HasBindableField(IPropertySymbol property) => property.ContainingType.GetMembers(property.Name + "Property").Any(static member => member is IFieldSymbol { IsStatic: true });

	// A method that [GenerateMarkupExtensions] generates checks for each opted-in control that hides the property, and sets that control's own one
	static bool ChecksForType(IMethodSymbol method, INamedTypeSymbol type, MarkupSymbols symbols)
	{
		if (!symbols.IsGeneratedForApp(method))
		{
			return false;
		}

		var typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
		var declarations = (method.ReducedFrom ?? method).DeclaringSyntaxReferences;

		// The method of another project can't be read
		return declarations.IsEmpty || declarations.Any(declaration => declaration.GetSyntax().DescendantNodes()
			.OfType<DeclarationPatternSyntax>()
			.Any(pattern => string.Equals(pattern.Type.ToString(), typeName, StringComparison.Ordinal)));
	}

	static Diagnostic CreateDiagnostic(IInvocationOperation invocation, IPropertySymbol setProperty, IPropertySymbol hidingProperty)
	{
		var (setTypeName, hidingTypeName) = MarkupSymbols.GetDistinctDisplayNames(setProperty.ContainingType, hidingProperty.ContainingType);
		var fieldName = hidingProperty.Name + "Property";
		var advice = invocation.SemanticModel is SemanticModel semanticModel
			&& hidingProperty.ContainingType.GetMembers(fieldName).FirstOrDefault() is IFieldSymbol field
			&& semanticModel.IsAccessible(invocation.Syntax.SpanStart, field)
				? string.Format(CultureInfo.InvariantCulture, HasLightAndDarkValues(invocation.TargetMethod) ? Resources.HiddenPropertyAdviceAppThemeBinding : Resources.HiddenPropertyAdviceSet, hidingTypeName, fieldName)
				: Resources.HiddenPropertyAdviceAssign;

		return Diagnostic.Create(rule, GetMethodNameLocation(invocation.Syntax), invocation.TargetMethod.Name, setTypeName, setProperty.Name, hidingTypeName, advice);
	}

	static bool HasLightAndDarkValues(IMethodSymbol method) => method.Parameters is [.., { Name: "light" }, { Name: "dark" }];
}