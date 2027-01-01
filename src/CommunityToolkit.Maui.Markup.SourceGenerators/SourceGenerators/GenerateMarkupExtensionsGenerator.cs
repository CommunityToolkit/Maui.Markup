using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record AppAnalysisModel(EquatableArray<ControlContribution> Contributions, EquatableArray<MarkupRegistrationModel> Registrations, EquatableArray<DiagnosticInfo> Diagnostics);

[Generator(LanguageNames.CSharp)]
class GenerateMarkupExtensionsGenerator : IIncrementalGenerator
{
	const string attributeName = "CommunityToolkit.Maui.Markup.GenerateMarkupExtensionsAttribute";

	// Leaves room for ".g.cs" within the file name limit of every file system
	const int maximumFileNameLength = 200;

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var analyses = context.SyntaxProvider.ForAttributeWithMetadataName(attributeName, CanHoldTheAttribute, AnalyzeControls);

		// Without the positions of the diagnostics, so that an edit above a control doesn't regenerate its class
		var controls = analyses.Select(static (analysis, _) => analysis.Contributions)
			.WithTrackingName("Controls");

		var classes = controls.Collect()
			.SelectMany(static (contributions, _) => Merge(contributions))
			.WithTrackingName("Classes");

		context.RegisterSourceOutput(classes, static (output, model) =>
			output.AddSource(GetHintName(model.ClassName), SourceText.From(MarkupEmitter.EmitClass(model, shouldDisableWarnings: true), Encoding.UTF8)));

		var registrations = analyses.Select(static (analysis, _) => analysis.Registrations)
			.Collect()
			.Select(static (registrations, _) => Merge(registrations))
			.WithTrackingName("Registrations");

		context.RegisterSourceOutput(registrations.SelectMany(static (merged, _) => merged.IsEmpty ? [] : new[] { merged }), static (output, merged) =>
			output.AddSource("MarkupPropertyRegistrations.g.cs", SourceText.From(MarkupEmitter.EmitRegistrations(merged), Encoding.UTF8)));

		var diagnostics = analyses.SelectMany(static (analysis, _) => analysis.Diagnostics.AsImmutableArray())
			.WithTrackingName("Diagnostics");

