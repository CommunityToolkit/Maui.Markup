using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
namespace CommunityToolkit.Maui.Markup.SourceGenerators;

[Generator(LanguageNames.CSharp)]
class TextAlignmentExtensionsGenerator : IIncrementalGenerator
{
	const string iTextAlignmentInterface = "Microsoft.Maui.ITextAlignment";
	const string mauiControlsNamespace = "Microsoft.Maui.Controls";

	static readonly SymbolDisplayFormat constrainedTypeNameFormat = SymbolDisplayFormat.FullyQualifiedFormat
		.WithGenericsOptions(SymbolDisplayGenericsOptions.IncludeTypeParameters | SymbolDisplayGenericsOptions.IncludeTypeConstraints)
		.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var appControls = context.SyntaxProvider.CreateSyntaxProvider(
				static (syntaxNode, _) => syntaxNode is ClassDeclarationSyntax { BaseList: not null },
				CreateModel)
			.Where(static control => control is not null)
			.Collect()
			.SelectMany(static (controls, _) => GiveEachControlItsOwnName(controls))
			.WithTrackingName("AppControls");

		context.RegisterSourceOutput(appControls, static (output, control) =>
			output.AddSource($"{control.Name}TextAlignmentExtensions.g.cs", SourceText.From(TextAlignmentEmitter.EmitAppMethods(control), Encoding.UTF8)));

		var appControlNames = appControls.Select(static (control, _) => control.Name).Collect();

		// Every other app would compile a few hundred lines that nothing calls
		var doesCodeNameAForwarderClass = context.SyntaxProvider.CreateSyntaxProvider(
				static (syntaxNode, _) => IsForwarderClassReference(syntaxNode),
				static (_, _) => true)
			.Collect()
			.Select(static (references, _) => !references.IsEmpty);

		// An app class of the same name gets a TextAlignmentExtensions_<Name> class of its own, and MAUI may remove a type
		var forwardedTypeNames = context.CompilationProvider
			.Select(static (compilation, _) => TextAlignmentEmitter.TypeNamesOfNineDotZero
				.Where(name => compilation.GetTypeByMetadataName($"{mauiControlsNamespace}.{name}") is not null)
				.ToImmutableArray())
			.Combine(appControlNames)
			.Combine(doesCodeNameAForwarderClass)
			.Select(static (pair, _) => pair.Right
				? pair.Left.Left.Except(pair.Left.Right, StringComparer.Ordinal).ToImmutableArray().AsEquatableArray()
				: ImmutableArray<string>.Empty.AsEquatableArray())
			.WithTrackingName("Forwarders");

