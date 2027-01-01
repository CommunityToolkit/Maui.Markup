using BenchmarkDotNet.Attributes;
using CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

namespace CommunityToolkit.Maui.Markup.Analyzers.Benchmarks;

[MemoryDiagnoser]
public class NullArgumentAnalyzerBenchmarks
{
	readonly NullArgumentAnalyzerTests nullArgumentAnalyzerTests = new("disable");

	[Benchmark]
	public Task HundredCallsInOneChain() => nullArgumentAnalyzerTests.Argument_HundredCallsInOneChain_ReportsNothing();
}