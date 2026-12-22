using BenchmarkDotNet.Attributes;
using CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

namespace CommunityToolkit.Maui.Markup.Analyzers.Benchmarks;

[MemoryDiagnoser]
public class TypedBindingContextTypeAnalyzerBenchmarks
{
	readonly TypedBindingContextTypeAnalyzerTests typedBindingContextTypeAnalyzerTests = new();
	readonly TypedBindingContextTypeTemplateSubclassTests typedBindingContextTypeTemplateSubclassTests = new();

	[Benchmark]
	public Task ConstructorSetsUnrelatedBindingContextAndBuildsContent()
		=> typedBindingContextTypeAnalyzerTests.Bind_ConstructorSetsUnrelatedBindingContextAndBuildsContent_ReportsError();

	[Benchmark]
	public Task BaseConstructorSetsUnrelatedBindingContextFromParameter()
		=> typedBindingContextTypeAnalyzerTests.Bind_BaseConstructorSetsUnrelatedBindingContextFromParameter_ReportsError();

	[Benchmark]
	public Task ItemTemplateOfCollectionViewWithTypedItemsSourceBinding()
		=> typedBindingContextTypeAnalyzerTests.Bind_ItemTemplateOfCollectionViewWithTypedItemsSourceBinding_ReportsErrorForItemType();

	[Benchmark]
	public Task ItemTemplateWhoseItemsMatch()
		=> typedBindingContextTypeAnalyzerTests.Bind_ItemTemplateWhoseItemsMatch_ReportsNothing();

	[Benchmark]
	public Task ConstructorPageWithHundredMatchingBindings()
		=> typedBindingContextTypeAnalyzerTests.Bind_ConstructorPageWithHundredMatchingBindings_ReportsNothing();

	[Benchmark]
	public Task BaseContentPageWithHundredMatchingBindings()
		=> typedBindingContextTypeAnalyzerTests.Bind_BaseContentPageWithHundredMatchingBindings_ReportsNothing();

	[Benchmark]
	public Task HundredTemplateSubclassesWithMatchingItems()
		=> typedBindingContextTypeTemplateSubclassTests.Bind_HundredTemplateSubclassesWithMatchingItems_ReportsNothing();
}