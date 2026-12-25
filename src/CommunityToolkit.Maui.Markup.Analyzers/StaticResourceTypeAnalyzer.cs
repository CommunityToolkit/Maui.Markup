using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a <c>StaticResource</c> call whose resource has a type that the property, or <c>T</c>, can't take.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StaticResourceTypeAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM021";

	// What the code fix needs, computed only for a report
	public const string ReadAsTypeProperty = "ReadAsType";
	public const string CastTypeProperty = "CastType";
	public const string ResourceTypeProperty = "ResourceType";
	public const string ValuesCallProperty = "ValuesCall";
	public const string SetterNameProperty = "SetterName";
	public const string StyledTypeProperty = "StyledType";
	public const string SimilarKeyProperty = "SimilarKey";

	const string methodName = "StaticResource";
	const int maximumSimilarKeys = 3;
	const int minimumCommonPrefix = 4;

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.StaticResourceTypeTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.StaticResourceTypeMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.StaticResourceTypeDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());

	// Only the edited file is read again after each keystroke
	static readonly SyntaxTreeValueProvider<ImmutableArray<ResourceWrite>> csharpFiles = new(CSharpResourceReader.Read);
	static readonly SourceTextValueProvider<XamlResourceFile?> xamlFiles = new(XamlResourceReader.Read);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (compilationContext.Compilation is CSharpCompilation compilation && MarkupSymbols.TryCreate(compilation, out var symbols))
			{
				var additionalFiles = compilationContext.Options.AdditionalFiles;
				var rule = new Rule(compilation, symbols, additionalFiles,
					tree => compilationContext.TryGetValue(tree, csharpFiles, out var writes) ? writes : [],
					text => compilationContext.TryGetValue(text, xamlFiles, out var file) ? file : null);
				compilationContext.RegisterOperationAction(rule.AnalyzeInvocation, OperationKind.Invocation);
			}
		});
	}

	/// <summary>The rule for one compilation, which reads the project's resources once, and only when a call needs them.</summary>
	internal sealed class Rule(CSharpCompilation compilation, MarkupSymbols symbols, ImmutableArray<AdditionalText> additionalFiles, Func<SyntaxTree, ImmutableArray<ResourceWrite>> readCSharp, Func<SourceText, XamlResourceFile?> readXaml)
	{
		readonly INamedTypeSymbol? bindableObjectExtensions = compilation.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.BindableObjectExtensions");
		readonly INamedTypeSymbol? markupValues = compilation.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.MarkupValues");
		readonly INamedTypeSymbol? visualElement = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.VisualElement");
		readonly INamedTypeSymbol? span = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.Span");
		readonly INamedTypeSymbol? mauiStyle = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.Style");

		readonly Lazy<bool> declaresApplication = new(() => HasApplication(compilation, symbols));

		ResourceDefinitions? resourceDefinitions;
		bool areDefinitionsRead;
		object? definitionsLock;
		ResourceConversion? resourceConversion;

		ResourceConversion Conversion => LazyInitializer.EnsureInitialized(ref resourceConversion, () => new ResourceConversion(compilation, symbols))!;

		public void AnalyzeInvocation(OperationAnalysisContext context)
		{
			var invocation = (IInvocationOperation)context.Operation;

			if (!IsStaticResourceCall(invocation.TargetMethod)
				|| FindArgument(invocation, "key") is not IArgumentOperation { Value.ConstantValue: { HasValue: true, Value: string key } } keyArgument)
			{
				return;
			}

			// The lock makes a build read once. A canceled run throws, so that an incomplete result isn't kept
			var definitions = LazyInitializer.EnsureInitialized(ref resourceDefinitions, ref areDefinitionsRead, ref definitionsLock, () => ResourceDefinitions.Read(compilation, symbols, additionalFiles, readCSharp, readXaml, context.CancellationToken))!;
			var found = definitions.Find(key, context.CancellationToken);

			// Not modelled, because both need two types under one key: a library's merged dictionary, and a write with a key that isn't constant
			// An element's resources are read only through that element, so one definition has to be app-wide.
			// The search for the app class costs the most, so it comes last
			if (!found.Any(static definition => definition.IsAppWide)
				|| GetTarget(invocation) is not Target target
				|| found.Any(definition => definition.Type is null || CanUse(definition.Type, target))
				|| !declaresApplication.Value)
			{
				return;
			}

			context.ReportDiagnostic(CreateDiagnostic(invocation, keyArgument, key, target, found, definitions, context.CancellationToken));
		}

		bool IsStaticResourceCall(IMethodSymbol method)
			=> string.Equals(method.Name, methodName, StringComparison.Ordinal)
				&& method.ContainingType is INamedTypeSymbol type
				&& (SymbolEqualityComparer.Default.Equals(type, bindableObjectExtensions)
					|| SymbolEqualityComparer.Default.Equals(type, markupValues)
					|| symbols.IsMarkupStyle(type));

		static IArgumentOperation? FindArgument(IInvocationOperation invocation, string parameterName)
			=> invocation.Arguments.FirstOrDefault(argument => string.Equals(argument.Parameter?.Name, parameterName, StringComparison.Ordinal));

		static bool HasApplication(Compilation compilation, MarkupSymbols symbols)
		{
			var application = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.Application");
			return ContainsApplication(compilation.Assembly.GlobalNamespace);

			// Type members only: listing every member of every type costs far more
			bool ContainsApplication(INamespaceSymbol container)
				=> container.GetTypeMembers().Any(IsOrContainsApplication) || container.GetNamespaceMembers().Any(ContainsApplication);

			bool IsOrContainsApplication(INamedTypeSymbol type)
				=> symbols.DerivesFrom(type.BaseType, application) || type.GetTypeMembers().Any(IsOrContainsApplication);
		}

		/// <returns>Null when the type that the call needs can't be known.</returns>
		Target? GetTarget(IInvocationOperation invocation)
		{
			var method = invocation.TargetMethod;

			if (SymbolEqualityComparer.Default.Equals(method.ContainingType, markupValues))
			{
				return method.TypeArguments is [ITypeSymbol requestedType] ? new Target(requestedType, Property: null) : null;
			}

			return FindArgument(invocation, "property")?.Value is IFieldReferenceOperation { Field: { IsStatic: true } field }
				&& field.Name.EndsWith("Property", StringComparison.Ordinal)
				&& FindPropertyType(field.ContainingType, field.Name.Substring(0, field.Name.Length - "Property".Length)) is ITypeSymbol propertyType
					? new Target(propertyType, field.Name.Substring(0, field.Name.Length - "Property".Length))
					: null;
		}

		// An attached property has no C# property, but a static method that reads it, which wins over an inherited property of the same name
		internal static ITypeSymbol? FindPropertyType(INamedTypeSymbol declaringType, string name)
		{
			for (var type = declaringType; type is not null; type = type.BaseType)
			{
				if (type.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault(static property => !property.IsStatic && !property.IsIndexer) is IPropertySymbol property)
				{
					return property.Type;
				}

				if (type.GetMembers("Get" + name).OfType<IMethodSymbol>().FirstOrDefault(static method => method is { IsStatic: true, ReturnsVoid: false, Parameters.Length: 1 }) is IMethodSymbol getter)
				{
					return getter.ReturnType;
				}
			}

			return null;
		}

		bool CanUse(ITypeSymbol resourceType, Target target)
			=> target.Property is null ? Conversion.CanRead(resourceType, target.Type) : Conversion.CanSetProperty(resourceType, target.Type);

		Diagnostic CreateDiagnostic(IInvocationOperation invocation, IArgumentOperation keyArgument, string key, Target target, ImmutableArray<ResourceDefinition> found, ResourceDefinitions definitions, CancellationToken cancellationToken)
		{
			var resourceType = found[0].Type!;
			var (resourceTypeName, targetTypeName) = MarkupSymbols.GetDistinctDisplayNames(resourceType, target.Type);
			var advice = target.Property is null
				? string.Format(CultureInfo.InvariantCulture, Resources.StaticResourceTypeAdviceThrows, targetTypeName)
				: string.Format(CultureInfo.InvariantCulture, Resources.StaticResourceTypeAdviceIgnored, target.Property);

			return Diagnostic.Create(rule, keyArgument.Value.Syntax.GetLocation(), GetFixProperties(invocation, key, target, found, definitions, cancellationToken), key, resourceTypeName, targetTypeName, advice);
		}

		ImmutableDictionary<string, string?> GetFixProperties(IInvocationOperation invocation, string key, Target target, ImmutableArray<ResourceDefinition> found, ResourceDefinitions definitions, CancellationToken cancellationToken)
		{
			var properties = ImmutableDictionary.CreateBuilder<string, string?>(StringComparer.Ordinal);

			if (invocation.SemanticModel is not SemanticModel semanticModel)
			{
				return properties.ToImmutable();
			}

			var position = invocation.Syntax.SpanStart;
			var readTypes = found.Select(definition => Conversion.Unwrap(definition.Type!)).Distinct(SymbolEqualityComparer.Default).ToList();

			// A fix that depends on the resource's type needs one type, whichever definition the app finds
			if (readTypes is [ITypeSymbol readType] && semanticModel.IsAccessible(position, readType))
			{
				var targetType = ResourceConversion.RemoveNullable(target.Type);
				var conversion = compilation.ClassifyConversion(readType, targetType);

				// Reading a number as its own type can change a result, such as a division of two integers
				if (target.Property is null && conversion is { IsImplicit: true, IsIdentity: false, IsNumeric: false })
				{
					properties.Add(ReadAsTypeProperty, GetName(readType));
				}

				// The element version of the cast reads the app's resources only, not the element's own
				if (conversion is { IsNumeric: true, IsIdentity: false }
					&& (target.Property is null || symbols.IsMarkupStyle(invocation.TargetMethod.ContainingType) || found.All(static definition => definition.IsAppWide)))
				{
					properties.Add(CastTypeProperty, GetName(targetType));
					properties.Add(ResourceTypeProperty, GetName(readType));

					// StaticResource<T> only needs the cast around it. A call that sets a property becomes another method
					if (target.Property is not null)
					{
						properties.Add(ValuesCallProperty, GetValuesCall(semanticModel, position, GetName(readType)));
						properties.Add(SetterNameProperty, symbols.IsMarkupStyle(invocation.TargetMethod.ContainingType) ? "Add" : "Set");
					}
				}

				if (SymbolEqualityComparer.Default.Equals(readType, mauiStyle) && GetStyledType(invocation) is INamedTypeSymbol styledType)
				{
					properties.Add(StyledTypeProperty, GetName(styledType));
				}
			}

			var similarKeys = FindSimilarKeys(key, target, definitions, cancellationToken);
			for (var i = 0; i < similarKeys.Count; i++)
			{
				properties.Add(SimilarKeyProperty + i.ToString(CultureInfo.InvariantCulture), similarKeys[i]);
			}

			return properties.ToImmutable();

			string GetName(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.None).ToMinimalDisplayString(semanticModel, position);
		}

		// The short name works only with `using static`, and can mean another method
		string GetValuesCall(SemanticModel semanticModel, int position, string typeName)
		{
			string[] calls = [methodName, $"MarkupValues.{methodName}"];

			return calls.FirstOrDefault(call => semanticModel.GetSpeculativeSymbolInfo(position, SyntaxFactory.ParseExpression($"{call}<{typeName}>(\"\")"), SpeculativeBindingOption.BindAsExpression).Symbol is IMethodSymbol method
					&& SymbolEqualityComparer.Default.Equals(method.ContainingType, markupValues))
				?? $"global::CommunityToolkit.Maui.Markup.MarkupValues.{methodName}";
		}

		/// <summary>The class whose StyleProperty styles the element of this call.</summary>
		INamedTypeSymbol? GetStyledType(IInvocationOperation invocation)
		{
			if (!SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, bindableObjectExtensions))
			{
				return null;
			}

			var receiver = FindArgument(invocation, "bindable")?.Value;
			var type = receiver is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand.Type : receiver?.Type;

			while (type is ITypeParameterSymbol typeParameter)
			{
				type = typeParameter.ConstraintTypes.FirstOrDefault(static constraint => constraint.TypeKind is TypeKind.Class or TypeKind.TypeParameter);
			}

			return symbols.DerivesFrom(type, visualElement) ? visualElement
				: symbols.DerivesFrom(type, span) ? span
				: null;
		}

		List<string> FindSimilarKeys(string key, Target target, ResourceDefinitions definitions, CancellationToken cancellationToken)
			=> definitions.Keys
				.Where(other => !string.Equals(other, key, StringComparison.Ordinal))
				.Select(other => (Key: other, Contains: ContainsIgnoringCase(other, key) || ContainsIgnoringCase(key, other), CommonPrefix: GetCommonPrefixLength(other, key)))
				.Where(static other => other.Key.Length > 0 && (other.Contains || other.CommonPrefix >= minimumCommonPrefix))
				.OrderByDescending(static other => other.Contains)
				.ThenByDescending(static other => other.CommonPrefix)
				.ThenBy(static other => other.Key.Length)
				.ThenBy(static other => other.Key, StringComparer.Ordinal)
				.Where(other => definitions.Find(other.Key, cancellationToken) is var found
					&& found.Any(static definition => definition.IsAppWide)
					&& found.All(definition => definition.Type is not null && CanUse(definition.Type, target) && !IsParsed(definition.Type, target)))
				.Select(static other => other.Key)
				.Take(maximumSimilarKeys)
				.ToList();

		// Whether .NET MAUI can parse a text, such as "Welcome" for a Color, isn't known until the app runs
		bool IsParsed(ITypeSymbol resourceType, Target target)
			=> Conversion.Unwrap(resourceType) is { SpecialType: SpecialType.System_String } text && !compilation.ClassifyConversion(text, target.Type).IsImplicit;

		static bool ContainsIgnoringCase(string text, string part)
			=> part.Length > 0 && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;

		static int GetCommonPrefixLength(string first, string second)
		{
			var length = 0;
			while (length < first.Length && length < second.Length && char.ToUpperInvariant(first[length]) == char.ToUpperInvariant(second[length]))
			{
				length++;
			}

			return length;
		}

		/// <summary>What the call needs: <c>T</c>, or the type of the property that it sets.</summary>
		sealed record Target(ITypeSymbol Type, string? Property);
	}
}
