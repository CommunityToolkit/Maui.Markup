using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>The app that references a class library can register a default property that the library's build never sees.</summary>
[TestFixture]
public class TypedBindingWriteBackLibraryTests
{
	const string source =
		"""
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		public class Model
		{
			public string Name { get; set; } = "";
		}

		public static class Program
		{
			public static void Main()
			{
				new Grid().Bind(static (Model m) => m.Name);
				new SearchBar().BindTwoWay(static (Model m) => m.Name);
			}
		}
		""";

	const string noDefaultProperty = "Grid has no default property, so this Bind call throws at run time";
	const string commandDefaultProperty = "SearchBar's default property is SearchCommand, which BindTwoWay can't bind to 'Name', so the call throws at run time";

	[TestCase("en-US")]
	[TestCase("tr-TR")]
	public async Task DefaultPropertyProblem_InAnApp_IsAnError(string culture)
	{
		// Arrange
		using var scope = new CultureScope(culture);

		// Act
		var diagnostics = await Analyze(OutputKind.ConsoleApplication);

		// Assert
		Assert.That(diagnostics.Select(static diagnostic => (diagnostic.Id, diagnostic.Severity, Message: GetMessage(diagnostic))), Is.EquivalentTo(new[]
		{
			("MCTM008", DiagnosticSeverity.Error, $"{noDefaultProperty}. Name the property to bind."),
			("MCTM008", DiagnosticSeverity.Error, $"{commandDefaultProperty}. Name the property, such as SearchBar.TextProperty.")
		}));
	}

	[TestCase("en-US")]
	[TestCase("tr-TR")]
	public async Task DefaultPropertyProblem_InAClassLibrary_IsAWarningThatNamesTheApp(string culture)
	{
		// Arrange
		using var scope = new CultureScope(culture);

		// Act
		var diagnostics = await Analyze(OutputKind.DynamicallyLinkedLibrary);

		// Assert
		Assert.That(diagnostics.Select(static diagnostic => (diagnostic.Id, diagnostic.Severity, Message: GetMessage(diagnostic))), Is.EquivalentTo(new[]
		{
			("MCTM008", DiagnosticSeverity.Warning, $"{noDefaultProperty} unless the app registers one. Name the property to bind."),
			("MCTM008", DiagnosticSeverity.Warning, $"{commandDefaultProperty} unless the app registers one. Name the property, such as SearchBar.TextProperty.")
		}));
	}

	[Test]
	public async Task DefaultPropertyProblem_InAClassLibraryThatTreatsWarningsAsErrors_IsAnError()
	{
		// Act
		var diagnostics = await Analyze(OutputKind.DynamicallyLinkedLibrary, static options => options.WithGeneralDiagnosticOption(ReportDiagnostic.Error));

		// Assert
		Assert.That(diagnostics.Select(static diagnostic => diagnostic.Severity), Is.EqualTo(new[] { DiagnosticSeverity.Error, DiagnosticSeverity.Error }));
	}

	[TestCase(ReportDiagnostic.Suppress, new DiagnosticSeverity[0])]
	[TestCase(ReportDiagnostic.Info, new[] { DiagnosticSeverity.Info, DiagnosticSeverity.Info })]
	[TestCase(ReportDiagnostic.Error, new[] { DiagnosticSeverity.Error, DiagnosticSeverity.Error })]
	public async Task DefaultPropertyProblem_InAClassLibraryWithAConfiguredSeverity_TakesIt(ReportDiagnostic severity, DiagnosticSeverity[] expected)
	{
		// Act
		var diagnostics = await Analyze(OutputKind.DynamicallyLinkedLibrary, options => options.WithSpecificDiagnosticOptions([new("MCTM008", severity)]));

		// Assert
		Assert.That(diagnostics.Select(static diagnostic => diagnostic.Severity), Is.EqualTo(expected));
	}

	static async Task<IReadOnlyList<Diagnostic>> Analyze(OutputKind outputKind, Func<CSharpCompilationOptions, CSharpCompilationOptions>? configure = null)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
			.Split(Path.PathSeparator)
			.Where(static path => !Path.GetFileName(path).StartsWith("CommunityToolkit.Maui.Markup.", StringComparison.Ordinal) || Path.GetFileName(path) is "CommunityToolkit.Maui.Markup.dll")
			.Select(static path => MetadataReference.CreateFromFile(path));
		var options = new CSharpCompilationOptions(outputKind);
		var compilation = CSharpCompilation.Create(
			"DefaultPropertyCases",
			[CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken)],
			references,
			configure?.Invoke(options) ?? options);

		return await compilation.WithAnalyzers([new TypedBindingWriteBackAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);
	}

	static string GetMessage(Diagnostic diagnostic) => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

	sealed class CultureScope : IDisposable
	{
		readonly System.Globalization.CultureInfo culture = Thread.CurrentThread.CurrentCulture;
		readonly System.Globalization.CultureInfo uiCulture = Thread.CurrentThread.CurrentUICulture;

		public CultureScope(string name) => Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new(name);

		public void Dispose()
		{
			Thread.CurrentThread.CurrentCulture = culture;
			Thread.CurrentThread.CurrentUICulture = uiCulture;
		}
	}
}
