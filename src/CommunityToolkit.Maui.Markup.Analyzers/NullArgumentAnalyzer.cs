using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a null given to a parameter of Markup that isn't nullable. The parameter's own type decides, so there is no list of methods.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NullArgumentAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM018";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.NullArgumentTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.NullArgumentMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.NullArgumentDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				compilationContext.RegisterOperationAction(operationContext => AnalyzeArgument(operationContext, symbols.MarkupAssembly), OperationKind.Argument);
			}
		});
	}

	static void AnalyzeArgument(OperationAnalysisContext context, IAssemblySymbol markupAssembly)
	{
		var argument = (IArgumentOperation)context.Operation;

		// The original definition has Markup's own annotations, whatever the app's nullable setting is
		if (argument.Parameter?.OriginalDefinition is not IParameterSymbol { ContainingSymbol: IMethodSymbol method } parameter
			|| !SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, markupAssembly))
		{
			return;
		}

		var value = argument.Value is IConversionOperation { Operand: ICollectionExpressionOperation collection } ? collection : argument.Value;
		var (type, values) = value is ICollectionExpressionOperation items && parameter.Type is INamedTypeSymbol { TypeArguments: [ITypeSymbol itemType] }
			? (itemType, items.Elements)
			: (parameter.Type, [value]);

		// The app decides whether a type parameter, such as TValue, takes null
		if (type is not { IsReferenceType: true, NullableAnnotation: NullableAnnotation.NotAnnotated, TypeKind: not TypeKind.TypeParameter })
		{
			return;
		}

		foreach (var nullValue in values.SelectMany(NullArgumentFinder.FindNulls))
		{
			context.ReportDiagnostic(Diagnostic.Create(rule, nullValue.Syntax.GetLocation(), method.MethodKind is MethodKind.Constructor ? method.ContainingType.Name : method.Name, parameter.Name));
		}
	}
}