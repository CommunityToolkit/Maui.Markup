using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.ShellCallAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.ShellCallCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class ShellCallSources
{
	/// <summary>The symbols of the projects that an app's code is compiled in: a <c>net11.0</c> library, and one for each platform.</summary>
	public static readonly string?[] PlatformSymbols = [null, "ANDROID", "IOS", "MACCATALYST", "WINDOWS"];

	public static string CreateShell(string code, string members = "") => $$"""
		#nullable enable
		using System;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		class HomePage : ContentPage;
		class DetailPage : ContentPage;
		class AppNavigationPage : NavigationPage;

		class AppShell : Shell
		{
			static readonly bool isAdmin = DateTime.Now.Ticks > 0;
			static readonly bool isApple = OperatingSystem.IsIOS();
			readonly SearchHandler search = new();
			readonly FlyoutItem startItem = new();

			static System.Threading.Tasks.Task<double> GetWidth() => System.Threading.Tasks.Task.FromResult(300d);

			public AppShell(Page unknownPage, Element unknownElement, BaseShellItem unknownItem)
			{
				{{code.ReplaceLineEndings("\n").Replace("\n", "\n\t\t", StringComparison.Ordinal)}}
			}
			{{members}}
		}
		""".ReplaceLineEndings("\n");

	public static DiagnosticResult Ignored(string method, string type, string platforms, string advice, int location = 0)
		=> new DiagnosticResult(ShellCallAnalyzer.IgnoredDiagnosticId, Microsoft.CodeAnalysis.DiagnosticSeverity.Warning).WithLocation(location).WithMessage($"'{method}' on '{type}' is ignored on {platforms}. Set it on {advice}.");

	public static DiagnosticResult Crash(string message, int location = 0)
		=> new DiagnosticResult(ShellCallAnalyzer.CrashDiagnosticId, Microsoft.CodeAnalysis.DiagnosticSeverity.Error).WithLocation(location).WithMessage(message);

	public static async Task VerifyAsync(string source, string? platformSymbol, params DiagnosticResult[] expected)
	{
		var test = new Test
		{
			TestCode = source,
			PlatformSymbol = platformSymbol
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Verifies one fix, also with Fix All, and that nothing is reported after it.</summary>
	/// <param name="equivalenceKey">The kind of fix. With an unchanged <paramref name="fixedSource"/>, it verifies that this fix isn't offered.</param>
	public static async Task VerifyFixAsync(string source, string fixedSource, string equivalenceKey, string? platformSymbol, params DiagnosticResult[] expected)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CodeActionEquivalenceKey = equivalenceKey,
			// MCTM019 and MCTM020 have two messages each
			MarkupOptions = MarkupOptions.UseFirstDescriptor,
			PlatformSymbol = platformSymbol
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}