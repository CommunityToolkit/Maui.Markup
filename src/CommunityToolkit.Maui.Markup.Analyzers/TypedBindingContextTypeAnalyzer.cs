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
	public const string TemplateSubclassDiagnosticId = "MCTM002";
	public const string TypeParameterNameProperty = "TypeParameterName";
	public const string BindingContextTypeIdProperty = "BindingContextTypeId";
	public const string SourceParameterNameProperty = "SourceParameterName";
	public const string RelativeSourceProperty = "RelativeSource";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.BindingContextTypeTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.BindingContextTypeMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.BindingContextTypeDescription), Resources.ResourceManager, typeof(Resources));

	static readonly LocalizableString templateSubclassTitle = new LocalizableResourceString(nameof(Resources.TemplateSubclassTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString templateSubclassDescription = new LocalizableResourceString(nameof(Resources.TemplateSubclassDescription), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString templateSubclassUseMessageFormat = new LocalizableResourceString(nameof(Resources.TemplateSubclassUseMessageFormat), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: helpLinkUri + DiagnosticId.ToLowerInvariant());

	// Roslyn requires the CompilationEnd tag here (RS1037), and lists the whole ID of a tagged descriptor as build-only for editors.
	// A separate ID keeps MCTM001 off that list.
	static readonly DiagnosticDescriptor templateSubclassBindingRule = new(TemplateSubclassDiagnosticId, templateSubclassTitle, messageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: templateSubclassDescription, helpLinkUri: helpLinkUri + TemplateSubclassDiagnosticId.ToLowerInvariant(), customTags: WellKnownDiagnosticTags.CompilationEnd);
	static readonly DiagnosticDescriptor templateSubclassUseRule = new(TemplateSubclassDiagnosticId, templateSubclassTitle, templateSubclassUseMessageFormat, category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: templateSubclassDescription, helpLinkUri: helpLinkUri + TemplateSubclassDiagnosticId.ToLowerInvariant(), customTags: WellKnownDiagnosticTags.CompilationEnd);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule, templateSubclassBindingRule, templateSubclassUseRule];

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
			var templateSubclassChecker = new TemplateSubclassChecker();
			compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeInvocation(nodeContext, symbols, writerCache, templateSubclassChecker), SyntaxKind.InvocationExpression);
			compilationContext.RegisterSyntaxNodeAction(nodeContext => AddTemplateSubclassPlacement(nodeContext, symbols, writerCache, templateSubclassChecker), SyntaxKind.ObjectCreationExpression);
			compilationContext.RegisterCompilationEndAction(endContext => ReportTemplateSubclassMismatches(endContext, symbols, templateSubclassChecker));
		});
	}

	/// <summary>Finds each binding of a typed Bind call whose BindingContext is proven to be a type the binding can never accept. The analyzer and its code fixes share it, so a fix is offered only for what the analyzer reports.</summary>
	internal static IReadOnlyList<TypedBindingContextMismatch> FindMismatches(InvocationExpressionSyntax invocation, SemanticModel semanticModel, MarkupSymbols symbols, BindingContextWriterCache writerCache, CancellationToken cancellationToken)
		=> FindMismatches(invocation, semanticModel, symbols, writerCache, null, cancellationToken);

	static IReadOnlyList<TypedBindingContextMismatch> FindMismatches(InvocationExpressionSyntax invocation, SemanticModel semanticModel, MarkupSymbols symbols, BindingContextWriterCache writerCache, TemplateSubclassChecker? templateSubclassChecker, CancellationToken cancellationToken)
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

		var quickResolver = new BindingContextResolver(semanticModel, symbols, writerCache, cancellationToken) { SkipsContextChanges = true };
		if (quickResolver.TryGetBindingContext(invocation, out var uncheckedContext)
			? uses.All(use => CanTake(use, uncheckedContext))
			: quickResolver.TemplateSubclassConstructors.IsEmpty)
		{
			return [];
		}

		var resolver = new BindingContextResolver(semanticModel, symbols, writerCache, cancellationToken);
		if (!resolver.TryGetBindingContext(invocation, out var bindingContext))
		{
			if (!resolver.TemplateSubclassConstructors.IsEmpty)
			{
				uses.ForEach(use => templateSubclassChecker?.AddBinding(new(resolver.TemplateSubclassConstructors, method.Name, use)));
			}

			return [];
		}

		return uses
			.Where(use => !CanTake(use, bindingContext))
			.Select(use => new TypedBindingContextMismatch(use, bindingContext))
			.ToList();

		// Only a type that no object of the BindingContext's type could ever be doesn't fit: an interface, an unsealed base type or object always converts.
		bool CanTake(TypedBindingContextUse use, ProvenBindingContext provenContext)
			=> semanticModel.Compilation.ClassifyConversion(provenContext.Type, use.BindingContextType).Exists;
	}

	static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, MarkupSymbols symbols, BindingContextWriterCache writerCache, TemplateSubclassChecker templateSubclassChecker)
	{
		var invocation = (InvocationExpressionSyntax)context.Node;
		var mismatches = FindMismatches(invocation, context.SemanticModel, symbols, writerCache, templateSubclassChecker, context.CancellationToken);
		if (mismatches.Count is 0)
		{
			return;
		}

		var methodName = (context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol as IMethodSymbol)?.Name ?? string.Empty;

		foreach (var (use, bindingContext) in mismatches)
		{
			context.ReportDiagnostic(CreateBindingDiagnostic(rule, symbols, methodName, use, bindingContext.Type, DescribeOrigin(bindingContext), [bindingContext.Source], canChangeType: true, hasThePageAsParent: IsInATemplateWithThePageAsParent(bindingContext)));
		}
	}

	static void AddTemplateSubclassPlacement(SyntaxNodeAnalysisContext context, MarkupSymbols symbols, BindingContextWriterCache writerCache, TemplateSubclassChecker templateSubclassChecker)
	{
		var templateCreation = (ObjectCreationExpressionSyntax)context.Node;
		if (!BindingContextResolver.IsItemTemplatePlacement(templateCreation))
		{
			return;
		}

		var resolver = new BindingContextResolver(context.SemanticModel, symbols, writerCache, context.CancellationToken);
		if (!resolver.TryGetPlacedTemplateSubclassConstructor(templateCreation, out var constructor))
		{
			return;
		}

		if (!resolver.TryGetItemContextOfPlacedTemplateSubclass(templateCreation, out var itemContext))
		{
			templateSubclassChecker.AddPlacementWithUnprovenItems(constructor);
			return;
		}

		var placedIn = context.SemanticModel.GetEnclosingSymbol(templateCreation.SpanStart, context.CancellationToken);
		var placedInType = placedIn as INamedTypeSymbol ?? placedIn?.ContainingType;
		templateSubclassChecker.AddPlacement(new(constructor, templateCreation.GetLocation(), MarkupSymbols.GetDisplayName(placedInType), itemContext));
	}

	static void ReportTemplateSubclassMismatches(CompilationAnalysisContext context, MarkupSymbols symbols, TemplateSubclassChecker templateSubclassChecker)
	{
		var (wrongBindings, wrongPlacements) = templateSubclassChecker.FindMismatches(context.Compilation, context.CancellationToken);

		foreach (var (binding, placements) in wrongBindings)
		{
			var firstPlacement = placements[0];
			var itemType = firstPlacement.ItemContext.Type;
			var origin = string.Format(
				CultureInfo.InvariantCulture,
				Resources.BindingContextOriginTemplateSubclassItem,
				firstPlacement.ItemContext.OwnerName,
				MarkupSymbols.GetDisplayName(firstPlacement.Constructor.ContainingType),
				firstPlacement.PlacedInTypeName);

			context.ReportDiagnostic(CreateBindingDiagnostic(
				templateSubclassBindingRule,
				symbols,
				binding.MethodName,
				binding.Use,
				itemType,
				origin,
				placements.SelectMany(static placement => new[] { placement.ItemContext.Source, placement.CreationLocation }),
				canChangeType: placements.All(placement => SymbolEqualityComparer.Default.Equals(placement.ItemContext.Type, itemType)),
				hasThePageAsParent: true));
		}

		foreach (var (placement, bindings) in wrongPlacements)
		{
			var firstBinding = bindings[0];
			var (getterTypeName, itemTypeName) = MarkupSymbols.GetDistinctDisplayNames(firstBinding.Use.BindingContextType, placement.ItemContext.Type);

			context.ReportDiagnostic(Diagnostic.Create(
				templateSubclassUseRule,
				placement.CreationLocation,
				[placement.ItemContext.Source, .. bindings.Select(static binding => binding.Use.TypeLocation)],
				MarkupSymbols.GetDisplayName(placement.Constructor.ContainingType),
				DescribeGetter(firstBinding.MethodName, firstBinding.Use),
				getterTypeName,
				placement.ItemContext.OwnerName,
				itemTypeName));
		}
	}

	static Diagnostic CreateBindingDiagnostic(DiagnosticDescriptor descriptor, MarkupSymbols symbols, string methodName, TypedBindingContextUse use, ITypeSymbol bindingContextType, string origin, IEnumerable<Location> bindingContextLocations, bool canChangeType, bool hasThePageAsParent)
	{
		var properties = ImmutableDictionary<string, string?>.Empty
			.Add(TypeParameterNameProperty, use.TypeParameterName)
			.Add(SourceParameterNameProperty, use.SourceParameterName);

		// Without the type, the code fix can only pass a source: no single type fits all the items a template gets.
		if (canChangeType)
		{
			properties = properties.Add(BindingContextTypeIdProperty, DocumentationCommentId.CreateReferenceId(bindingContextType));
		}

		var (getterTypeName, bindingContextTypeName) = MarkupSymbols.GetDistinctDisplayNames(use.BindingContextType, bindingContextType);

		// AncestorBindingContext<APage> would look for a BindingContext that is a page, find none, and show nothing without an error.
		var relativeSourceMethod = symbols.DerivesFrom(use.BindingContextType, symbols.Element) ? "Ancestor" : "AncestorBindingContext";
		var ancestorSource = $"Relative.{relativeSourceMethod}<{use.BindingContextTypeCode}>()";

		// Outside a list's templates, nothing shows that a parent could have this type, so the light bulb would offer a source that finds nothing.
		if (use.CanBeTheBoundObject || (hasThePageAsParent && use.CanUseAncestorSource))
		{
			properties = properties.Add(RelativeSourceProperty, use.CanBeTheBoundObject ? "Relative.Self" : ancestorSource);
		}

		return Diagnostic.Create(
			descriptor,
			use.TypeLocation,
			bindingContextLocations,
			properties,
			DescribeGetter(methodName, use),
			getterTypeName,
			bindingContextTypeName,
			origin,
			use.SourceParameterName,
			(use.CanBeTheBoundObject, use.CanUseAncestorSource) switch
			{
				(true, true) => $"Relative.Self for the control itself, or {ancestorSource}",
				(true, false) => "Relative.Self for the control itself, also",
				(false, true) => ancestorSource,
				(false, false) => "a field or parameter that holds it, also"
			});
	}

	// Not for an EmptyViewTemplate: as of .NET MAUI 11.0.20, its view gets no parent on Windows, so a source from an ancestor finds nothing there.
	static bool IsInATemplateWithThePageAsParent(ProvenBindingContext bindingContext)
		=> bindingContext.Origin is BindingContextOrigin.ItemsSourceItem or BindingContextOrigin.SelectedItem or BindingContextOrigin.ItemsSourceGroup or BindingContextOrigin.ListHeaderOrFooter;

	static string DescribeGetter(string methodName, TypedBindingContextUse use) => string.Concat(methodName, " ", use.GetterParameterName);

	static string DescribeOrigin(ProvenBindingContext bindingContext)
	{
		var format = bindingContext.Origin switch
		{
			BindingContextOrigin.SetOnObject => Resources.BindingContextOriginSetOnObject,
			BindingContextOrigin.SetOnLocal => Resources.BindingContextOriginSetOnLocal,
			BindingContextOrigin.Constructor => Resources.BindingContextOriginConstructor,
			BindingContextOrigin.BaseConstructor => Resources.BindingContextOriginBaseConstructor,
			BindingContextOrigin.Inherited => Resources.BindingContextOriginInherited,
			BindingContextOrigin.ItemsSourceGroup => Resources.BindingContextOriginGroup,
			BindingContextOrigin.ListHeaderOrFooter or BindingContextOrigin.EmptyView => Resources.BindingContextOriginItemsViewProperty,
			BindingContextOrigin.SelectedItem => Resources.BindingContextOriginSelectedItem,
			_ => Resources.BindingContextOriginItem
		};

		return string.Format(CultureInfo.InvariantCulture, format, bindingContext.OwnerName);
	}
}