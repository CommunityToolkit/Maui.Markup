using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a typed binding that throws, or that can't read and write as it says.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TypedBindingWriteBackAnalyzer : DiagnosticAnalyzer
{
	public const string NothingToWriteBackDiagnosticId = "MCTM008";
	public const string NeverWritesBackDiagnosticId = "MCTM010";
	public const string UnwritableSourceDiagnosticId = "MCTM012";
	public const string ControlCannotBindTwoWayDiagnosticId = "MCTM013";
	public const string GetterParameterNameProperty = "GetterParameterName";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#";

	static readonly DiagnosticDescriptor itemItselfWithSetterRule = CreateRule(NothingToWriteBackDiagnosticId, nameof(Resources.NothingToWriteBackTitle), nameof(Resources.ItemItselfSetterMessageFormat), nameof(Resources.NothingToWriteBackDescription), DiagnosticSeverity.Error);
	static readonly DiagnosticDescriptor unnamedSourcePropertyRule = CreateRule(NothingToWriteBackDiagnosticId, nameof(Resources.NothingToWriteBackTitle), nameof(Resources.UnnamedSourcePropertyMessageFormat), nameof(Resources.NothingToWriteBackDescription), DiagnosticSeverity.Error);
	static readonly DiagnosticDescriptor commandDefaultPropertyRule = CreateRule(NothingToWriteBackDiagnosticId, nameof(Resources.NothingToWriteBackTitle), nameof(Resources.CommandDefaultPropertyMessageFormat), nameof(Resources.NothingToWriteBackDescription), DiagnosticSeverity.Error);
	static readonly DiagnosticDescriptor noDefaultPropertyRule = CreateRule(NothingToWriteBackDiagnosticId, nameof(Resources.NothingToWriteBackTitle), nameof(Resources.NoDefaultPropertyMessageFormat), nameof(Resources.NothingToWriteBackDescription), DiagnosticSeverity.Error);
	static readonly DiagnosticDescriptor twoWayByDefaultWithoutSetterRule = CreateRule(NeverWritesBackDiagnosticId, nameof(Resources.NeverWritesBackTitle), nameof(Resources.TwoWayByDefaultMessageFormat), nameof(Resources.NeverWritesBackDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor twoWayWithoutSetterRule = CreateRule(NeverWritesBackDiagnosticId, nameof(Resources.NeverWritesBackTitle), nameof(Resources.TwoWayModeMessageFormat), nameof(Resources.NeverWritesBackDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor oneWayToSourceWithoutSetterRule = CreateRule(NeverWritesBackDiagnosticId, nameof(Resources.NeverWritesBackTitle), nameof(Resources.OneWayToSourceMessageFormat), nameof(Resources.NeverWritesBackDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor missingConvertBackRule = CreateRule(NeverWritesBackDiagnosticId, nameof(Resources.NeverWritesBackTitle), nameof(Resources.MissingConvertBackMessageFormat), nameof(Resources.NeverWritesBackDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor unwritableSourceRule = CreateRule(UnwritableSourceDiagnosticId, nameof(Resources.UnwritableSourceTitle), nameof(Resources.UnwritableSourceMessageFormat), nameof(Resources.UnwritableSourceDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor controlTheUserCannotChangeRule = CreateRule(ControlCannotBindTwoWayDiagnosticId, nameof(Resources.ControlCannotBindTwoWayTitle), nameof(Resources.UserCannotChangeMessageFormat), nameof(Resources.ControlCannotBindTwoWayDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor readOnlyControlPropertyRule = CreateRule(ControlCannotBindTwoWayDiagnosticId, nameof(Resources.ControlCannotBindTwoWayTitle), nameof(Resources.ReadOnlyControlMessageFormat), nameof(Resources.ControlCannotBindTwoWayDescription), DiagnosticSeverity.Warning);

	static readonly DiagnosticDescriptor oneWayToSourceByDefaultWithoutSetterRule = CreateRule(NeverWritesBackDiagnosticId, nameof(Resources.NeverWritesBackTitle), nameof(Resources.OneWayToSourceByDefaultMessageFormat), nameof(Resources.NeverWritesBackDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor unchangeableDefaultPropertyRule = CreateRule(ControlCannotBindTwoWayDiagnosticId, nameof(Resources.ControlCannotBindTwoWayTitle), nameof(Resources.UnchangeableDefaultPropertyMessageFormat), nameof(Resources.ControlCannotBindTwoWayDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor controlValueTypeRule = CreateRule(UnwritableSourceDiagnosticId, nameof(Resources.UnwritableSourceTitle), nameof(Resources.SourceTypeMessageFormat), nameof(Resources.UnwritableSourceDescription), DiagnosticSeverity.Warning);

	static readonly DiagnosticDescriptor convertBackTypeRule = CreateRule(UnwritableSourceDiagnosticId, nameof(Resources.UnwritableSourceTitle), nameof(Resources.ConvertBackTypeMessageFormat), nameof(Resources.UnwritableSourceDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor unreachableConvertBackRule = CreateRule(NeverWritesBackDiagnosticId, nameof(Resources.NeverWritesBackTitle), nameof(Resources.UnreachableConvertBackMessageFormat), nameof(Resources.NeverWritesBackDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor unseenSetterRule = CreateRule(UnwritableSourceDiagnosticId, nameof(Resources.UnwritableSourceTitle), nameof(Resources.UnseenSetterMessageFormat), nameof(Resources.UnwritableSourceDescription), DiagnosticSeverity.Warning);
	static readonly DiagnosticDescriptor commandDefaultPropertyInLibraryRule = CreateRule(NothingToWriteBackDiagnosticId, nameof(Resources.NothingToWriteBackTitle), nameof(Resources.CommandDefaultPropertyInLibraryMessageFormat), nameof(Resources.NothingToWriteBackDescription), DiagnosticSeverity.Error);
	static readonly DiagnosticDescriptor noDefaultPropertyInLibraryRule = CreateRule(NothingToWriteBackDiagnosticId, nameof(Resources.NothingToWriteBackTitle), nameof(Resources.NoDefaultPropertyInLibraryMessageFormat), nameof(Resources.NothingToWriteBackDescription), DiagnosticSeverity.Error);

	// The app that references a class library can register a default property that the library's build never sees.
	static readonly ImmutableDictionary<BindingRule, DiagnosticDescriptor> libraryRules = new Dictionary<BindingRule, DiagnosticDescriptor>
	{
		{ BindingRule.CommandDefaultProperty, commandDefaultPropertyInLibraryRule },
		{ BindingRule.NoDefaultProperty, noDefaultPropertyInLibraryRule }
	}.ToImmutableDictionary();

	static readonly ImmutableDictionary<BindingRule, DiagnosticDescriptor> rules = new Dictionary<BindingRule, DiagnosticDescriptor>
	{
		{ BindingRule.ItemItselfWithSetter, itemItselfWithSetterRule },
		{ BindingRule.UnnamedSourceProperty, unnamedSourcePropertyRule },
		{ BindingRule.CommandDefaultProperty, commandDefaultPropertyRule },
		{ BindingRule.NoDefaultProperty, noDefaultPropertyRule },
		{ BindingRule.TwoWayByDefaultWithoutSetter, twoWayByDefaultWithoutSetterRule },
		{ BindingRule.TwoWayWithoutSetter, twoWayWithoutSetterRule },
		{ BindingRule.OneWayToSourceWithoutSetter, oneWayToSourceWithoutSetterRule },
		{ BindingRule.MissingConvertBack, missingConvertBackRule },
		{ BindingRule.UnwritableSource, unwritableSourceRule },
		{ BindingRule.ControlTheUserCannotChange, controlTheUserCannotChangeRule },
		{ BindingRule.ReadOnlyControlProperty, readOnlyControlPropertyRule },
		{ BindingRule.OneWayToSourceByDefaultWithoutSetter, oneWayToSourceByDefaultWithoutSetterRule },
		{ BindingRule.UnchangeableDefaultProperty, unchangeableDefaultPropertyRule },
		{ BindingRule.ControlValueType, controlValueTypeRule },
		{ BindingRule.ConvertBackType, convertBackTypeRule },
		{ BindingRule.UnreachableConvertBack, unreachableConvertBackRule },
		{ BindingRule.UnseenSetter, unseenSetterRule }
	}.ToImmutableDictionary();

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [.. rules.Values, .. libraryRules.Values];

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

			var registrations = new AppDefaultPropertyRegistrations(compilationContext.Compilation);
			compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeInvocation(nodeContext, symbols, registrations), SyntaxKind.InvocationExpression);
		});
	}

	static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, MarkupSymbols symbols, AppDefaultPropertyRegistrations registrations)
	{
		var invocation = (InvocationExpressionSyntax)context.Node;
		var name = invocation.Expression switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
			MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
			_ => invocation.Expression as SimpleNameSyntax
		};

		// Most invocations bind nothing, and asking for their symbol would slow every build.
		if (name is null || !TypedBindingCall.IsCandidateName(name.Identifier.ValueText))
		{
			return;
		}

		foreach (var problem in TypedBindingWriteBack.Find(invocation, context.SemanticModel, symbols, registrations, context.CancellationToken))
		{
			var properties = ImmutableDictionary<string, string?>.Empty.Add(GetterParameterNameProperty, problem.GetterParameterName);
			var location = problem.Getter.Expression.GetLocation();

			context.ReportDiagnostic(context.Compilation.Options.OutputKind is OutputKind.DynamicallyLinkedLibrary && libraryRules.TryGetValue(problem.Rule, out var libraryRule)
				? Diagnostic.Create(libraryRule, location, DiagnosticSeverity.Warning, additionalLocations: null, properties, [.. problem.MessageArguments])
				: Diagnostic.Create(rules[problem.Rule], location, properties, [.. problem.MessageArguments]));
		}
	}

	static DiagnosticDescriptor CreateRule(string id, string titleName, string messageFormatName, string descriptionName, DiagnosticSeverity severity)
		=> new(
			id,
			new LocalizableResourceString(titleName, Resources.ResourceManager, typeof(Resources)),
			new LocalizableResourceString(messageFormatName, Resources.ResourceManager, typeof(Resources)),
			category,
			severity,
			isEnabledByDefault: true,
			description: new LocalizableResourceString(descriptionName, Resources.ResourceManager, typeof(Resources)),
			helpLinkUri: helpLinkUri + id.ToLowerInvariant());
}