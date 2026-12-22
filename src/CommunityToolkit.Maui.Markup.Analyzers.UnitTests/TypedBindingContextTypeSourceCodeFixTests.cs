using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeSourceCodeFixTests
{
	const string changeTypeKey = "MCTM001_ChangeBindingContextType";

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
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"), CreateSource(fixedCode), "MCTM001_PassSource_company");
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
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Button", "BindCommand parameterGetter", "parameterSource"), CreateSource(fixedCode), "MCTM001_PassSource_company");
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
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry"), CreateSource(fixedCode), "MCTM001_PassSource_company");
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
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("GreetingPage", "PersonViewModel", "set in the GreetingPage constructor"), CreateSource(fixedCode), "MCTM001_PassSource_this");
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
		await VerifyNoCodeFixAsync(CreateSource(code), "MCTM001_PassSource_comment", CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"));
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
		await VerifyNoCodeFixAsync(CreateSource(code), "MCTM001_PassSource_person", CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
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
		await VerifyNoCodeFixAsync(CreateSource(code), "MCTM001_PassSource_d", CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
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