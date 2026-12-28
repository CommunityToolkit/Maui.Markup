using BenchmarkDotNet.Attributes;
using CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

namespace CommunityToolkit.Maui.Markup.Analyzers.Benchmarks;

[MemoryDiagnoser]
public class TypedBindingWriteBackAnalyzerBenchmarks
{
	readonly TypedBindingWriteBackAnalyzerTests typedBindingWriteBackAnalyzerTests = new();

	[Benchmark]
	public Task HundredBindingsThatWriteBack()
		=> typedBindingWriteBackAnalyzerTests.BindTwoWay_HundredBindingsThatWriteBack_ReportsNothing();
}