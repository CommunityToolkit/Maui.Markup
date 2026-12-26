using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Reports a null given to a parameter of Markup that isn't nullable: the parameter's own type decides.
/// Also reports a null <c>Color</c> for the two brush methods that <see cref="NullArgumentFinder"/> names, because it crashes the app.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NullArgumentAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM018";

	/// <summary>A key of <see cref="Diagnostic.Properties"/>: the null is a <c>Color</c> that would become a brush.</summary>
	public const string NullColorProperty = "NullColor";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.NullArgumentTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.NullArgumentMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString itemMessageFormat = new LocalizableResourceString(nameof(Resources.NullArgumentItemMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString colorMessageFormat = new LocalizableResourceString(nameof(Resources.NullArgumentColorMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.NullArgumentDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());
	static readonly DiagnosticDescriptor itemRule = new(DiagnosticId, title, itemMessageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());
	static readonly DiagnosticDescriptor colorRule = new(DiagnosticId, title, colorMessageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule, itemRule, colorRule];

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

		var methodName = method.MethodKind is MethodKind.Constructor ? method.ContainingType.Name : method.Name;
		Report(rule, parameter.Type, NullArgumentFinder.FindNulls(argument.Value));

		if (parameter.Type is INamedTypeSymbol { TypeArguments: [ITypeSymbol itemType] })
		{
			Report(itemRule, itemType, NullArgumentFinder.FindItems(argument.Value).SelectMany(NullArgumentFinder.FindNulls));
		}

		if (NullArgumentFinder.FindPlatformThatCrashesOnNullColor(parameter) is string platform)
		{
			foreach (var nullColor in NullArgumentFinder.FindNullColors(argument.Value))
			{
				context.ReportDiagnostic(Diagnostic.Create(colorRule, nullColor.Syntax.GetLocation(), ImmutableDictionary<string, string?>.Empty.Add(NullColorProperty, null), methodName, platform));
			}
		}

		void Report(DiagnosticDescriptor descriptor, ITypeSymbol type, IEnumerable<IOperation> nulls)
		{
			// The app decides whether a type parameter, such as TValue, takes null
			if (type is not { IsReferenceType: true, NullableAnnotation: NullableAnnotation.NotAnnotated, TypeKind: not TypeKind.TypeParameter })
			{
				return;
			}

			foreach (var nullValue in nulls)
			{
				context.ReportDiagnostic(Diagnostic.Create(descriptor, nullValue.Syntax.GetLocation(), methodName, parameter.Name));
			}
		}
	}
}