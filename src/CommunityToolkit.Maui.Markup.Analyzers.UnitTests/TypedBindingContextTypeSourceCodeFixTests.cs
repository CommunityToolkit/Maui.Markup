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
	public async Task PassSource_PagesCommandInAnItemTemplate_AddsTheRelativeSource()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:person.Stories|},
						ItemTemplate = new DataTemplate(static () => new Button()
							.BindCommand(static ({|#0:PersonViewModel|} vm) => vm.SaveCommand!, parameterGetter: static (StoryModel story) => story))
					}
				};
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = person.Stories,
						ItemTemplate = new DataTemplate(static () => new Button()
							.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static (StoryModel story) => story, source: Relative.AncestorBindingContext<PersonViewModel>()))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("PersonViewModel", "StoryModel", "an item of the CollectionView's ItemsSource", "BindCommand getter"), CreateSource(fixedCode), "PassSource_Relative.AncestorBindingContext<PersonViewModel>()");
	}

	[TestCase("GroupHeaderTemplate", "IsGrouped = true, ItemsSource = {|#1:person.Groups|}", "StoryGroup", "a group of the CollectionView's ItemsSource")]
	[TestCase("GroupFooterTemplate", "IsGrouped = true, ItemsSource = {|#1:person.Groups|}", "StoryGroup", "a group of the CollectionView's ItemsSource")]
	[TestCase("HeaderTemplate", "ItemsSource = person.Stories, Header = {|#1:person.Header|}", "HeaderInfo", "the CollectionView's Header")]
	[TestCase("FooterTemplate", "ItemsSource = person.Stories, Footer = {|#1:person.Header|}", "HeaderInfo", "the CollectionView's Footer")]
	public async Task PassSource_PagesCommandInAnotherTemplateOfTheList_AddsTheRelativeSource(string template, string properties, string contextType, string origin)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						{{properties}},
						{{template}} = new DataTemplate(static () => new Button()
							.BindCommand(static ({|#0:PersonViewModel|} vm) => vm.SaveCommand!))
					}
				};
			}
			""";

		var fixedCode = RemoveMarkers(code)
			.Replace("vm.SaveCommand!", "vm.SaveCommand!, source: Relative.AncestorBindingContext<PersonViewModel>()", StringComparison.Ordinal);

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("PersonViewModel", contextType, origin, "BindCommand getter"), CreateSource(fixedCode), "PassSource_Relative.AncestorBindingContext<PersonViewModel>()");
	}

	// On Windows, .NET MAUI gives the view of an EmptyViewTemplate no parent, so the source would find nothing
	[Test]
	public async Task PassSource_PagesCommandInAnEmptyViewTemplate_DoesNotOfferARelativeSource()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = person.Stories,
						EmptyView = {|#1:person.Header|},
						EmptyViewTemplate = new DataTemplate(static () => new Button()
							.BindCommand(static ({|#0:PersonViewModel|} vm) => vm.SaveCommand!))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(CreateSource(code), "PassSource_Relative.AncestorBindingContext<PersonViewModel>()", CreateExpectedDiagnostic("PersonViewModel", "HeaderInfo", "the CollectionView's EmptyView", "BindCommand getter"));
	}

	// Application is also a .NET MAUI type, Outer.Inner is nested and FarViewModel's namespace has no using directive
	[TestCase("Models.Application", "Application", "namespace Sample.Models { public class Application { public System.Windows.Input.ICommand? Remove { get; set; } } }")]
	[TestCase("Outer.Inner", "Inner", "namespace Sample { public class Outer { public class Inner { public System.Windows.Input.ICommand? Remove { get; set; } } } }")]
	[TestCase("Other.Models.FarViewModel", "FarViewModel", "namespace Other.Models { public class FarViewModel { public System.Windows.Input.ICommand? Remove { get; set; } } }")]
	public async Task PassSource_GetterTypeThatNeedsQualification_WritesTheQualifiedName(string typeCode, string typeName, string typeDeclaration)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:person.Stories|},
						ItemTemplate = new DataTemplate(static () => new Button()
							.BindCommand(static ({|#0:{{typeCode}}|} outer) => outer.Remove!, parameterGetter: static (StoryModel story) => story))
					}
				};
			}
			""";

		var source = $"Relative.AncestorBindingContext<{typeCode}>()";
		var fixedCode = code
			.Replace("{|#1:person.Stories|}", "person.Stories", StringComparison.Ordinal)
			.Replace($$"""{|#0:{{typeCode}}|}""", typeCode, StringComparison.Ordinal)
			.Replace("=> story)", $"=> story, source: {source})", StringComparison.Ordinal);

		var test = new CSharpCodeFixVerifier<TypedBindingContextTypeAnalyzer, TypedBindingContextTypeCodeFixProvider>.Test
		{
			TestCode = CreateSource(code),
			FixedCode = CreateSource(fixedCode),
			CodeActionEquivalenceKey = $"PassSource_{source}"
		};
		test.TestState.Sources.Add("#nullable enable\n" + typeDeclaration);
		test.FixedState.Sources.Add("#nullable enable\n" + typeDeclaration);
		test.TestState.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("BindCommand getter", typeName, "StoryModel", "an item of the CollectionView's ItemsSource", "source", source));

		// Act & Assert
		await test.RunAsync();
	}

	[Test]
	public async Task PassSource_GetterOfAnInterfaceTheControlImplements_AddsRelativeSelf()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Entry Create(SealedPersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind(Entry.PlaceholderProperty, static ({|#0:Microsoft.Maui.ITextInput|} input) => input.Text);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Entry Create(SealedPersonViewModel person) => new Entry { BindingContext = person }
					.Bind(Entry.PlaceholderProperty, static (Microsoft.Maui.ITextInput input) => input.Text, source: Relative.Self);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "ITextInput", "SealedPersonViewModel", "set on this Entry", "source", "Relative.Self for the control itself, or Relative.AncestorBindingContext<Microsoft.Maui.ITextInput>()");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode), "PassSource_Relative.Self");
	}

	[TestCase("new NumericEntry<int>()")]
	[TestCase("new IntEntry()")]
	public async Task PassSource_GetterOfAGenericControlsOwnType_AddsRelativeSelf(string control)
	{
		// Arrange
		var code =
			$$"""
			class NumericEntry<T> : Entry { public string? Unit { get; set; } }
			class IntEntry : NumericEntry<int> { }
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:person.Stories|},
						ItemTemplate = new DataTemplate(static () => {{control}}
							.Bind(Entry.PlaceholderProperty, static ({|#0:NumericEntry<int>|} entry) => entry.Unit))
					}
				};
			}
			""";

		var fixedCode = code
			.Replace("{|#1:person.Stories|}", "person.Stories", StringComparison.Ordinal)
			.Replace("{|#0:NumericEntry<int>|}", "NumericEntry<int>", StringComparison.Ordinal)
			.Replace("entry.Unit)", "entry.Unit, source: Relative.Self)", StringComparison.Ordinal);

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "NumericEntry<int>", "StoryModel", "an item of the CollectionView's ItemsSource", "source", "Relative.Self for the control itself, or Relative.Ancestor<NumericEntry<int>>()");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode), "PassSource_Relative.Self");
	}

	[Test]
	public async Task PassSource_PageInAnItemTemplate_AddsRelativeAncestor()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				static View Create(List<StoryModel> stories) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:stories|},
						ItemTemplate = new DataTemplate(static () => new Label().Bind(Label.TextProperty, static ({|#0:ContentPage|} page) => page.Title))
					}
				};
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				static View Create(List<StoryModel> stories) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = stories,
						ItemTemplate = new DataTemplate(static () => new Label().Bind(Label.TextProperty, static (ContentPage page) => page.Title, source: Relative.Ancestor<ContentPage>()))
					}
				};
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "ContentPage", "StoryModel", "an item of the CollectionView's ItemsSource", "source", "Relative.Ancestor<ContentPage>()");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode), "PassSource_Relative.Ancestor<ContentPage>()");
	}

	[Test]
	public async Task Bind_OnASearchHandler_PassesRelativeSelf()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				SearchHandler Create(PersonViewModel person) => new SearchHandler { BindingContext = {|#1:person|} }
					.Bind(SearchHandler.PlaceholderProperty, static ({|#0:SearchHandler|} handler) => handler.Query);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				SearchHandler Create(PersonViewModel person) => new SearchHandler { BindingContext = person }
					.Bind(SearchHandler.PlaceholderProperty, static (SearchHandler handler) => handler.Query, source: Relative.Self);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "SearchHandler", "PersonViewModel", "set on this SearchHandler", "source", "Relative.Self for the control itself, also");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode), "PassSource_Relative.Self");
	}

	[Test]
	public async Task PassSource_GetterOfTheControlsOwnType_AddsRelativeSelf()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind(Entry.PlaceholderProperty, static ({|#0:Entry|} entry) => entry.AutomationId);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = person }
					.Bind(Entry.PlaceholderProperty, static (Entry entry) => entry.AutomationId, source: Relative.Self);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "Entry", "PersonViewModel", "set on this Entry", "source", "Relative.Self for the control itself, or Relative.Ancestor<Entry>()");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode), "PassSource_Relative.Self");
	}

	[Test]
	public async Task PassSource_CommandParameterOfTheControlsOwnType_AddsRelativeSelf()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Button Create(PersonViewModel person) => new Button { BindingContext = {|#1:person|} }
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static ({|#0:Button|} button) => button.Text);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Button Create(PersonViewModel person) => new Button { BindingContext = person }
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static (Button button) => button.Text, parameterSource: Relative.Self);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("BindCommand parameterGetter", "Button", "PersonViewModel", "set on this Button", "parameterSource", "Relative.Self for the control itself, or Relative.Ancestor<Button>()");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode), "PassSource_Relative.Self");
	}

	[TestCase("new CollectionView().{|#1:ItemTemplateSelector|}((StoryModel story) => new DataTemplate(static () => new Button().BindCommand(", "ItemTemplateSelector", ")))")]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<object>().{|#1:Case<StoryModel>|}(static () => new Button().BindCommand(", "Case<StoryModel>", ")))")]
	public async Task PassSource_PagesCommandInATemplateOfASelector_AddsTheRelativeSource(string start, string selectorMethod, string end)
	{
		// Arrange
		var code = $$"""
			class Views
			{
				static View Create() => {{start}}static ({|#0:PersonViewModel|} vm) => vm.SaveCommand!, parameterGetter: static (StoryModel story) => story{{end}};
			}
			""";
		var fixedCode = $$"""
			class Views
			{
				static View Create() => {{start.Replace("{|#1:", "", StringComparison.Ordinal).Replace("|}", "", StringComparison.Ordinal)}}static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static (StoryModel story) => story, source: Relative.AncestorBindingContext<PersonViewModel>(){{end}};
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("PersonViewModel", "StoryModel", $"an item that {selectorMethod} matches", "BindCommand getter"), CreateSource(fixedCode), "PassSource_Relative.AncestorBindingContext<PersonViewModel>()");
	}

	[Test]
	public async Task PassSource_BindTwoWayInAnItemTemplate_AddsTheRelativeSource()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:person.Stories|},
						ItemTemplate = new DataTemplate(static () => new Entry()
							.BindTwoWay(Entry.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))
					}
				};
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				static View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = person.Stories,
						ItemTemplate = new DataTemplate(static () => new Entry()
							.BindTwoWay(Entry.TextProperty, static (PersonViewModel vm) => vm.Name, source: Relative.AncestorBindingContext<PersonViewModel>()))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("PersonViewModel", "StoryModel", "an item of the CollectionView's ItemsSource", "BindTwoWay sourceProperty"), CreateSource(fixedCode), "PassSource_Relative.AncestorBindingContext<PersonViewModel>()");
	}

	[Test]
	public async Task PassSource_WrongViewModelOutsideAnItemTemplate_DoesNotOfferARelativeSource()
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
		await VerifyNoCodeFixAsync(CreateSource(code), "PassSource_Relative.AncestorBindingContext<CompanyViewModel>()", CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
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

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "GreetingPage", "PersonViewModel", "set in the GreetingPage constructor", "source", "Relative.Ancestor<GreetingPage>()");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), expected, CreateSource(fixedCode), "PassSource_this");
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