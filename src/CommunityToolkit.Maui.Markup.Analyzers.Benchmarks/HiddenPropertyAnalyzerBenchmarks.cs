using BenchmarkDotNet.Attributes;
using CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

namespace CommunityToolkit.Maui.Markup.Analyzers.Benchmarks;

[MemoryDiagnoser]
public class HiddenPropertyAnalyzerBenchmarks
{
	readonly HiddenPropertyAnalyzerTests hiddenPropertyAnalyzerTests = new();

	[Benchmark]
	public Task HundredCallsOnMauiControl()
		=> hiddenPropertyAnalyzerTests.Call_HundredCallsOnOneControl_ReportsNothing("Label");

	[Benchmark]
	public Task HundredCallsOnAppControl()
		=> hiddenPropertyAnalyzerTests.Call_HundredCallsOnOneControl_ReportsNothing("CardTitle");
}