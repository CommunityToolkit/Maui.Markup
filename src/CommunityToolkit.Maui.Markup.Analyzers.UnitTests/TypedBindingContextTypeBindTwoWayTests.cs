using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeBindTwoWayTests
{
	[TestCase("Entry.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name")]
	[TestCase("sourceProperty: static ({|#0:CompanyViewModel|} vm) => vm.Name, targetProperty: Entry.TextProperty")]
	[TestCase("static ({|#0:CompanyViewModel|} vm) => vm.Name")]
	public async Task BindTwoWay_UnrelatedBindingContext_ReportsError(string arguments)
	{
		// Arrange
		var code = CreateSource(
			$$"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.BindTwoWay({{arguments}});
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry", "BindTwoWay sourceProperty"));
	}

	// Bind creates no binding here without a setter, BindTwoWay always does.
	[Test]
	public async Task BindTwoWay_PropertyThatDefaultsToOneWayToSource_ReportsError()
	{
		// Arrange
		var code = CreateSource(
			"""
			class Views
			{
				ListView Create(PersonViewModel person) => new ListView { BindingContext = {|#1:person|} }
					.BindTwoWay(ListView.SelectedItemProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this ListView", "BindTwoWay sourceProperty"));
	}

	[Test]
	public async Task BindTwoWay_TheBindingContextItself_ReportsNothing()
	{
		// Arrange
		var code = CreateSource(
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = person }
					.BindTwoWay(Label.BindingContextProperty, static (CompanyViewModel vm) => vm.Name);
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[Test]
	public async Task Bind_ItemTemplateWithAnItemsSourceBoundTwoWay_UsesItsItemType()
	{
		// Arrange
		var code = CreateSource(
			"""
			class NewsPage : ContentPage
			{
				public NewsPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new CollectionView()
						.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Text)))
						.BindTwoWay(ItemsView.ItemsSourceProperty, {|#1:static (PersonViewModel vm) => vm.Stories|});
				}
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"));
	}
}