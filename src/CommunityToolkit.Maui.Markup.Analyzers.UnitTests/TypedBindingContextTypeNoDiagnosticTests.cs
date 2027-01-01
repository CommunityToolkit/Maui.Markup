using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeNoDiagnosticTests
{
	const string basePage =
		"""
		abstract class BasePage<TViewModel> : ContentPage where TViewModel : class
		{
			protected BasePage(TViewModel viewModel)
			{
				BindingContext = viewModel;
			}
		}
		""";

	const string cardThatReplacesItsOwnContext =
		"""
		class CompanyCard : Label
		{
			protected override void OnBindingContextChanged()
			{
				base.OnBindingContextChanged();
				if (BindingContext is PersonViewModel person)
				{
					BindingContext = new CompanyViewModel { Name = person.Name };
				}
			}
		}

		""";

	const string bindingToCompany = ".Bind(ContentView.IsVisibleProperty, static (CompanyViewModel company) => company.Name.Length > 0)";

	const string bindingWithExpectedError = ".Bind(ContentView.IsVisibleProperty, static ({|#0:CompanyViewModel|} company) => company.Name.Length > 0)";
	// MAUI's generator writes this half of a XAML control's class when the project uses the XamlC or Runtime inflator.
	const string cardWithXamlMissingFromItsCode =
		"""
		partial class CompanyCard
		{
			void InitializeComponent()
			{
				global::Microsoft.Maui.Controls.Xaml.Extensions.LoadFromXaml(this, typeof(CompanyCard));
			}
		}
		""";

	[Test]
	public async Task Bind_ItemsViewKeptWithAssign_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				readonly CollectionView storiesView;

				public Views()
				{
					Content = new CollectionView
					{
						ItemsSource = new List<string>(),
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))
					}.Assign(out storiesView);
				}

				public void Show(List<StoryModel> stories) => storiesView.ItemsSource = stories;
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ItemDisplayBindingOfAPickerUsesTheItemType_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views()
				{
					BindingContext = new PersonViewModel();
					Content = new VerticalStackLayout
					{
						new Picker().ItemDisplayBinding(static (StoryModel story) => story.Title),
						new Picker().ItemDisplayBinding(Binding.Create(static (CommentModel comment) => comment.Text))
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ItemsViewAssignedToAField_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				readonly CollectionView storiesView;

				public Views()
				{
					Content = storiesView = new CollectionView
					{
						ItemsSource = Array.Empty<string>(),
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))
					};
				}

				public void Show(List<StoryModel> stories) => storiesView.ItemsSource = stories;
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("storiesView = new CollectionView { ItemsSource = Array.Empty<string>(), ItemTemplate = itemTemplate }; Content = storiesView;", TestName = "Bind_ItemsViewAssignedToAFieldBeforeItBecomesTheContent_ReportsNothing")]
	[TestCase("CollectionView stories; stories = new CollectionView { ItemsSource = Array.Empty<string>(), ItemTemplate = itemTemplate }; Content = stories; stories.ItemsSource = new List<StoryModel>();", TestName = "Bind_ItemsViewAssignedToADeclaredLocal_ReportsNothing")]
	[TestCase("StoriesView = new CollectionView { ItemsSource = Array.Empty<string>(), ItemTemplate = itemTemplate }; Content = StoriesView;", TestName = "Bind_ItemsViewAssignedToAnAppProperty_ReportsNothing")]
	[TestCase("Content = new StoriesCard { StoriesView = new CollectionView { ItemsSource = Array.Empty<string>(), ItemTemplate = itemTemplate } };", TestName = "Bind_ItemsViewSetToAnAppPropertyInAnObjectInitializer_ReportsNothing")]
	public async Task Bind_ItemsViewThatCanGetOtherItemsLater_ReportsNothing(string statements)
	{
		// Arrange
		var code = $$"""
			class Views : ContentPage
			{
				CollectionView storiesView;

				public Views()
				{
					{{statements.Replace("itemTemplate", "new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))", StringComparison.Ordinal)}}
					storiesView ??= new CollectionView();
				}

				public CollectionView? StoriesView { get; set; }

				public void Show(List<StoryModel> stories) => storiesView.ItemsSource = stories;
			}

			class StoriesCard : ContentView
			{
				public CollectionView? StoriesView { get; set; }
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ItemsViewReturnedFromMethod_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(List<string> placeholders) => new VerticalStackLayout()
					.ItemsSource(placeholders)
					.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)));
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("new TabbedPage { BindingContext = person, Children = { new ContentPage { Content = LABEL } } }")]
	[TestCase("new FlyoutPage { BindingContext = person, Flyout = new ContentPage { Title = \"Menu\", Content = LABEL }, Detail = new ContentPage() }")]
	[TestCase("new NavigationPage(new ContentPage { Content = LABEL }) { BindingContext = person }")]
	[TestCase("new Shell { BindingContext = person, Items = { new ShellContent { Content = new ContentPage { Content = LABEL } } } }")]
	[TestCase("new TabbedPage().BindingContext(person).Children(new ContentPage { Content = LABEL })")]
	[TestCase("new TabbedPage { BindingContext = person }.Children(new ContentPage().Content(LABEL))")]
	[TestCase("new FlyoutPage().BindingContext(person).Flyout(new ContentPage().Title(\"Menu\").Content(LABEL)).Detail(new ContentPage())")]
	[TestCase("new FlyoutPage { BindingContext = person }.Flyout(new ContentPage().Title(\"Menu\")).Detail(new ContentPage().Content(LABEL))")]
	public async Task Bind_PageUnderHostWithItsOwnViewModel_ReportsNothing(string hostPage)
	{
		// Arrange
		var code =
			$$"""
			static class Pages
			{
				public static Page Create(PersonViewModel person) => {{hostPage.Replace("LABEL", "new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name)", StringComparison.Ordinal)}};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_PageFromTabbedPageItemTemplate_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Pages
			{
				public static Func<PersonViewModel, Page> Create { get; } = person => new TabbedPage()
					.ItemsSource(person.Stories)
					.ItemTemplate(new DataTemplate(() => new ContentPage().Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name))));
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_WindowWithItsOwnViewModel_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Windows
			{
				public static Window Create(PersonViewModel person) => new Window(new ContentPage { Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name) })
				{
					BindingContext = person
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("Shell", "Items.Add(new ShellContent { Content = new ContentPage { Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name) } });")]
	[TestCase("TabbedPage", "Children.Add(new ContentPage { Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name) });")]
	[TestCase("TabbedPage", "this.Children(new ContentPage().Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name)));")]
	[TestCase("FlyoutPage", "this.Flyout(new ContentPage().Title(\"Menu\")).Detail(new ContentPage().Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name)));")]
	public async Task Bind_HostPageConstructorAddsPagesWithOtherViewModels_ReportsNothing(string hostPageType, string statement)
	{
		// Arrange
		var code =
			$$"""
			class HostPage : {{hostPageType}}
			{
				public HostPage(PersonViewModel person)
				{
					BindingContext = person;
					{{statement}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_HeaderFooterAndEmptyViewTemplates_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views(PersonViewModel person)
				{
					BindingContext = person;
					Content = new VerticalStackLayout
					{
						new CollectionView
						{
							Header = new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name),
							EmptyView = new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name),
							ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))
						}.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories),
						new CollectionView
						{
							HeaderTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (HeaderInfo header) => header.Text)),
							FooterTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (HeaderInfo header) => header.Text)),
							EmptyViewTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (HeaderInfo header) => header.Text)),
							ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))
						}.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories)
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_AppLayoutWithItsOwnItemsSourceThatWrapsItsItems_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views(List<StoryModel> stories)
				{
					Content = new CommentCards
					{
						ItemsSource = stories,
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text))
					};
				}
			}

			class CommentCards : FlexLayout
			{
				public List<StoryModel> ItemsSource { set => BindableLayout.SetItemsSource(this, value.Select(static story => new CommentModel { Text = story.Title }).ToList()); }
				public DataTemplate ItemTemplate { set => BindableLayout.SetItemTemplate(this, value); }
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_GroupHeaderTemplateAndGroupedItems_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views(List<StoryGroup> groups)
				{
					Content = new CollectionView
					{
						IsGrouped = true,
						ItemsSource = groups,
						GroupHeaderTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryGroup group) => group.Title)),
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_TemplateRootBindsItsBindingContextToASubObject_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views(List<PersonViewModel> people)
				{
					Content = new CollectionView
					{
						ItemsSource = people,
						ItemTemplate = new DataTemplate(() => new VerticalStackLayout
						{
							Children = { new Label().Bind(Label.TextProperty, static (Address address) => address.Street) }
						}.Bind(BindableObject.BindingContextProperty, static (PersonViewModel person) => person.Address))
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_NestedItemsViews_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views(List<PersonViewModel> people)
				{
					Content = new CollectionView
					{
						ItemsSource = people,
						ItemTemplate = new DataTemplate(() => new VerticalStackLayout
						{
							new Label().Bind(Label.TextProperty, static (PersonViewModel person) => person.Name),
							new CollectionView
							{
								ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))
							}.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel person) => person.Stories)
						})
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_SpanInFormattedText_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Label
				{
					BindingContext = person,
					FormattedText = new FormattedString { Spans = { new Span().Bind(Span.TextProperty, static (CompanyViewModel company) => company.Name) } }
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ContextSetByTheCreatorsInitializer_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views()
				{
					Content = new Label().Bind(Label.TextProperty, static (PersonViewModel person) => person.Name);
				}

				public static Page Create(CompanyViewModel company) => new Views { BindingContext = company };
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ConstructorChainedWithThis_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views(PersonViewModel person) : this()
				{
					BindingContext = person;
				}

				Views()
				{
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("var label = new Label(); label.BindingContext = person; UseCompany(label, company);")]
	[TestCase("var label = new Label(); label.BindingContext = person; label.BindingContext = company;")]
	[TestCase("var label = new Label(); label.BindingContext = person; Action useCompany = () => label.BindingContext = company; useCompany();")]
	[TestCase("var label = new Label { BindingContext = person }; label = new Label { BindingContext = company };")]
	[TestCase("var label = new Label { BindingContext = person }; var border = new Border { Content = label }; label.ClearValue(BindableObject.BindingContextProperty); border.BindingContext = company;")]
	public async Task Bind_LocalChangedByHelperLambdaOrReassignment_ReportsNothing(string statements)
	{
		// Arrange
		var code =
			$$"""
			static class Views
			{
				static void UseCompany(Label label, CompanyViewModel company) => label.BindingContext = company;

				public static View Create(PersonViewModel person, CompanyViewModel company)
				{
					{{statements}}
					label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
					return label;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_LocalWrittenInsideAConditionalBlock_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person, CompanyViewModel company, bool isCompany)
				{
					var label = new Label { BindingContext = person };
					if (isCompany)
					{
						label.BindingContext = company;
						label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
					}

					return label;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_LocalReusedInALoopThatSetsTheContextAgain_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(CompanyViewModel company)
				{
					var stack = new VerticalStackLayout();
					for (var index = 0; index < 2; index++)
					{
						var label = new Label();
						label.BindingContext = company;
						label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
						stack.Add(label);
					}

					return stack;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("MiddlePage<PersonViewModel>", "abstract class MiddlePage<TViewModel> : BasePage<TViewModel> where TViewModel : class { protected MiddlePage(TViewModel viewModel) : base(viewModel) { BindingContext = new Wrapper(); } }")]
	[TestCase("BasePage<PersonViewModel>", "")]
	[TestCase("InitializingBasePage<PersonViewModel>", "abstract class InitializingBasePage<TViewModel> : ContentPage where TViewModel : class { protected InitializingBasePage(TViewModel viewModel) { BindingContext = viewModel; Initialize(); } protected abstract void Initialize(); }")]
	[TestCase("ContextChangedBasePage<PersonViewModel>", "abstract class ContextChangedBasePage<TViewModel> : ContentPage where TViewModel : class { protected ContextChangedBasePage(TViewModel viewModel) => BindingContext = viewModel; protected override void OnBindingContextChanged() { base.OnBindingContextChanged(); if (BindingContext is PersonViewModel) { BindingContext = new CompanyViewModel(); } } }")]
	public async Task Bind_BaseConstructorWhoseContextIsReplacedLater_ReportsNothing(string baseType, string baseTypeDeclaration)
	{
		// Arrange
		var code =
			$$"""
			{{basePage}}

			{{baseTypeDeclaration}}

			public class Wrapper
			{
				public string Name { get; set; } = string.Empty;
			}

			class DerivedPage : {{baseType}}
			{
				public DerivedPage(PersonViewModel person, CompanyViewModel company) : base(person)
				{
					{{(baseType.StartsWith("BasePage", StringComparison.Ordinal) ? "BindingContext = company;" : string.Empty)}}
					Content = new Label().Bind(Label.TextProperty, static ({{(baseType.StartsWith("MiddlePage", StringComparison.Ordinal) ? "Wrapper" : "CompanyViewModel")}} vm) => vm.Name);
				}

				{{(baseType.StartsWith("InitializingBasePage", StringComparison.Ordinal) ? "protected override void Initialize() => BindingContext = new CompanyViewModel();" : string.Empty)}}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ObjectParameterBaseConstructor_ReportsNothingForMatchingArgument()
	{
		// Arrange
		const string code =
			"""
			abstract class ObjectBasePage : ContentPage
			{
				protected ObjectBasePage(object viewModel) => BindingContext = viewModel;
			}

			class DerivedPage : ObjectBasePage
			{
				public DerivedPage(CompanyViewModel company) : base(company)
				{
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ContentBuiltByAHelperMethod_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				public Views(PersonViewModel person)
				{
					BindingContext = person;
					Content = BuildContent();
				}

				static View BuildContent() => new Label().Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_MarkupCallReturningAnotherObject_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Label { BindingContext = person }
					.TextCenter()
					.Bind(Entry.TextProperty, static (CompanyViewModel company) => company.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), AlignmentStandIns.ReturningAnotherObject);
	}

	[Test]
	public async Task Bind_GeneratedTextAlignmentCallInChain_ReportsError()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.TextCenter()
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} company) => company.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), AlignmentStandIns.ReturningTheLabel, CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_CodeWithCompilerErrorsOrAStaticCall_DoesNotCrashTheAnalyzer()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View CreateMissingMember(PersonViewModel person) =>
					new Label { BindingContext = person }.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.{|CS1061:Missing|});

				public static View CreateUnknownType(PersonViewModel person) =>
					new Label { BindingContext = person }.Bind(Label.TextProperty, static ({|CS0246:UnknownViewModel|} vm) => vm.Name);

				public static View CreateStaticCall(PersonViewModel person) =>
					TypedBindingExtensions.Bind(new Label { BindingContext = person }, Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_LocalChangedByLocalFunctionDeclaredAfterTheBind_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(PersonViewModel person, CompanyViewModel company)
				{
					var label = new Label { BindingContext = person };
					UseCompany();
					label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
					return label;

					void UseCompany() => label.BindingContext = company;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ObjectInitializerOfViewThatReplacesItsOwnContext_ReportsNothing()
	{
		// Arrange
		const string code = cardThatReplacesItsOwnContext +
			"""
			class Views
			{
				View Create(PersonViewModel person) => new CompanyCard { BindingContext = person }.Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_LocalOfViewThatReplacesItsOwnContext_ReportsNothing()
	{
		// Arrange
		const string code = cardThatReplacesItsOwnContext +
			"""
			class Views
			{
				View Create(PersonViewModel person)
				{
					var card = new CompanyCard();
					card.BindingContext = person;
					card.Bind(Label.TextProperty, static (CompanyViewModel company) => company.Name);
					return card;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("new CompanyCard()" + bindingToCompany)]
	[TestCase("new LargeCompanyCard()" + bindingToCompany)]
	[TestCase("new CompanyCard { Content = new Label()" + bindingToCompany + " }")]
	[TestCase("new CompanyCard().Content(new Label()" + bindingToCompany + ")")]
	public async Task Bind_ControlWithXamlMissingFromItsCode_ReportsNothing(string content)
	{
		// Arrange
		var page = CreatePageWithCompanyCard(content);

		// Act & Assert
		await VerifyAnalyzerAsync(page, CreateOtherSource(cardWithXamlMissingFromItsCode));
	}

	[Test]
	public async Task Bind_ObjectInitializerOfControlWithXamlMissingFromItsCode_ReportsError()
	{
		// Arrange
		var page = CreatePageWithCompanyCard("new CompanyCard { BindingContext = {|#1:person|} }" + bindingWithExpectedError);

		// Act & Assert
		await VerifyAnalyzerAsync(page, CreateOtherSource(cardWithXamlMissingFromItsCode), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this CompanyCard"));
	}

	[Test]
	public async Task Bind_ControlWithSourceGeneratedXamlThatSetsItsBindingContext_ReportsNothing()
	{
		// Arrange
		var page = CreatePageWithCompanyCard("new CompanyCard()" + bindingToCompany);
		var card = CreateCardWithSourceGeneratedXaml("__root.SetValue(global::Microsoft.Maui.Controls.BindableObject.BindingContextProperty, new CompanyViewModel());");

		// Act & Assert
		await VerifyAnalyzerAsync(page, card);
	}

	// The two ways in which .NET MAUI's XAML source generator writes `local:ViewModelLocator.AutoWire="True"`.
	[TestCase("__root.SetValue(global::Sample.ViewModelLocator.AutoWireProperty, true);")]
	[TestCase("global::Sample.ViewModelLocator.SetAutoWire(__root, true);")]
	public async Task Bind_ControlWithSourceGeneratedXamlThatTurnsOnAViewModelLocator_ReportsNothing(string statement)
	{
		// Arrange
		var page = CreatePageWithCompanyCard("new CompanyCard()" + bindingToCompany) + TypedBindingContextTypePageSetupTests.Locator;

		// Act & Assert
		await VerifyAnalyzerAsync(page, CreateCardWithSourceGeneratedXaml(statement));
	}

	// A Debug build adds the second statement for XAML Hot Reload. Debug and Release must give the same answer.
	[TestCase("", TestName = "Bind_ControlWithSourceGeneratedXamlThatSetsNoBindingContext_ReportsError")]
	[TestCase("global::Microsoft.Maui.Controls.Xaml.XamlIncrementalHotReloadHandler.Track(this);", TestName = "Bind_ControlWithSourceGeneratedXamlOfADebugBuild_ReportsError")]
	public async Task Bind_ControlWithSourceGeneratedXamlThatSetsNoBindingContext_ReportsError(string hotReloadStatement)
	{
		// Arrange
		var page = CreatePageWithCompanyCard("new CompanyCard()" + bindingWithExpectedError, pageBindingContext: "{|#1:person|}");
		var card = CreateCardWithSourceGeneratedXaml($"__root.SetValue(global::Microsoft.Maui.Controls.ContentView.ContentProperty, new Label()); {hotReloadStatement}");

		// Act & Assert
		await VerifyAnalyzerAsync(page, card, CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[TestCase("detailsGrid.SetValue(BindableObject.BindingContextProperty, company);")]
	[TestCase("detailsGrid.SetBinding(BindableObject.BindingContextProperty, new Binding(nameof(CompanyViewModel.Name), source: company));")]
	public async Task Bind_ChildContextSetBetweenContentAndBindingContext_ReportsNothing(string childContextStatement)
	{
		// Arrange
		var code =
			$$"""
			class Views : ContentPage
			{
				readonly Grid detailsGrid;

				public Views(PersonViewModel person, CompanyViewModel company)
				{
					Content = new Grid
					{
						Children = { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) }
					}.Assign(out detailsGrid);
					{{childContextStatement}}
					BindingContext = person;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BrushGradientStopRowDefinitionSearchHandlerAndBackButtonBehaviorOfPage_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class BrandViewModel
			{
				public Microsoft.Maui.GridLength RowHeight { get; set; }

				public Microsoft.Maui.Graphics.Color Accent { get; set; } = Microsoft.Maui.Graphics.Colors.Red;
			}

			class Views : ContentPage
			{
				public Views(PersonViewModel person)
				{
					BindingContext = person;
					Content = new Grid
					{
						RowDefinitions = { new RowDefinition().Bind(RowDefinition.HeightProperty, static (BrandViewModel vm) => vm.RowHeight) },
						Background = new LinearGradientBrush
						{
							GradientStops = { new GradientStop().Bind(GradientStop.ColorProperty, static (BrandViewModel vm) => vm.Accent) }
						}
					};
					Shell.SetSearchHandler(this, new SearchHandler().Bind(SearchHandler.QueryProperty, static (CompanyViewModel vm) => vm.Name));
					Shell.SetBackButtonBehavior(this, new BackButtonBehavior().Bind(BackButtonBehavior.TextOverrideProperty, static (CompanyViewModel vm) => vm.Name));
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	static string CreatePageWithCompanyCard(string content, string pageBindingContext = "person")
		=> CreateSource(
			$$"""
			partial class CompanyCard : ContentView
			{
				public CompanyCard() => InitializeComponent();
			}

			class LargeCompanyCard : CompanyCard;

			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {{pageBindingContext}};
					Content = {{content}};
				}
			}
			""");

	// What MAUI's generator writes with the default SourceGen inflator. Debug builds add InitializeComponentRuntime for hot reload.
	static string CreateCardWithSourceGeneratedXaml(string statement)
		=> CreateOtherSource(
			$$"""
			partial class CompanyCard
			{
				private partial void InitializeComponent();

				void InitializeComponentRuntime()
				{
					global::Microsoft.Maui.Controls.Xaml.Extensions.LoadFromXaml(this, typeof(CompanyCard));
				}

				private partial void InitializeComponent()
				{
					var __root = this;
					{{statement}}
				}
			}
			""");

	static class AlignmentStandIns
	{
		public const string ReturningTheLabel =
			"""
			namespace CommunityToolkit.Maui.Markup;

			public static class TextAlignmentExtensions_Label
			{
				public static Microsoft.Maui.Controls.Label TextCenter(this Microsoft.Maui.Controls.Label label) => label;
			}
			""";

		public const string ReturningAnotherObject =
			"""
			namespace CommunityToolkit.Maui.Markup;

			public static class TextAlignmentExtensions_Label
			{
				public static Microsoft.Maui.Controls.Entry TextCenter(this Microsoft.Maui.Controls.Label label) => new();
			}
			""";
	}
}