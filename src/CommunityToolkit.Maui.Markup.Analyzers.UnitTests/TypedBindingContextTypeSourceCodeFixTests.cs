using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeSourceCodeFixTests
{
	const string changeTypeKey = "ChangeBindingContextType";

	[Test]
	public async Task PassSource_ParameterOfGetterType_AddsSourceArgument()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel company) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel company) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name, source: company);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"), CreateSource(fixedCode), "PassSource_company");
	}

	[Test]
	public async Task PassSource_TwoLevelBasePageInAnotherFile_AddsSourceArgument()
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

		// Revenue is not a member of PersonViewModel, so passing the source is the only fix and therefore the one applied.
		const string code =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel, CompanyViewModel company) : base({|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Revenue, stringFormat: "{0:C}") };
				}
			}
			""";

		const string fixedCode =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Revenue, stringFormat: "{0:C}", source: company) };
				}
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateOtherSource(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"), CreateSource(fixedCode));
	}

	[Test]
	public async Task PassSource_ParameterSourceOfParameterGetter_AddsParameterSourceArgument()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Button Create(PersonViewModel person, CompanyViewModel company) => new Button { BindingContext = {|#1:person|} }
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Button Create(PersonViewModel person, CompanyViewModel company) => new Button { BindingContext = person }
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static (CompanyViewModel vm) => vm.Name, parameterSource: company);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Button", "BindCommand parameterGetter", "parameterSource"), CreateSource(fixedCode), "PassSource_company");
	}

	[Test]
	public async Task PassSource_OneArgumentPerLine_KeepsLayout()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Entry Create(PersonViewModel person, CompanyViewModel company) => new Entry { BindingContext = {|#1:person|} }
					.Bind(
						Entry.TextProperty,
						static ({|#0:CompanyViewModel|} vm) => vm.Name,
						static (CompanyViewModel vm, string? name) => vm.Name = name ?? string.Empty);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Entry Create(PersonViewModel person, CompanyViewModel company) => new Entry { BindingContext = person }
					.Bind(
						Entry.TextProperty,
						static (CompanyViewModel vm) => vm.Name,
						static (CompanyViewModel vm, string? name) => vm.Name = name ?? string.Empty,
						source: company);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry"), CreateSource(fixedCode), "PassSource_company");
	}

	[Test]
	public async Task PassSource_PageBindsToItsOwnProperty_AddsThisAsSource()
	{
		// Arrange
		const string code =
			"""
			class GreetingPage : ContentPage
			{
				public string Greeting => "Hello";

				public GreetingPage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					Content = new Label().Bind(Label.TextProperty, static ({|#0:GreetingPage|} page) => page.Greeting);
				}
			}
			""";

		const string fixedCode =
			"""
			class GreetingPage : ContentPage
			{
				public string Greeting => "Hello";

				public GreetingPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new Label().Bind(Label.TextProperty, static (GreetingPage page) => page.Greeting, source: this);
				}
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("GreetingPage", "PersonViewModel", "set in the GreetingPage constructor"), CreateSource(fixedCode), "PassSource_this");
	}

	[Test]
	public async Task PassSource_CandidateNotCapturableInStaticTemplateFactory_IsNotOffered()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(List<StoryModel> stories, CommentModel comment) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:stories|},
						ItemTemplate = new DataTemplate(static () => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Text))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreateSource(code), "PassSource_comment", CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"));
	}

	[Test]
	public async Task PassSource_NoObjectInScopeHasTheGetterType_IsNotOffered()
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

		// Act & Assert
		await VerifyNoCodeFixAsync(CreateSource(code), "PassSource_person", CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task PassSource_MoreThanThreeCandidates_OffersOnlyTheFirstThreeByName()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel d, CompanyViewModel c, CompanyViewModel b, CompanyViewModel a) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreateSource(code), "PassSource_d", CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task UseBindingContextType_GetterInVariable_IsNotOffered()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person)
				{
					System.Linq.Expressions.Expression<Func<CompanyViewModel, string>> getter = static vm => vm.Name;
					return new Label { BindingContext = {|#1:person|} }.{|#0:Bind|}(Label.TextProperty, getter);
				}
			}
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreateSource(code), changeTypeKey, CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task UseBindingContextType_SetterAndNameofMentionGetterType_ChangesThemToo()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind(
						Entry.TextProperty,
						static ({|#0:CompanyViewModel|} vm) => vm.Name + "!",
						[(static (CompanyViewModel vm) => vm, nameof(CompanyViewModel.Name))],
						static (CompanyViewModel vm, string? name) => vm.Name = name ?? string.Empty);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = person }
					.Bind(
						Entry.TextProperty,
						static (PersonViewModel vm) => vm.Name + "!",
						[(static (PersonViewModel vm) => vm, nameof(PersonViewModel.Name))],
						static (PersonViewModel vm, string? name) => vm.Name = name ?? string.Empty);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry"), CreateSource(fixedCode), changeTypeKey);
	}

	[Test]
	public async Task UseBindingContextType_NullableGetterType_KeepsTheQuestionMark()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel?|} vm) => vm!.Name);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (PersonViewModel? vm) => vm!.Name);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"), CreateSource(fixedCode), changeTypeKey);
	}
}