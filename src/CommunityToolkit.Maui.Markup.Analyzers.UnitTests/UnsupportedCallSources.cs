using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.UnsupportedCallAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.UnsupportedCallCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class UnsupportedCallSources
{
	public static string CreatePage(string code, string members = "") => $$"""
		#nullable enable
		using System;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		class ArrivalDatePicker : DatePicker;
		class WakeUpTimePicker : TimePicker;
		class RoomPicker : Picker;

		class BookingPage : ContentPage
		{
			const bool closed = false;
			const bool opened = true;
			static readonly bool isAdmin = DateTime.Now.Ticks > 0;
			readonly DatePicker datePicker = new();
			readonly TimePicker timePicker = new();
			readonly Picker picker = new();
			bool IsExpanded { get; set; }

			static System.Threading.Tasks.Task<bool> GetIsOpen() => System.Threading.Tasks.Task.FromResult(true);

			public BookingPage(bool shouldOpen)
			{
				{{code.ReplaceLineEndings("\n").Replace("\n", "\n\t\t", StringComparison.Ordinal)}}
			}
			{{members}}
		}
		""".ReplaceLineEndings("\n");

	public static DiagnosticResult DoesNothing(string value, string type, string advice = " Limit the call with !OperatingSystem.IsMacCatalyst().", int location = 0)
		=> new DiagnosticResult(UnsupportedCallAnalyzer.DiagnosticId, Microsoft.CodeAnalysis.DiagnosticSeverity.Warning).WithLocation(location).WithMessage($"'IsOpen({value})' on '{type}' does nothing on Mac Catalyst.{advice}");

	/// <summary>Verifies the reports of the build for one platform. A build that doesn't reach Mac Catalyst has none.</summary>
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

	/// <summary>Verifies the fix, also with Fix All, and that nothing is reported after it.</summary>
	public static async Task VerifyFixAsync(string source, string fixedSource, string? platformSymbol, params DiagnosticResult[] expected)
	{
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CodeActionEquivalenceKey = UnsupportedCallCodeFixProvider.LimitCallEquivalenceKey,
			PlatformSymbol = platformSymbol
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	/// <summary>Gets the code without the markup of the reported places.</summary>
	public static string RemoveMarkup(string code) => code.Replace("{|#0:", string.Empty, StringComparison.Ordinal).Replace("{|MCTM022:", string.Empty, StringComparison.Ordinal).Replace("|}", string.Empty, StringComparison.Ordinal);
}