		context.RegisterSourceOutput(forwardedTypeNames, static (output, typeNames) =>
		{
			if (!typeNames.IsEmpty)
			{
				var source = TextAlignmentEmitter.EmitForwarders(typeNames, MarkupDiagnosticIds.TextAlignmentForwarder);
				output.AddSource("TextAlignmentForwarders.g.cs", SourceText.From(source, Encoding.UTF8));
			}
		});
	}

	static bool IsForwarderClassReference(SyntaxNode syntaxNode) => syntaxNode switch
	{
		IdentifierNameSyntax identifierName => TextAlignmentEmitter.IsForwarderClassName(identifierName.Identifier.ValueText),
		// Syntax providers don't visit doc comments, where a cref to a missing class is a new warning
		MemberDeclarationSyntax { HasLeadingTrivia: true } member => DoesDocumentationReferenceAForwarderClass(member),
		_ => false
	};

	static bool DoesDocumentationReferenceAForwarderClass(MemberDeclarationSyntax member)
	{
		foreach (var trivia in member.GetLeadingTrivia())
		{
			if (trivia.GetStructure() is DocumentationCommentTriviaSyntax documentation
				&& documentation.DescendantNodes().OfType<IdentifierNameSyntax>().Any(static identifierName => TextAlignmentEmitter.IsForwarderClassName(identifierName.Identifier.ValueText)))
			{
				return true;
			}
		}

		return false;
	}

	static bool ShouldGenerateTextAlignmentExtension(INamedTypeSymbol classSymbol, INamedTypeSymbol iTextAlignmentInterfaceSymbol)
	{
		return ImplementsInterfaceIgnoringBaseType(classSymbol, iTextAlignmentInterfaceSymbol)
				&& DoesNotImplementInterface(classSymbol.BaseType, iTextAlignmentInterfaceSymbol);

		static bool ImplementsInterfaceIgnoringBaseType(INamedTypeSymbol classSymbol, INamedTypeSymbol iTextAlignmentInterfaceSymbol)
			=> classSymbol.Interfaces.Any(i => i.Equals(iTextAlignmentInterfaceSymbol, SymbolEqualityComparer.Default) || i.AllInterfaces.Contains(iTextAlignmentInterfaceSymbol, SymbolEqualityComparer.Default));

		static bool DoesNotImplementInterface(INamedTypeSymbol? classSymbol, INamedTypeSymbol iTextAlignmentInterfaceSymbol)
			=> classSymbol is null || !classSymbol.AllInterfaces.Any(i => i.Equals(iTextAlignmentInterfaceSymbol, SymbolEqualityComparer.Default));
	}

	static AppTextAlignmentModel? CreateModel(GeneratorSyntaxContext context, CancellationToken token)
	{
		var compilation = context.SemanticModel.Compilation;
		var textAlignmentInterface = compilation.GetTypeByMetadataName(iTextAlignmentInterface) ?? throw new Exception("There's no .NET MAUI referenced in the project.");

		if (context.SemanticModel.GetDeclaredSymbol(context.Node, token) is not INamedTypeSymbol control
			|| !ShouldGenerateTextAlignmentExtension(control, textAlignmentInterface)
			|| !CanBeExtended(control, compilation))
		{
			return null;
		}

		var canSetHorizontal = CanSetAlignment(control, "HorizontalTextAlignment", textAlignmentInterface, compilation);
		var canSetVertical = CanSetAlignment(control, "VerticalTextAlignment", textAlignmentInterface, compilation);
		if (!canSetHorizontal && !canSetVertical)
		{
			return null;
		}

		var typeName = MarkupPropertyRules.GetTypeName(control);
		var isPublic = IsPublic(control) && control.ContainingNamespace.ToDisplayString() is not mauiControlsNamespace;

		return new(
			control.Name,
			AppControlAnalyzer.GetIdentifier(control),
			isPublic ? "public" : "internal",
			typeName,
			control.IsSealed,
			control.TypeParameters.Select(static typeParameter => typeParameter.Name).ToImmutableArray(),
			// Roslyn prints constraints only after the name of their type
			control.ToDisplayString(constrainedTypeNameFormat).Substring(typeName.Length),
			canSetHorizontal,
			canSetVertical);
	}

	// Generated code can't name a private, protected or file-local class. One nested in a generic class would need that class's type parameters and constraints too, so it is left out as well.
	static bool CanBeExtended(INamedTypeSymbol control, Compilation compilation) =>
		!control.IsFileLocal
		&& compilation.IsSymbolAccessibleWithin(control, compilation.Assembly)
		&& (control.ContainingType is null || AppControlAnalyzer.CanBeNamed(control.ContainingType, compilation))
		&& !MarkupPropertyRules.IsUnusableType(control);

	static bool IsPublic(INamedTypeSymbol type) => type.DeclaredAccessibility is Accessibility.Public && (type.ContainingType is null || IsPublic(type.ContainingType));

	// ITextAlignment has only getters, so a control can leave out the setter or implement the interface explicitly
	static bool CanSetAlignment(INamedTypeSymbol control, string propertyName, INamedTypeSymbol textAlignmentInterface, Compilation compilation)
	{
		var alignment = (IPropertySymbol)textAlignmentInterface.GetMembers(propertyName)[0];

		for (var type = control; type is not null; type = type.BaseType)
		{
			// An override can leave out the setter that it inherits
			if (type.GetMembers(propertyName).FirstOrDefault(member => !member.IsOverride && compilation.IsSymbolAccessibleWithin(member, compilation.Assembly)) is ISymbol member)
			{
				return member is IPropertySymbol { SetMethod: IMethodSymbol { IsInitOnly: false } setMethod } property
					&& compilation.IsSymbolAccessibleWithin(setMethod, compilation.Assembly)
					&& compilation.HasImplicitConversion(alignment.Type, property.Type)
					&& !MarkupPropertyRules.IsObsoleteError(property);
			}
		}

		// Without any implementation, another generator writes the property, for example from an [AutoBindable] field
		return control.FindImplementationForInterfaceMember(alignment) is null;
	}

	static IEnumerable<AppTextAlignmentModel> GiveEachControlItsOwnName(ImmutableArray<AppTextAlignmentModel?> controls) => controls
		.OfType<AppTextAlignmentModel>()
		// Each declaration of a partial class gives the same model
		.Distinct()
		// File names that differ only by case would stop the generator
		.GroupBy(static control => control.Name, StringComparer.OrdinalIgnoreCase)
		.SelectMany(static namesakes => namesakes.Count() is 1 ? namesakes : namesakes.Select(static control => control with { Name = control.FullIdentifier }));
}