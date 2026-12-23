using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

static class GeneratorTestHost
{
	public static CSharpParseOptions ParseOptions { get; } = new(LanguageVersion.Preview);

	// Everything this test project references, which includes MAUI, CommunityToolkit.Maui and Markup
	public static ImmutableArray<MetadataReference> References { get; } =
	[
		.. ((string)(AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? throw new InvalidOperationException("The runtime lists no assemblies")))
			.Split(Path.PathSeparator)
			.Where(static path => Path.GetFileNameWithoutExtension(path) != typeof(GeneratorTestHost).Assembly.GetName().Name)
			.Select(static path => MetadataReference.CreateFromFile(path))
	];

	public static SyntaxTree Parse(string source, string path, CSharpParseOptions? parseOptions = null) => CSharpSyntaxTree.ParseText(source, parseOptions ?? ParseOptions, path);

	public static CSharpCompilation CreateCompilation(string assemblyName, IEnumerable<SyntaxTree> syntaxTrees, IEnumerable<MetadataReference>? additionalReferences = null) =>
		CSharpCompilation.Create(
			assemblyName,
			syntaxTrees,
			[.. References, .. additionalReferences ?? []],
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

	// Every generator that ships in the package, as an app runs them
	public static IReadOnlyList<ISourceGenerator> CreatePackedGenerators() =>
	[
		.. typeof(TextAlignmentExtensionsGenerator).Assembly.GetTypes()
			.Where(static type => type.IsDefined(typeof(GeneratorAttribute), false))
			.OrderBy(static type => type.FullName, StringComparer.Ordinal)
			.Select(static type => ((IIncrementalGenerator)Activator.CreateInstance(type, nonPublic: true)!).AsSourceGenerator())
	];

	public static GeneratorDriver CreateDriver(CSharpParseOptions? parseOptions = null, IEnumerable<ISourceGenerator>? otherGenerators = null) =>
		CSharpGeneratorDriver.Create(
			[.. CreatePackedGenerators(), .. otherGenerators ?? []],
			parseOptions: parseOptions ?? ParseOptions,
			driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

	public static (Compilation Output, GeneratorDriverRunResult Result) Run(Compilation compilation, CSharpParseOptions? parseOptions = null, IEnumerable<ISourceGenerator>? otherGenerators = null)
	{
		var driver = CreateDriver(parseOptions, otherGenerators).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
		return (output, driver.GetRunResult());
	}
}