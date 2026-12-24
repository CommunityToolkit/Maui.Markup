extern alias LibraryMode;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;
using MarkupLibraryGenerator = LibraryMode::CommunityToolkit.Maui.Markup.SourceGenerators.MarkupLibraryGenerator;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

sealed class InMemoryAdditionalText(string path, string text) : AdditionalText
{
	public override string Path => path;

	public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text, Encoding.UTF8);
}

// Compiles source the way Markup's own build does, with the library-mode generator
static class LibraryModeHost
{
	public const string EmptyDocumentation = "<doc><members></members></doc>";

	// Diagnose, so that a cref that doesn't resolve is reported, as in a build that writes the documentation file
	public static CSharpParseOptions ParseOptions { get; } = new(LanguageVersion.Preview, DocumentationMode.Diagnose);

	static readonly ImmutableArray<MetadataReference> references =
	[
		.. GeneratorTestHost.References.Where(static reference => Path.GetFileName(reference.Display) is not "CommunityToolkit.Maui.Markup.dll")
	];

	public static string Source(string declarations, string assemblyAttributes = "") =>
		$$"""
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Demo;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;
		{{assemblyAttributes}}

		namespace Demo
		{
		{{declarations}}
		}
		""";

	public static string Documentation(params (string Member, string Summary)[] members) =>
		$"<doc><members>{string.Concat(members.Select(static member => $"<member name=\"{member.Member}\"><summary>{member.Summary}</summary></member>"))}</members></doc>";

	public static CSharpCompilation Compile(string source) => CSharpCompilation.Create(
		"Library",
		[
			Parse("global using System; global using System.Collections.Generic; global using System.Linq; global using System.Threading.Tasks;", "GlobalUsings.cs"),
			.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "MarkupSources"), "*.cs")
				.Order(StringComparer.Ordinal)
				.Select(static path => Parse(File.ReadAllText(path), Path.GetFileName(path))),
			Parse(source, "Library.cs")
		],
		references,
		new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

	public static SyntaxTree Parse(string source, string path) => CSharpSyntaxTree.ParseText(source, ParseOptions, path);

	public static GeneratorDriver CreateDriver(string? documentation = EmptyDocumentation) => CSharpGeneratorDriver.Create(
		[new MarkupLibraryGenerator().AsSourceGenerator()],
		documentation is null ? [] : [new InMemoryAdditionalText("Microsoft.Maui.Controls.xml", documentation)],
		ParseOptions,
		driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

	public static (Compilation Output, GeneratorRunResult Result) Run(string source, string? documentation = EmptyDocumentation)
	{
		var driver = CreateDriver(documentation).RunGeneratorsAndUpdateCompilation(Compile(source), out var output, out _);

		var result = driver.GetRunResult().Results.Single();
		Assert.That(result.Exception, Is.Null);

		return (output, result);
	}

	/// <summary>Runs the generator on a Markup build against a Microsoft.Maui.Controls that has other types.</summary>
	public static (Compilation Output, GeneratorRunResult Result) RunOnFutureMaui(string mauiSource, string rows, string mauiMembers = "", string handWrittenSource = "")
	{
		var (compilation, driver) = CreateFutureMauiBuild(mauiSource, rows, mauiMembers, handWrittenSource);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

		return (output, driver.GetRunResult().Results.Single());
	}

	public static (CSharpCompilation Compilation, GeneratorDriver Driver) CreateFutureMauiBuild(string mauiSource, string rows, string mauiMembers = "", string handWrittenSource = "")
	{
		var compilation = Compile(Source("", rows).Replace("using Demo;", "", StringComparison.Ordinal));
		var otherReferences = compilation.References
			.Where(static reference => !Path.GetFileName(reference.Display)!.StartsWith("Microsoft.Maui.Controls", StringComparison.Ordinal)
				&& !Path.GetFileName(reference.Display)!.StartsWith("CommunityToolkit", StringComparison.Ordinal))
			.ToList();

		var futureMaui = CSharpCompilation.Create(
			"Microsoft.Maui.Controls",
			[Parse(mauiSource, "Maui.cs"), Parse($"namespace Microsoft.Maui.Controls {{ {mauiMembers} }}", "Members.cs")],
			otherReferences,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
		using var assembly = new MemoryStream();
		var emitResult = futureMaui.Emit(assembly);
		Assert.That(emitResult.Diagnostics.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		compilation = compilation.WithReferences([.. otherReferences, MetadataReference.CreateFromImage(assembly.ToArray())])
			.AddSyntaxTrees(Parse(handWrittenSource, "HandWritten.cs"));

		return (compilation, CreateDriver());
	}

	/// <summary>The generated files, each under a line with its name. Fails when the generator reports anything or a file has a warning.</summary>
	public static string Generate(string source, string documentation = EmptyDocumentation)
	{
		var (output, result) = Run(source, documentation);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning && IsGenerated(diagnostic, result)), Is.Empty);
		}

		return AppModeHost.Format(result.GeneratedSources.OrderBy(static generated => generated.HintName, StringComparer.Ordinal));
	}

	/// <summary>The diagnostics that compiling the source and <paramref name="calls"/> reports at the calls.</summary>
	public static IReadOnlyList<Diagnostic> CompileCalls(string source, params string[] calls)
	{
		var (output, _) = Run(source);
		var methods = string.Concat(calls.Select(static (call, i) => $"static void Call{i}() {{ {call}; }}\n"));
		var callTree = Parse($"using CommunityToolkit.Maui.Markup;\nusing Demo;\nusing Microsoft.Maui.Controls;\nstatic class Calls\n{{\n{methods}}}\n", "Calls.cs");

		return [.. output.AddSyntaxTrees(callTree).GetDiagnostics().Where(diagnostic => diagnostic.Location.SourceTree == callTree && diagnostic.Severity >= DiagnosticSeverity.Warning)];
	}

	public static void AssertCalls(string source, params string[] calls) => Assert.That(CompileCalls(source, calls), Is.Empty);

	static bool IsGenerated(Diagnostic diagnostic, GeneratorRunResult result) =>
		result.GeneratedSources.Any(generated => generated.SyntaxTree == diagnostic.Location.SourceTree);
}