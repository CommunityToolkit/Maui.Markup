using System.Globalization;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeCodeFixTests
{
	[Test]
	public void FixableDiagnosticIds_TypedBindingCodeFixes_ListMCTM001AndMCTM002()
	{
		// Arrange
		var codeFixProvider = new TypedBindingContextTypeCodeFixProvider();

		// Act
		var fixableDiagnosticIds = codeFixProvider.FixableDiagnosticIds;

		// Assert
		Assert.That(fixableDiagnosticIds, Is.EquivalentTo(["MCTM001", "MCTM002"]));
	}

	[Test]
	public async Task CodeFix_GetterParameterOfUnrelatedType_ChangesItToTheBindingContextType()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"), CreateSource(fixedCode));
	}

	[Test]
	public async Task CodeFix_TypeArgumentAndTypedSetterAndHandlers_ChangesEveryBindingContextType()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind<Entry, {|#0:CompanyViewModel|}, string>(
						Entry.TextProperty,
						static vm => vm.Name,
						[(static (CompanyViewModel vm) => vm, nameof(CompanyViewModel.Name))],
						static (CompanyViewModel vm, string? name) => vm.Name = name ?? string.Empty);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = person }
					.Bind<Entry, PersonViewModel, string>(
						Entry.TextProperty,
						static vm => vm.Name,
						[(static (PersonViewModel vm) => vm, nameof(PersonViewModel.Name))],
						static (PersonViewModel vm, string? name) => vm.Name = name ?? string.Empty);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry"), CreateSource(fixedCode));
	}

	[Test]
	public async Task CodeFix_ParameterGetterOfUnrelatedType_ChangesOnlyTheParameterType()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Button Create(PersonViewModel person) => new Button { BindingContext = {|#1:person|} }
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Button Create(PersonViewModel person) => new Button { BindingContext = person }
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static (PersonViewModel vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Button", "BindCommand parameterGetter", "parameterSource"), CreateSource(fixedCode));
	}

	[Test]
	public async Task CodeFix_ItemTemplateBinding_ChangesItToTheItemType()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(List<StoryModel> stories) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:stories|},
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Title))
					}
				};
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				View Create(List<StoryModel> stories) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = stories,
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel item) => item.Title))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"), CreateSource(fixedCode));
	}

	[Test]
	public async Task CodeFix_TwoLevelBasePageInAnotherFile_ChangesGetterToTheViewModelType()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string code =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		const string fixedCode =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateOtherSource(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"), CreateSource(fixedCode));
	}

	[Test]
	public async Task CodeFix_TypeFromAnotherNamespace_AddsItsUsingDirective()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(Sample.Models.ProductViewModel product) => new Label { BindingContext = {|#1:product|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Label Create(Sample.Models.ProductViewModel product) => new Label { BindingContext = product }
					.Bind(Label.TextProperty, static (ProductViewModel vm) => vm.Name);
			}
			""";

		const string productModel =
			"""
			namespace Sample.Models;

			public class ProductViewModel
			{
				public string Name { get; set; } = string.Empty;
			}
			""";

		// Windows checkouts turn the raw strings' line endings into CRLF, so match the source's own line ending.
		var fixedSource = CreateSource(fixedCode);
		var lineEnding = fixedSource.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
		var fixedSourceWithUsing = fixedSource.Replace("using Microsoft.Maui.Controls;" + lineEnding, "using Microsoft.Maui.Controls;" + lineEnding + "using Sample.Models;" + lineEnding, StringComparison.Ordinal);

		// Act & Assert
		await VerifyCodeFixAsync(
			CreateSource(code),
			productModel,
			CreateExpectedDiagnostic("CompanyViewModel", "ProductViewModel", "set on this Label"),
			fixedSourceWithUsing);
	}

	[Test]
	public async Task CodeFix_CopiedPageWithSeveralWrongBindings_FixesEachBinding()
	{
		// Arrange
		const string code =
			"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = {|#2:viewModel|};
					Content = new VerticalStackLayout
					{
						new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name),
						new Button().BindCommand(static ({|#1:CompanyViewModel|} vm) => vm.SaveCommand!)
					};
				}
			}
			""";

		const string fixedCode =
			"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new VerticalStackLayout
					{
						new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name),
						new Button().BindCommand(static (PersonViewModel vm) => vm.SaveCommand!)
					};
				}
			}
			""";

		DiagnosticResult[] expected =
		[
			Diagnostic().WithLocation(0).WithLocation(2).WithArguments("Bind getter", "CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor", "source", AdviseAncestorBindingContext("CompanyViewModel")),
			Diagnostic().WithLocation(1).WithLocation(2).WithArguments("BindCommand getter", "CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor", "source", AdviseAncestorBindingContext("CompanyViewModel"))
		];

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode));
	}

	[Test]
	public async Task CodeFix_PageWithTenWrongBindings_FixesEveryBinding()
	{
		// Arrange
		const int bindingCount = 10;
		const int bindingContextMarker = bindingCount;

		var wrongBindings = string.Join(",\n\t\t\t\t", Enumerable.Range(0, bindingCount).Select(static index => $"new Label().Bind(Label.TextProperty, static ({{|#{index}:CompanyViewModel|}} vm) => vm.Name)"));
		var fixedBindings = string.Join(",\n\t\t\t\t", Enumerable.Range(0, bindingCount).Select(static _ => "new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)"));

		var code = CreateSource(CreatePageSource($"{{|#{bindingContextMarker}:viewModel|}}", wrongBindings));
		var fixedCode = CreateSource(CreatePageSource("viewModel", fixedBindings));

		var expected = Enumerable.Range(0, bindingCount)
			.Select(static index => Diagnostic().WithLocation(index).WithLocation(bindingContextMarker).WithArguments("Bind getter", "CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor", "source", AdviseAncestorBindingContext("CompanyViewModel")))
			.ToArray();

		// Act & Assert
		await VerifyCodeFixAsync(code, expected, fixedCode);

		static string CreatePageSource(string bindingContextValue, string bindings)
			=> $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = {{bindingContextValue}};
					Content = new VerticalStackLayout
					{
						{{bindings}}
					};
				}
			}
			""";
	}

	[Test]
	public async Task CodeFix_GetterReadsMemberTheBindingContextTypeLacks_OffersNoFix()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Revenue, stringFormat: "{0:C}");
			}
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task CodeFix_UnderTurkishCulture_ProducesTheSameCode()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(SealedPersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:INamed|} item) => item.Name);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Label Create(SealedPersonViewModel person) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (SealedPersonViewModel item) => item.Name);
			}
			""";

		var originalCulture = CultureInfo.CurrentCulture;
		var originalUICulture = CultureInfo.CurrentUICulture;
		CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
		CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");

		try
		{
			// Act & Assert
			await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("INamed", "SealedPersonViewModel", "set on this Label"), CreateSource(fixedCode));
		}
		finally
		{
			CultureInfo.CurrentCulture = originalCulture;
			CultureInfo.CurrentUICulture = originalUICulture;
		}
	}
}