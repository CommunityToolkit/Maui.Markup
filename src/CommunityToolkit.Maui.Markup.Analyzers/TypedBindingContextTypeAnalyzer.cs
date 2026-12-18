using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A binding whose BindingContext can never be its type, and the BindingContext the code proves.</summary>
readonly record struct TypedBindingContextMismatch(TypedBindingContextUse Use, ProvenBindingContext BindingContext);

/// <summary>Reports a typed binding whose BindingContext is certain to be of a type that can never be the binding's TBindingContext.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TypedBindingContextTypeAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM001";
	public const string TypeParameterNameProperty = "TypeParameterName";
	public const string BindingContextTypeIdProperty = "BindingContextTypeId";
	public const string SourceParameterNameProperty = "SourceParameterName";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.BindingContextTypeTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.BindingContextTypeMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.BindingContextTypeDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri + DiagnosticId.ToLowerInvariant());

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (!MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				return;
			}

			var writerCache = new BindingContextWriterCache(symbols);
			compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeInvocation(nodeContext, symbols, writerCache), SyntaxKind.InvocationExpression);
		});
	}

	/// <summary>Finds each binding of a typed Bind call whose BindingContext is proven to be a type the binding can never accept. The analyzer and its code fixes share it, so a fix is offered only for what the analyzer reports.</summary>
	internal static IReadOnlyList<TypedBindingContextMismatch> FindMismatches(InvocationExpressionSyntax invocation, SemanticModel semanticModel, MarkupSymbols symbols, BindingContextWriterCache writerCache, CancellationToken cancellationToken)
	{
		if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess
			|| !TypedBindingCall.IsCandidateName(memberAccess.Name.Identifier.ValueText)
			|| semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method
			|| !TypedBindingCall.IsTypedBindingMethod(method, symbols))
		{
			return [];
		}

		var uses = TypedBindingCall.GetBindingContextUses(invocation, method, semanticModel, symbols, cancellationToken)
			.Where(static use => BindingContextResolver.IsProvableType(use.BindingContextType))
			.ToList();

		if (uses.Count is 0)
		{
			return [];
		}

		var resolver = new BindingContextResolver(semanticModel, symbols, writerCache, cancellationToken);
		if (!resolver.TryGetBindingContext(invocation, out var bindingContext))
		{
			return [];
		}

		// Only a type that no object of the BindingContext's type could ever be: an interface, an unsealed base type or object always converts.
		return uses
			.Where(use => !semanticModel.Compilation.ClassifyConversion(bindingContext.Type, use.BindingContextType).Exists)
			.Select(use => new TypedBindingContextMismatch(use, bindingContext))
			.ToList();
	}

	static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, MarkupSymbols symbols, BindingContextWriterCache writerCache)
	{
		var invocation = (InvocationExpressionSyntax)context.Node;
		var mismatches = FindMismatches(invocation, context.SemanticModel, symbols, writerCache, context.CancellationToken);
		if (mismatches.Count is 0)
		{
			return;
		}

		var methodName = (context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol as IMethodSymbol)?.Name ?? string.Empty;

		foreach (var (use, bindingContext) in mismatches)
		{
			var properties = ImmutableDictionary<string, string?>.Empty
				.Add(TypeParameterNameProperty, use.TypeParameterName)
				.Add(BindingContextTypeIdProperty, DocumentationCommentId.CreateReferenceId(bindingContext.Type))
				.Add(SourceParameterNameProperty, use.SourceParameterName);

			context.ReportDiagnostic(Diagnostic.Create(
				rule,
				use.TypeLocation,
				[bindingContext.Source],
				properties,
				string.Concat(methodName, " ", use.GetterParameterName),
				MarkupSymbols.GetDisplayName(use.BindingContextType),
				MarkupSymbols.GetDisplayName(bindingContext.Type),
				DescribeOrigin(bindingContext),
				use.SourceParameterName));
		}
	}

	static string DescribeOrigin(ProvenBindingContext bindingContext)
	{
		var format = bindingContext.Origin switch
		{
			BindingContextOrigin.SetOnObject => Resources.BindingContextOriginSetOnObject,
			BindingContextOrigin.SetOnLocal => Resources.BindingContextOriginSetOnLocal,
			BindingContextOrigin.Constructor => Resources.BindingContextOriginConstructor,
			BindingContextOrigin.BaseConstructor => Resources.BindingContextOriginBaseConstructor,
			BindingContextOrigin.Inherited => Resources.BindingContextOriginInherited,
			_ => Resources.BindingContextOriginItem
		};

		return string.Format(CultureInfo.InvariantCulture, format, bindingContext.OwnerName);
	}
}