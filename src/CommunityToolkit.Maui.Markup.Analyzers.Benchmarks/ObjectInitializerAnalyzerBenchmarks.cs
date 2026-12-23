using BenchmarkDotNet.Attributes;
using CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

namespace CommunityToolkit.Maui.Markup.Analyzers.Benchmarks;

[MemoryDiagnoser]
public class ObjectInitializerAnalyzerBenchmarks
{
	readonly ObjectInitializerAnalyzerTests objectInitializerAnalyzerTests = new();

	[Benchmark]
	public Task PageWithManyObjectInitializers()
		=> objectInitializerAnalyzerTests.Analyze_PageWithManyObjectInitializers_ReportsThoseItCanConvert();
}