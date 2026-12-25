using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a template that creates something that its control can never show, such as a page in a CollectionView, and a function or a template given to Header, Footer or EmptyView. Template methods and DataTemplate take a <c>Func&lt;object&gt;</c>, so the compiler accepts anything.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TemplateContentAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM014";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm014";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.TemplateContentTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.TemplateContentMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString selectorMessageFormat = new LocalizableResourceString(nameof(Resources.TemplateContentSelectorMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString valueMessageFormat = new LocalizableResourceString(nameof(Resources.TemplateContentFunctionOrTemplateMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.TemplateContentDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);
	static readonly DiagnosticDescriptor selectorRule = new(DiagnosticId, title, selectorMessageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);
	static readonly DiagnosticDescriptor valueRule = new(DiagnosticId, title, valueMessageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule, selectorRule, valueRule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeNode(nodeContext, symbols), SyntaxKind.InvocationExpression, SyntaxKind.SimpleAssignmentExpression);
			}
		});
	}

	static void AnalyzeNode(SyntaxNodeAnalysisContext context, MarkupSymbols symbols)
	{
		if (!TryGetTemplateValue(context.Node, context.SemanticModel, symbols, context.CancellationToken, out var value))
		{
			return;
		}

		if (value.IsSelectorForItemTemplateOfLayout(context.SemanticModel, symbols, context.CancellationToken))
		{
			context.ReportDiagnostic(Diagnostic.Create(selectorRule, value.Expression.GetLocation()));
			return;
		}

		if (value.IsFunctionForValueProperty(context.SemanticModel, context.CancellationToken)
			|| value.IsTemplateForValueProperty(context.SemanticModel, symbols, context.CancellationToken))
		{
			context.ReportDiagnostic(Diagnostic.Create(valueRule, value.Expression.GetLocation(), value.Property.Name));
			return;
		}

		foreach (var content in value.FindWrongContent(context.SemanticModel, symbols, context.CancellationToken))
		{
			context.ReportDiagnostic(Diagnostic.Create(rule, GetTypeName(content.Creator).GetLocation(), value.Property.Name, value.Property.ContentTypeName, MarkupSymbols.GetDisplayName(content.Type)));
		}
	}

	/// <summary>Finds the value that a call or an assignment gives to a template property.</summary>
	internal static bool TryGetTemplateValue(SyntaxNode node, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken, out TemplateValue value)
	{
		switch (node)
		{
			case InvocationExpressionSyntax call
				when GetName(call.Expression) is string methodName && TemplateProperty.IsCandidateName(methodName)
					&& semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { Parameters: [.., IParameterSymbol parameter] } method
					&& TemplateProperty.TryFindSetBy(method, symbols, out var property)
					&& TypedBindingCall.FindArgument(call, method, parameter.Name) is ArgumentSyntax argument:
				value = new(property, argument.Expression, parameter.Type);
				return true;

			case AssignmentExpressionSyntax assignment
				when GetName(assignment.Left) is string propertyName && TemplateProperty.IsCandidateName(propertyName)
					&& semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IPropertySymbol assignedProperty
					&& TemplateProperty.TryFind(assignedProperty, symbols, out var property):
				value = new(property, assignment.Right, assignedProperty.Type);
				return true;

			default:
				value = default;
				return false;
		}
	}

	static string? GetName(ExpressionSyntax member) => member switch
	{
		SimpleNameSyntax name => name.Identifier.ValueText,
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
		_ => null
	};

	// A template can be long, and the type name says what is wrong
	internal static ExpressionSyntax GetTypeName(ExpressionSyntax creator)
		=> (creator is InvocationExpressionSyntax lastCall ? FluentChain.FromCall(lastCall).Root : creator) is ObjectCreationExpressionSyntax creation ? creation.Type : creator;
}