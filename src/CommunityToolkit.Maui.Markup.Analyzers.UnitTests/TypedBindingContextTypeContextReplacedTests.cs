using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeContextReplacedTests
{
	const string homePage =
		"""
		class HomePage : ContentPage
		{
			public HomePage(PersonViewModel viewModel)
			{
				BindingContext = viewModel;
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}

		""";

	[Test]
	public async Task Bind_PageOverrideCallsALocator_ReportsNothing()
	{
		// Arrange
		const string members =
			"""
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					ViewModelLocator.Attach(this);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(homePage + members + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_PageOverrideOfOnPropertyChangedCallsALocator_ReportsNothing()
	{
		// Arrange
		const string members =
			"""
				protected override void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
				{
					base.OnPropertyChanged(propertyName);
					if (propertyName == nameof(BindingContext))
					{
						ViewModelLocator.Attach(this);
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(homePage + members + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_PageOverrideCallsItsOwnMethodThatSetsTheContext_ReportsNothing()
	{
		// Arrange
		const string members =
			"""
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					AttachCompany();
				}

				void AttachCompany()
				{
					if (BindingContext is not CompanyViewModel)
					{
						BindingContext = new CompanyViewModel();
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(homePage + members + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_PageOverrideCallsAnExtensionMethodOfTheApp_ReportsNothing()
	{
		// Arrange
		const string members =
			"""
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					this.UseViewModel();
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(homePage + members + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_PageSubscribesToBindingContextChanged_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContextChanged += (_, _) => ViewModelLocator.Attach(this);
					BindingContext = viewModel;
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + TypedBindingContextTypePageSetupTests.Locator));
	}

	[TestCase("new CompanyLabel { BindingContext = person }.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)", TestName = "Bind_AppViewOverrideReplacesItsOwnContext_ReportsNothing")]
	[TestCase("new CompanyCard { BindingContext = person, Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) }", TestName = "Bind_ParentViewOverrideReplacesItsContext_ReportsNothing")]
	public async Task Bind_AppViewWhoseOverrideReplacesTheContext_ReportsNothing(string view)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				View Create(PersonViewModel person) => {{view}};
			}

			class CompanyLabel : Label
			{
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					ViewModelLocator.Attach(this);
				}
			}

			class CompanyCard : ContentView
			{
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					ViewModelLocator.Attach(this);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + TypedBindingContextTypePageSetupTests.Locator));
	}

	[TestCase("analytics.Track();", TestName = "Bind_PageOverrideOnlyCallsAnotherObject_ReportsError")]
	[TestCase("System.Diagnostics.Debug.WriteLine(\"Changed\");", TestName = "Bind_PageOverrideOnlyCallsDebugWriteLine_ReportsError")]
	public async Task Bind_PageOverrideThatCannotReplaceTheContext_ReportsError(string statement)
	{
		// Arrange
		var code =
			$$"""
			class Analytics
			{
				public void Track()
				{
				}
			}

			class HomePage : ContentPage
			{
				readonly Analytics analytics = new();

				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}

				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					{{statement}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	const string derivedPage =
		"""

		class HomePage : BasePage
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""";

	const string reportedDerivedPage =
		"""

		class HomePage : BasePage
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""";

	[TestCase("ViewModelLocator.Attach(this);", TestName = "Bind_InAppViewWhoseConstructorCallsALocator_ReportsNothing")]
	[TestCase("SetValue(ViewModelLocator.AutoWireProperty, true);", TestName = "Bind_InAppViewWhoseConstructorSetsALocatorProperty_ReportsNothing")]
	[TestCase("this.Set(ViewModelLocator.AutoWireProperty, true);", TestName = "Bind_InAppViewWhoseConstructorUsesSetWithALocatorProperty_ReportsNothing")]
	public async Task Bind_InAppViewWhoseConstructorReplacesTheContext_ReportsNothing(string statement)
	{
		// Arrange
		var code = CreatePageWithCard("viewModel", "CompanyViewModel", statement);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + TypedBindingContextTypePageSetupTests.Locator));
	}

	[TestCase("Grid.SetRow(this, 1);", TestName = "Bind_InAppViewWhoseConstructorSetsItsGridRow_ReportsError")]
	[TestCase("SetValue(HeadingProperty, \"Name\");", TestName = "Bind_InAppViewWhoseConstructorSetsItsOwnBindableProperty_ReportsError")]
	[TestCase("var heading = new Label().Bind(Label.TextProperty, static (Card card) => card.StyleId, source: this);", TestName = "Bind_InAppViewWhoseConstructorBindsToItself_ReportsError")]
	public async Task Bind_InAppViewWhoseConstructorKeepsTheContext_ReportsError(string statement)
	{
		// Arrange
		var code = CreatePageWithCard("{|#1:viewModel|}", "{|#0:CompanyViewModel|}", statement);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	static string CreatePageWithCard(string context, string getterType, string constructorStatement)
		=> $$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = {{context}};
					Content = new Card { Content = new Label().Bind(Label.TextProperty, static ({{getterType}} vm) => vm.Name) };
				}
			}

			class Card : ContentView
			{
				public static readonly BindableProperty HeadingProperty = BindableProperty.Create("Heading", typeof(string), typeof(Card));

				public Card()
				{
					{{constructorStatement}}
				}
			}
			""";

	[Test]
	public async Task Bind_BasePageOverrideCallsALocator_ReportsNothing()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null) => BindingContext = viewModel;

				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					ViewModelLocator.Attach(this);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + derivedPage + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_BasePageOwnPropertySetterCallsALocator_ReportsNothing()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					Header = "Home";
				}

				string Header
				{
					set
					{
						Title = value;
						ViewModelLocator.Attach(this);
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + derivedPage + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_BasePageWritesTheParameterThroughRef_ReportsNothing()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					ViewModelLocator.Replace(ref viewModel);
					BindingContext = viewModel;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + derivedPage + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_BasePageWritesTheParameterInATuple_ReportsNothing()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					(viewModel, Title) = (new CompanyViewModel(), "Home");
					BindingContext = viewModel;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + derivedPage + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_BasePageContextFromANullableArgument_ReportsNothing()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string nullableDerivedPage =
			"""

			class HomePage : BasePage
			{
				public HomePage(PersonViewModel? viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + nullableDerivedPage + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_BasePageSetsItsOwnBindableProperty_ReportsNothing()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				public static readonly BindableProperty HeaderProperty = BindableProperty.Create(nameof(Header), typeof(string), typeof(BasePage), null, propertyChanged: static (view, _, _) => ViewModelLocator.Attach(view));

				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					Header = "Home";
				}

				public string? Header
				{
					get => (string?)GetValue(HeaderProperty);
					set => SetValue(HeaderProperty, value);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + derivedPage + TypedBindingContextTypePageSetupTests.Locator));
	}

	[Test]
	public async Task Bind_BasePageWithParamsParameter_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(params object[] viewModels) => BindingContext = viewModels;
			}

			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (object[] viewModels) => viewModels.LongLength) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BasePageSetsItsOwnAutoProperty_ReportsError()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					Header = "Home";
				}

				public string Header { get; set; } = string.Empty;
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + reportedDerivedPage), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_BasePageSetsAPropertyThatSetsTheTitle_ReportsError()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					Header = "Home";
				}

				public string Header
				{
					get => Title;
					set
					{
						Title = value;
						OnPropertyChanged();
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + reportedDerivedPage), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_BasePageOverrideOfOnPropertyChangedOnlyCallsTheBase_ReportsError()
	{
		// Arrange
		const string basePage =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null) => BindingContext = viewModel;

				protected override void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
				{
					base.OnPropertyChanged(propertyName);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(basePage + reportedDerivedPage), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}
}