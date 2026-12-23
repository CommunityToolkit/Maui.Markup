using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Suggests Markup's fluent methods for a control whose object initializer sets properties that have one.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ObjectInitializerAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM007";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm007";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.ObjectInitializerTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.ObjectInitializerMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString lastPropertiesMessageFormat = new LocalizableResourceString(nameof(Resources.ObjectInitializerLastPropertiesMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.ObjectInitializerDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor wholeInitializerRule = new(DiagnosticId, title, messageFormat, category, DiagnosticSeverity.Info, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);
	static readonly DiagnosticDescriptor lastPropertiesRule = new(DiagnosticId, title, lastPropertiesMessageFormat, category, DiagnosticSeverity.Info, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [wholeInitializerRule, lastPropertiesRule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeCreation(nodeContext, symbols), SyntaxKind.ObjectCreationExpression, SyntaxKind.ImplicitObjectCreationExpression);
			}
		});
	}

	static void AnalyzeCreation(SyntaxNodeAnalysisContext context, MarkupSymbols symbols)
	{
		var creation = (BaseObjectCreationExpressionSyntax)context.Node;
		if (!new InitializerConversionFinder(context.SemanticModel, symbols, context.CancellationToken).TryFind(creation, out var conversion))
		{
			return;
		}

		// Only `new Label`: the initializer often spans the whole page, and the objects inside it have results of their own.
		var span = TextSpan.FromBounds(creation.SpanStart, creation is ObjectCreationExpressionSyntax { Type: TypeSyntax type } ? type.Span.End : creation.ArgumentList!.Span.End);
		context.ReportDiagnostic(conversion.KeptMemberCount is 0
			? Diagnostic.Create(wholeInitializerRule, Location.Create(creation.SyntaxTree, span), MarkupSymbols.GetDisplayName(conversion.CreatedType))
			: Diagnostic.Create(lastPropertiesRule, Location.Create(creation.SyntaxTree, span), MarkupSymbols.GetDisplayName(conversion.CreatedType), GetNamesOfMovedProperties(conversion)));
	}

	static string GetNamesOfMovedProperties(InitializerConversion conversion)
		=> string.Join(", ", conversion.Creation.Initializer!.Expressions.Skip(conversion.KeptMemberCount).OfType<AssignmentExpressionSyntax>().Select(static assignment => assignment.Left.ToString()));
}