		context.RegisterSourceOutput(diagnostics.Combine(context.CompilationProvider), static (output, diagnostic) =>
			output.ReportDiagnostic(diagnostic.Left.ToDiagnostic(diagnostic.Right)));
	}

	static bool CanHoldTheAttribute(SyntaxNode node, CancellationToken token) => node is TypeDeclarationSyntax or CompilationUnitSyntax;

	static AppAnalysisModel AnalyzeControls(GeneratorAttributeSyntaxContext context, CancellationToken token)
	{
		var compilation = context.SemanticModel.Compilation;
		var contributions = ImmutableArray.CreateBuilder<ControlContribution>();
		var registrations = ImmutableArray.CreateBuilder<MarkupRegistrationModel>();
		var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
		MarkupCoverage? coverage = null;

		foreach (var attribute in context.Attributes)
		{
			if (attribute.AttributeClass is null)
			{
				continue;
			}

			coverage ??= new MarkupCoverage(attribute.AttributeClass.ContainingNamespace, compilation);
			var target = attribute.ConstructorArguments is [var argument] ? argument.Value as ITypeSymbol : context.TargetSymbol;
			var analysis = target switch
			{
				INamedTypeSymbol control => AppControlAnalyzer.Analyze(control, compilation, coverage, token),
				ITypeSymbol type => ControlAnalysis.CreateNothingGenerated(type.ToDisplayString(), NothingGeneratedReasons.NotAClass),
				_ => ControlAnalysis.CreateNothingGenerated(context.TargetSymbol.Name, NothingGeneratedReasons.NoControlNamed)
			};
			contributions.AddRange(analysis.Contributions);
			registrations.AddRange(analysis.Registrations);

			// On the attribute, because the developer can't change a control from another library
			var location = attribute.ApplicationSyntaxReference;
			diagnostics.AddRange(analysis.Diagnostics.Select(diagnostic => new DiagnosticInfo(diagnostic.DescriptorId, location?.SyntaxTree.FilePath ?? "", location?.Span ?? default, diagnostic.MessageArguments)));
		}

		return new(contributions.ToImmutable(), registrations.ToImmutable(), diagnostics.ToImmutable());
	}

	static EquatableArray<MarkupRegistrationModel> Merge(ImmutableArray<EquatableArray<MarkupRegistrationModel>> registrations) => registrations
		.SelectMany(static item => item.AsImmutableArray())
		.Distinct()
		.OrderBy(static registration => registration.DeclaringTypeName, StringComparer.Ordinal)
		.ThenBy(static registration => registration.PropertyName, StringComparer.Ordinal)
		.ToImmutableArray();

	static ImmutableArray<MarkupClassModel> Merge(ImmutableArray<EquatableArray<ControlContribution>> contributions)
	{
		var classes = ImmutableArray.CreateBuilder<MarkupClassModel>();
		var classNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		// Ordinal order, so that the output doesn't depend on the order of the files
		var contributionsByType = contributions.SelectMany(static item => item.AsImmutableArray())
			.GroupBy(static contribution => contribution.DeclaringTypeName, StringComparer.Ordinal)
			.OrderBy(static group => group.Key, StringComparer.Ordinal);

		foreach (var group in contributionsByType)
		{
			var setters = group.SelectMany(static contribution => contribution.Members.AsImmutableArray())
				.GroupBy(static member => (member.Setter.MethodName, ValueCount: member.Setter.Values.AsImmutableArray().Length, TakesALambda: member.Setter.Values.AsImmutableArray()[0].TemplateTypeName is not null))
				.Where(static overload => !overload.Any(static member => member.IsBlocked))
				.OrderBy(static overload => overload.Key.MethodName, StringComparer.Ordinal)
				.ThenBy(static overload => overload.Key.ValueCount)
				.Select(static overload => overload.First().Setter with { HidingTypes = MergeHidingTypes(overload) })
				.ToImmutableArray();

			if (setters.IsEmpty)
			{
				continue;
			}

			var contribution = group.First();
			classes.Add(new(GetUniqueName(contribution.ClassName, classNames), "internal", contribution.DeclaringTypeName, contribution.CrefTypeName, NeedsClassDocumentation: true, setters));
		}

		return classes.ToImmutable();
	}

	static ImmutableArray<HidingTypeModel> MergeHidingTypes(IEnumerable<MarkupMemberModel> members) =>
	[
		.. members.SelectMany(static member => member.Setter.HidingTypes.AsImmutableArray())
			.Distinct()
			.OrderByDescending(static hidingType => hidingType.InheritanceDepth)
			.ThenBy(static hidingType => hidingType.TypeName, StringComparer.Ordinal)
	];

	// File names that differ only by case would stop the generator
	static string GetUniqueName(string className, HashSet<string> classNames)
	{
		var uniqueName = className;
		for (var suffix = 2; !classNames.Add(uniqueName); suffix++)
		{
			uniqueName = className + "_" + suffix.ToString(CultureInfo.InvariantCulture);
		}

		return uniqueName;
	}

	// The class name of a generic type with long type arguments can be longer than a file name may be
	static string GetHintName(string className)
	{
		if (className.Length <= maximumFileNameLength)
		{
			return className + ".g.cs";
		}

		// FNV-1a, because string.GetHashCode differs between processes
		var hash = className.Aggregate(2166136261u, static (value, character) => unchecked((value ^ character) * 16777619u));

		return className.Substring(0, maximumFileNameLength) + "_" + hash.ToString("x8", CultureInfo.InvariantCulture) + ".g.cs";
	}
}