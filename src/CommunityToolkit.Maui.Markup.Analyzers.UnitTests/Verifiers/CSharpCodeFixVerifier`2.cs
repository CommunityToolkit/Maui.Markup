using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

public static partial class CSharpCodeFixVerifier<TAnalyzer, TCodeFix>
	where TAnalyzer : DiagnosticAnalyzer, new()
	where TCodeFix : CodeFixProvider, new()
{
	/// <summary>The rule the analyzer reports while the developer types: its first descriptor. The testing library's own <c>Diagnostic()</c> accepts only an analyzer with a single descriptor.</summary>
	public static DiagnosticResult Diagnostic() => new(new TAnalyzer().SupportedDiagnostics[0]);

	public static async Task VerifyAnalyzerAsync(string source, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static async Task VerifyAnalyzerAsync(string source, string additionalSource, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source
		};

		test.TestState.Sources.Add(additionalSource);
		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static async Task VerifyAnalyzerWithEditorConfigAsync(string source, string additionalSource, string editorConfig, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source
		};

		test.TestState.Sources.Add(additionalSource);
		test.TestState.AnalyzerConfigFiles.Add(("/.editorconfig", editorConfig));
		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies the analyzer on a project that references a compiled assembly, as an app references a package.</summary>
	public static async Task VerifyAnalyzerWithReferencedAssemblyAsync(string source, string referencedAssemblySource, string assemblyName = "Package", params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await VerifyWithReferencedAssemblyAsync(test, referencedAssemblySource, assemblyName);
	}

	/// <summary>Verifies the analyzer on a project that has two source files and references a compiled assembly.</summary>
	public static async Task VerifyAnalyzerWithSecondFileAndReferencedAssemblyAsync(string source, string secondFileSource, string referencedAssemblySource)
	{
		var test = new Test
		{
			TestCode = source
		};

		test.TestState.Sources.Add(secondFileSource);
		await VerifyWithReferencedAssemblyAsync(test, referencedAssemblySource);
	}

	static async Task VerifyWithReferencedAssemblyAsync(Test test, string referencedAssemblySource, string assemblyName = "Package")
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;

		var referenceAssemblies = await test.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, cancellationToken);
		var package = CSharpCompilation.Create(
			assemblyName,
			[CSharpSyntaxTree.ParseText(referencedAssemblySource, cancellationToken: cancellationToken)],
			[.. referenceAssemblies, .. test.TestState.AdditionalReferences],
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		using var packageStream = new MemoryStream();
		var emitResult = package.Emit(packageStream, cancellationToken: cancellationToken);
		Assert.That(emitResult.Success, Is.True, string.Join(Environment.NewLine, emitResult.Diagnostics));

		test.TestState.AdditionalReferences.Add(MetadataReference.CreateFromImage(packageStream.ToArray()));
		await test.RunAsync(cancellationToken);
	}

	/// <summary>Verifies the analyzer on a project that references another one of its solution, as the editor shows it: by its source, not as an assembly.</summary>
	public static async Task VerifyAnalyzerWithReferencedProjectAsync(string source, string referencedSource, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source
		};

		var referencedProject = test.TestState.AdditionalProjects["SharedPages"];
		referencedProject.Sources.Add(referencedSource);
		referencedProject.AdditionalReferences.AddRange(test.TestState.AdditionalReferences);
		test.TestState.AdditionalProjectReferences.Add("SharedPages");
		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies the analyzer on the source and on what the source generator adds to it.</summary>
	public static async Task VerifyAnalyzerWithGeneratorAsync(string source, Type sourceGenerator, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source,
			SourceGenerators = [sourceGenerator],
			TestBehaviors = TestBehaviors.SkipGeneratedSourcesCheck
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static async Task VerifyCodeFixAsync(string source, DiagnosticResult expected, string fixedSource)
		=> await VerifyCodeFixAsync(source, [expected], fixedSource);

	public static async Task VerifyCodeFixAsync(string source, DiagnosticResult[] expected, string fixedSource)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static async Task VerifyCodeFixAsync(string source, DiagnosticResult expected, string fixedSource, string codeActionEquivalenceKey)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CodeActionEquivalenceKey = codeActionEquivalenceKey
		};

		test.ExpectedDiagnostics.Add(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static async Task VerifyCodeFixAsync(string source, DiagnosticResult[] expected, string fixedSource, string codeActionEquivalenceKey)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CodeActionEquivalenceKey = codeActionEquivalenceKey
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static async Task VerifyCodeFixTitleAsync(string source, DiagnosticResult expected, string fixedSource, string codeActionEquivalenceKey, string title)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CodeActionEquivalenceKey = codeActionEquivalenceKey,
			CodeActionVerifier = (codeAction, _) => Assert.That(codeAction.Title, Is.EqualTo(title))
		};

		test.ExpectedDiagnostics.Add(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies the title and the change of the fix at this place in the editor's menu.</summary>
	public static async Task VerifyCodeFixAtIndexAsync(string source, DiagnosticResult expected, string fixedSource, int codeActionIndex, string title)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CodeActionIndex = codeActionIndex,
			CodeActionVerifier = (codeAction, _) => Assert.That(codeAction.Title, Is.EqualTo(title))
		};

		test.ExpectedDiagnostics.Add(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static async Task VerifyCodeFixAsync(string source, string otherSource, DiagnosticResult expected, string fixedSource)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource
		};

		test.TestState.Sources.Add(otherSource);
		test.FixedState.Sources.Add(otherSource);
		test.ExpectedDiagnostics.Add(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies fixes for a warning the compiler itself reports, in one file or in several.</summary>
	public static async Task VerifyCompilerWarningCodeFixAsync(string[] sources, IReadOnlyList<DiagnosticResult> expected, string[] fixedSources, IReadOnlyList<DiagnosticResult>? remaining = null, bool treatsWarningsAsErrors = false)
	{
		var test = new Test
		{
			CompilerDiagnostics = CompilerDiagnostics.Warnings
		};

		foreach (var source in sources)
		{
			test.TestState.Sources.Add(source);
		}

		foreach (var fixedSource in fixedSources)
		{
			test.FixedState.Sources.Add(fixedSource);
		}

		if (treatsWarningsAsErrors)
		{
			test.SolutionTransforms.Add(static (solution, projectId) => solution.GetProject(projectId)?.CompilationOptions is CompilationOptions compilationOptions
				? solution.WithProjectCompilationOptions(projectId, compilationOptions.WithGeneralDiagnosticOption(ReportDiagnostic.Error))
				: throw new ArgumentException("Invalid ProjectId"));
		}

		test.ExpectedDiagnostics.AddRange(expected);
		test.FixedState.ExpectedDiagnostics.AddRange(remaining ?? []);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies fixes for diagnostics that are reported when the compilation ends. An unchanged source verifies that no fix is offered.</summary>
	public static async Task VerifyCompilationEndCodeFixAsync(string source, string otherSource, IReadOnlyList<DiagnosticResult> expected, string fixedSource)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource,

			// The testing library otherwise rejects a fix for a diagnostic that one file alone can't produce, because an editor offers it only once the whole project is analyzed.
			CodeFixTestBehaviors = CodeFixTestBehaviors.SkipLocalDiagnosticCheck
		};

		test.TestState.Sources.Add(otherSource);
		test.FixedState.Sources.Add(otherSource);
		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies that the code fix with this equivalence key is not offered, while other fixes may be.</summary>
	public static async Task VerifyNoCodeFixAsync(string source, string codeActionEquivalenceKey, DiagnosticResult expected)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = source,
			CodeActionEquivalenceKey = codeActionEquivalenceKey
		};

		test.ExpectedDiagnostics.Add(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies that the code fix offers no change, for example because the changed binding would not compile.</summary>
	public static async Task VerifyNoCodeFixAsync(string source, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = source
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}