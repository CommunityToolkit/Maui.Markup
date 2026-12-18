using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

public static partial class CSharpCodeFixVerifier<TAnalyzer, TCodeFix>
	where TAnalyzer : DiagnosticAnalyzer, new()
	where TCodeFix : CodeFixProvider, new()
{
	/// <inheritdoc cref="CodeFixVerifier{TAnalyzer, TCodeFix, TTest, TVerifier}.Diagnostic()"/>
	public static DiagnosticResult Diagnostic()
		=> CSharpCodeFixVerifier<TAnalyzer, TCodeFix, DefaultVerifier>.Diagnostic();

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
