using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// Markup's BindingContext() sets the context as an assignment does
[TestFixture]
public class TypedBindingContextTypeBindingContextCallTests
{
	const string companyLabel = "new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)";

	const string nameBehavior =
		"""

		class NameBehavior : Behavior<Entry>
		{
			public static readonly BindableProperty NameProperty = BindableProperty.Create("Name", typeof(string), typeof(NameBehavior));
		}
		""";

	const string pageExtensions =
		"""

		static class PageExtensions
		{
			public static ContentPage UseCompany(this ContentPage page, CompanyViewModel company)
			{
				page.BindingContext = company;
				return page;
			}

			public static void SwapContext(ContentPage page) => page.BindingContext = null;
		}
		""";

	[TestCaseSource(nameof(CorrectCode))]
	[TestCaseSource(nameof(CorrectCodeWithAnUnknownContext))]
	public async Task Bind_ContextSetWithBindingContextMethod_ReportsNothing(string statements, string members)
	{
		// Arrange
		var code = CreatePage(statements, members);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// Each binding ends with a CompanyViewModel, or with the context that a parent gives the page later
	[TestCase("Content = new Label().BindingContext(person).BindingContext(company).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);")]
	[TestCase("Content = new Label().BindingContext(person).UseCompany(company).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);")]
	[TestCase("Content = new VerticalStackLayout().BindingContext(person).UseCompany(company).Children(" + companyLabel + ");")]
	[TestCase("Content = new CompanyLabel().BindingContext(person).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);")]
	[TestCase("var header = new Label(); header.BindingContext(person); Content = new VerticalStackLayout { header, " + companyLabel + " };")]
	public async Task Bind_ContextOfTheCallIsNotTheBindings_ReportsNothing(string statements)
	{
		// Arrange
		var code =
			$$"""
			class Views : ContentPage
			{
				Views(PersonViewModel person, CompanyViewModel company)
				{
					{{statements}}
				}
			}

			class CompanyLabel : Label
			{
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					if (BindingContext is PersonViewModel)
					{
						BindingContext = new CompanyViewModel();
					}
				}
			}

			static class AppViewExtensions
			{
				public static TView UseCompany<TView>(this TView view, CompanyViewModel company) where TView : View
				{
					view.BindingContext = company;
					return view;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BasePageSetsTheContextOfItsHeaderOnly_ReportsNothing()
	{
		// Arrange
		const string code =
			$$"""
			class BasePage : ContentPage
			{
				protected readonly Label header = new();

				protected BasePage(PersonViewModel person) => header.BindingContext(person);
			}

			class Views : BasePage
			{
				Views(PersonViewModel person) : base(person)
				{
					Content = {{companyLabel}};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("this.BindingContext(person); Content = " + companyLabel + ";")]
	[TestCase("Content = new Label().BindingContext(person).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);")]
	public async Task Bind_AppHasItsOwnBindingContextMethod_ReportsNothing(string statements)
	{
		// Arrange
		var code =
			$$"""
			class Views : ContentPage
			{
				Views(PersonViewModel person)
				{
					{{statements}}
				}
			}

			static class AppExtensions
			{
				public static TBindable BindingContext<TBindable>(this TBindable bindable, PersonViewModel person) where TBindable : BindableObject
				{
					bindable.BindingContext = new CompanyViewModel();
					return bindable;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("Content = new Label().BindingContext({|#1:person|}).Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);", "set on this Label")]
	[TestCase("Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name).BindingContext({|#1:person|});", "set on this Label")]
	[TestCase("Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) }.BindingContext({|#1:person|});", "inherited from the VerticalStackLayout")]
	public async Task Bind_UnrelatedContextSetWithBindingContextMethod_ReportsError(string statement, string origin)
	{
		// Arrange
		var code =
			$$"""
			class Views : ContentPage
			{
				Views(PersonViewModel person)
				{
					{{statement}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", origin));
	}

	// MCTM007 suggests the first of these for `new Label { BindingContext = person }`
	[TestCase("var label = new Label().BindingContext({|#1:person|}); label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);")]
	[TestCase("var label = new Label().Text(\"Name\").BindingContext({|#1:person|}).FontSize(12); label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);")]
	[TestCase("var label = new Label(); label.BindingContext({|#1:person|}); label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);")]
	[TestCase("var label = new Label(); label.FontSize(12).BindingContext({|#1:person|}); label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);")]
	[TestCase("var label = new Label(); label.BindingContext({|#1:person|}).Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);")]
	public async Task Bind_UnrelatedContextOfALocalSetWithBindingContextMethod_ReportsError(string statements)
	{
		// Arrange
		var code =
			$$"""
			class Views : ContentPage
			{
				Views(PersonViewModel person)
				{
					{{statements}}
					Content = label;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on 'label'"));
	}

	[TestCase("var label = new Label().BindingContext(person); label.BindingContext(company);")]
	[TestCase("var label = new Label().BindingContext(person); label.BindingContext = company;")]
	[TestCase("var label = new Label().BindingContext(person).BindingContext(company);")]
	[TestCase("var label = new Label { BindingContext = person }.BindingContext(company);")]
	[TestCase("var label = new Label().BindingContext(person).UseCompany(company);")]
	[TestCase("var label = new Label().BindingContext(person); label.UseCompany(company);")]
	[TestCase("var label = new Label().BindingContext(person).Assign(out Label alias); alias.BindingContext(company);")]
	[TestCase("var label = new Label(); label.BindingContext(person).UseCompany(company);")]
	[TestCase("var label = new Label(); label.BindingContext(person).BindingContext(company);")]
	[TestCase("var label = new Label(); label.BindingContext(person).Assign(out Label alias); alias.BindingContext(company);")]
	[TestCase("var label = new Label().BindingContext(person); if (company.Name.Length > 0) { label.BindingContext(company); }")]
	[TestCase("var label = new Label().BindingContext(person); var useCompany = () => label.BindingContext(company); useCompany();")]
	[TestCase("var label = new Label().BindingContext(company); var title = new Label(); title.BindingContext(person);")]
	public async Task Bind_ContextOfALocalSetWithBindingContextMethodMayChange_ReportsNothing(string statements)
	{
		// Arrange
		var code =
			$$"""
			class Views : ContentPage
			{
				Views(PersonViewModel person, CompanyViewModel company)
				{
					{{statements}}
					label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
					Content = label;
				}
			}

			static class AppViewExtensions
			{
				public static TView UseCompany<TView>(this TView view, CompanyViewModel company) where TView : View
				{
					view.BindingContext = company;
					return view;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_AnotherViewsContextIsASlider_StillReportsErrorOnThePage()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				Views(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Content = new VerticalStackLayout
					{
						new Slider().Assign(out Slider slider),
						new Label().BindingContext(slider).Bind(Label.RotationProperty, static (Slider slider) => slider.Value),
						new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the Views constructor"));
	}

	[Test]
	public async Task Bind_ThisBindingContextInTheConstructor_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				Views(PersonViewModel person)
				{
					this.BindingContext({|#1:person|});
					Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the Views constructor"));
	}

	[Test]
	public async Task Bind_ThisBindingContextInTheBaseConstructor_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class BasePage : ContentPage
			{
				protected BasePage(object viewModel) => this.BindingContext(viewModel);
			}

			class Views : BasePage
			{
				Views(PersonViewModel person) : base({|#1:person|})
				{
					Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_ThisBindingContextReplacesTheBaseConstructorsContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class BasePage : ContentPage
			{
				protected BasePage(object viewModel) => BindingContext = viewModel;
			}

			class Views : BasePage
			{
				Views(PersonViewModel person, CompanyViewModel company) : base(person)
				{
					this.BindingContext(company);
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("this.BindingContext(person).UseCompany(company);")]
	[TestCase("this.BindingContext(person).Invoke(PageExtensions.SwapContext);")]
	[TestCase("this.BindingContext(person).Set(BindableObject.BindingContextProperty, company);")]
	public async Task Bind_LaterCallInTheChainCanReplaceTheContext_ReportsNothing(string statement)
	{
		// Arrange
		var code =
			$$"""
			class Views : ContentPage
			{
				Views(PersonViewModel person, CompanyViewModel company)
				{
					{{statement}}
					Content = {{companyLabel}};
				}
			}
			""" + pageExtensions;

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_LaterCallInTheBaseConstructorsChainCanReplaceTheContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class BasePage : ContentPage
			{
				protected BasePage(object viewModel, CompanyViewModel company)
				{
					this.BindingContext(viewModel).UseCompany(company);
				}
			}

			class Views : BasePage
			{
				Views(PersonViewModel person, CompanyViewModel company) : base(person, company)
				{
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + pageExtensions));
	}

	[Test]
	public async Task Bind_HelperSetsTheContextOfItsNewView_ReportsErrorOnThePage()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				Views(PersonViewModel person, CompanyViewModel company)
				{
					BindingContext = {|#1:person|};
					Content = new VerticalStackLayout
					{
						CreateHeader(company),
						new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)
					};
				}

				static View CreateHeader(CompanyViewModel company) => new Label().BindingContext(company).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the Views constructor"));
	}

	[Test]
	public async Task Bind_HarmlessCallInTheContextsChain_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				Views(PersonViewModel person)
				{
					this.BindingContext({|#1:person|}).Padding(12);
					Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the Views constructor"));
	}

	// The page's own context is a PersonViewModel, so each of these reports an error without its BindingContext call
	static IEnumerable<TestCaseData> CorrectCode()
	{
		yield return CreateCase("BindingContextBeforeBind", $"Content = new Label().BindingContext(company).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);");
		yield return CreateCase("BindingContextAfterBind", $"Content = {companyLabel}.BindingContext(company);");
		yield return CreateCase("BindingContextOfParent", $"Content = new VerticalStackLayout {{ {companyLabel} }}.BindingContext(company);");
		yield return CreateCase("BindingContextOfParentBeforeChildren", $"Content = new VerticalStackLayout().BindingContext(company).Children({companyLabel});");
		yield return CreateCase("BindingContextOfGrandparent", $"Content = new Border {{ Content = new VerticalStackLayout {{ {companyLabel} }} }}.BindingContext(company);");
		yield return CreateCase("ThisBindingContextReplacesTheAssignment", $"this.BindingContext(company); Content = {companyLabel};");
		yield return CreateCase("ThisBindingContextInAChain", $"this.BindingContext(company).Padding(12); Content = {companyLabel};");
		yield return CreateCase("BindingContextOfALocal", "var label = new Label { BindingContext = person }; label.BindingContext(company); label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);");
		yield return CreateCase("BindingContextOfAnExistingView", "var label = new Label(); label.BindingContext = person; label.BindingContext(company).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);");
		yield return CreateCase("BindingContextCalledInAMethod", $"SwapContext(company); Content = {companyLabel};", "void SwapContext(CompanyViewModel company) => this.BindingContext(company);");
		yield return CreateCase("BindingContextCalledInAnOverride", $"Content = {companyLabel};", "protected override void OnBindingContextChanged() { base.OnBindingContextChanged(); if (BindingContext is PersonViewModel) { this.BindingContext(new CompanyViewModel()); } }");
		yield return CreateCase("InitializerAndCall", "Content = new Label { BindingContext = person }.BindingContext(company).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);");
		yield return CreateCase("NullArgument", "Content = new Label().BindingContext(null).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);");
	}

	// The analyzer doesn't follow the context to these bindings, so it reports nothing with or without the call
	static IEnumerable<TestCaseData> CorrectCodeWithAnUnknownContext()
	{
		yield return CreateCase("BindingContextAfterTheBindOfALocal", "var label = new Label(); label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).BindingContext(company); Content = label;");
		yield return CreateCase("BehaviorWithInheritedContext", "Content = new Entry().BindingContext(company).Behaviors(true, new NameBehavior().Bind(NameBehavior.NameProperty, static (CompanyViewModel vm) => vm.Name));");
		yield return CreateCase("BehaviorWithoutInheritedContext", "Content = new Entry().Behaviors(false, new NameBehavior().Bind(NameBehavior.NameProperty, static (CompanyViewModel vm) => vm.Name));");
		yield return CreateCase("BehaviorWithItsOwnContext", "Content = new Entry().Behaviors(new NameBehavior().BindingContext(company).Bind(NameBehavior.NameProperty, static (CompanyViewModel vm) => vm.Name));");
	}

	static TestCaseData CreateCase(string name, string statements, string members = "") => new TestCaseData(statements, members).SetArgDisplayNames(name);

	static string CreatePage(string statements, string members) =>
		$$"""
		class Views : ContentPage
		{
			Views(PersonViewModel person, CompanyViewModel company)
			{
				BindingContext = person;
				{{statements}}
			}

			{{members}}
		}
		""" + nameBehavior;
}