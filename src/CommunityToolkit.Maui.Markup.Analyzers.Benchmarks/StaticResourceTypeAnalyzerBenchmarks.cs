using BenchmarkDotNet.Attributes;
using CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

namespace CommunityToolkit.Maui.Markup.Analyzers.Benchmarks;

[MemoryDiagnoser]
public class StaticResourceTypeAnalyzerBenchmarks
{
	readonly StaticResourceTypeAnalyzerTests staticResourceTypeAnalyzerTests = new();

	[Benchmark]
	public Task FiveHundredCallsAmongManyResources()
		=> staticResourceTypeAnalyzerTests.StaticResource_FiveHundredCallsAmongManyResources_ReportsNothing();
}
