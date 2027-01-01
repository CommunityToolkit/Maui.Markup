using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

namespace CommunityToolkit.Maui.Markup.Analyzers.Benchmarks;

public class Program
{
	public static void Main(string[] args)
	{
		BenchmarkRunner.Run<TypedBindingContextTypeAnalyzerBenchmarks>(DefaultConfig.Instance, args);
		BenchmarkRunner.Run<HiddenPropertyAnalyzerBenchmarks>(DefaultConfig.Instance, args);
		BenchmarkRunner.Run<NullArgumentAnalyzerBenchmarks>(DefaultConfig.Instance, args);
		BenchmarkRunner.Run<ObjectInitializerAnalyzerBenchmarks>(DefaultConfig.Instance, args);
		BenchmarkRunner.Run<StaticResourceTypeAnalyzerBenchmarks>(DefaultConfig.Instance, args);
		BenchmarkRunner.Run<TypedBindingWriteBackAnalyzerBenchmarks>(DefaultConfig.Instance, args);
	}
}