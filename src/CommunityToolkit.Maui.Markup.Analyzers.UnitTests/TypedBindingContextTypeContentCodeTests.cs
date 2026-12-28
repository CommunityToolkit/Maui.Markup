using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Code that the Content runs while it is built, such as <c>CreateCompanyPicker()</c>, can give another view its own context.</summary>
[TestFixture]
public class TypedBindingContextTypeContentCodeTests
{
	const string companyPanel = "new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) }.Assign(out companyPanel)";
	const string wrongPanel = "new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) }.Assign(out companyPanel)";

	const string companyCode =
		"""

			void OnCompanyPicked(object? sender, EventArgs e) => ShowCompany(((Picker)sender!).SelectedItem);

			void ShowCompany(object? company) => companyPanel.BindingContext = company;

			Picker CreateCompanyPicker()
			{
				var picker = new Picker { ItemsSource = new[] { new CompanyViewModel() } };
				picker.SelectedIndexChanged += OnCompanyPicked;
				picker.SelectedIndex = 0;
				return picker;
			}

			Label CreateCompanyHeader()
			{
				ShowCompany(new CompanyViewModel());
				return new Label();
			}

			Picker CompanyPicker
			{
				get
				{
					var picker = new Picker { ItemsSource = new[] { new CompanyViewModel() } };
					picker.SelectedIndexChanged += OnCompanyPicked;
					picker.SelectedIndex = 0;
					return picker;
				}
			}

			Command<CompanyViewModel> ShowCompanyCommand => new(ShowCompany);

			CompanyViewModel? SelectedCompany { set => ShowCompany(value); }

			CompanyViewModel? CurrentCompany
			{
				get;
				set
				{
					field = value;
					ShowCompany(value);
				}
			}

			string CompanyName { set => ShowCompany(new CompanyViewModel { Name = value }); }

			void OpenCompany(object? company) => ShowCompany(company);

			HorizontalStackLayout CreateToolbar() => new() { new Label(), CompanyPicker };
		""";

	const string harmlessCode =
		"""

			void OnSaveClicked(object? sender, EventArgs e) => companyPanel.IsVisible = false;

			void OnShowCompany(object? sender, EventArgs e) => ShowCompany();

			void OpenCompany() => ShowCompany();

			void ShowCompany() => companyPanel.BindingContext = new CompanyViewModel();

			Button CreateCompanyButton()
			{
				var button = new Button { Text = "Company" };
				button.Clicked += (_, _) => ShowCompany();
				return button;
			}

			Label CreateCompanyLink() => new Label().TapGesture(ShowCompany);

			Button CreateButton(string text, EventHandler clicked)
			{
				var button = new Button { Text = text };
				button.Clicked += clicked;
				return button;
			}

			static Label CreateHeader(string text) => new Label().Text(text);

			Border CreateCard(View content) => new Border().Invoke(border =>
			{
				border.Padding(12);
				border.Content = content;
			});

			Label Header => CreateHeader("Company");

			List<Section> Sections => [new("Company", new Label())];
		""";

	const string appTypes =
		"""

		abstract class RootPage : ContentPage
		{
			protected RootPage(object viewModel)
			{
				BindingContext = viewModel;
			}
		}

		abstract class BasePage(object viewModel) : RootPage(viewModel);

		class CompanySelector : Picker
		{
			public CompanySelector(Layout panel)
			{
				ItemsSource = new[] { new CompanyViewModel() };
				SelectedIndexChanged += (_, _) => panel.BindingContext = SelectedItem;
				SelectedIndex = 0;
			}
		}

		class PanelSelector : Picker
		{
			public PanelSelector()
			{
				ItemsSource = new[] { new CompanyViewModel() };
				SelectedIndexChanged += OnSelectedIndexChanged;
			}

			public Layout? Panel { get; set; }

			public Action<object?>? CompanyPicked { get; set; }

			public Label SelectFirst()
			{
				SelectedIndex = 0;
				return new Label();
			}

			void OnSelectedIndexChanged(object? sender, EventArgs e)
			{
				Panel?.BindingContext = SelectedItem;
				CompanyPicked?.Invoke(SelectedItem);
			}
		}

		class CompanyBar : Label
		{
			readonly Layout panel;

			public CompanyBar(Layout panel) => this.panel = panel;

			public CompanyViewModel? Company { set => panel.BindingContext = value; }

			public Label ShowFirst()
			{
				panel.BindingContext = new CompanyViewModel();
				return new Label();
			}
		}

		class CompanyStack : Label
		{
			public List<Layout> Panels { get; } = [];

			public Label ShowFirst()
			{
				Panels[0].BindingContext = new CompanyViewModel();
				return new Label();
			}
		}

		class CompanyPresenter
		{
			public void Show(View view) => view.BindingContext = new CompanyViewModel();

			public void ShowIn(Border border) => border.Content!.BindingContext = new CompanyViewModel();

			public void ShowAll(Dictionary<string, View> views)
			{
				foreach (var view in views.Values)
				{
					Show(view);
				}
			}
		}

		class CompanyFrame : ContentView
		{
			public CompanyFrame(Layout panel) => Content = new CompanySelector(panel);
		}

		class CompanyTabs : HorizontalStackLayout
		{
			public CompanyTabs(IEnumerable<View> panels)
			{
				foreach (var panel in panels)
				{
					panel.BindingContext = new CompanyViewModel();
				}
			}
		}

		record Section(string Title, View Body);

		class SizeWatcher : Label
		{
			public SizeWatcher(Layout panel) => Text = panel.Width.ToString(System.Globalization.CultureInfo.InvariantCulture);
		}

		static class Companies
		{
			public static Label ShowFirstIn(this Layout panel)
			{
				panel.BindingContext = new CompanyViewModel();
				return new Label();
			}

			public static PanelSelector Panel(this PanelSelector selector, Layout panel)
			{
				selector.Panel = panel;
				return selector;
			}
		}

		""";

	[TestCase("CreateCompanyPicker()", TestName = "Bind_MethodInTheContentSelectsACompany_ReportsNothing")]
	[TestCase("CreateCompanyHeader()", TestName = "Bind_MethodInTheContentShowsACompany_ReportsNothing")]
	[TestCase("this.CreateCompanyPicker()", TestName = "Bind_MethodCalledOnThisInTheContentSelectsACompany_ReportsNothing")]
	[TestCase("CompanyPicker", TestName = "Bind_PropertyInTheContentSelectsACompany_ReportsNothing")]
	[TestCase("CreateToolbar()", TestName = "Bind_MethodInTheContentReadsAPropertyThatSelectsACompany_ReportsNothing")]
	[TestCase("new CollectionView { ItemsSource = new[] { \"Contoso\" }, SelectionMode = SelectionMode.Single, SelectionChangedCommand = ShowCompanyCommand, SelectionChangedCommandParameter = new CompanyViewModel(), SelectedItem = \"Contoso\" }", TestName = "Bind_ViewInTheContentGetsACommandPropertyThatShowsACompany_ReportsNothing")]
	[TestCase("new CheckBox { Command = new Command(OpenCompany), CommandParameter = new CompanyViewModel(), IsChecked = true }", TestName = "Bind_CheckBoxInTheContentRunsItsCommand_ReportsNothing")]
	[TestCase("new CheckBox().Command(new Command(OpenCompany), new CompanyViewModel()).IsChecked(true)", TestName = "Bind_CheckBoxInTheContentRunsItsCommandFromAFluentCall_ReportsNothing")]
	[TestCase("new PanelSelector().Panel(companyPanel).SelectFirst()", TestName = "Bind_ControlInTheContentGetsThePanelInAFluentCall_ReportsNothing")]
	[TestCase("new CompanyStack { Panels = { companyPanel } }.ShowFirst()", TestName = "Bind_ControlInTheContentGetsThePanelInANestedInitializer_ReportsNothing")]
	[TestCase("new Picker().Invoke(picker => SelectedCompany = new CompanyViewModel())", TestName = "Bind_InvokeInTheContentSetsAPropertyThatShowsACompany_ReportsNothing")]
	[TestCase("new Picker().Invoke(picker => CurrentCompany = new CompanyViewModel())", TestName = "Bind_InvokeInTheContentSetsAPropertyWithAGetterThatShowsACompany_ReportsNothing")]
	[TestCase("new Picker().Invoke(picker => CompanyName = \"Contoso\")", TestName = "Bind_InvokeInTheContentSetsATextPropertyThatShowsACompany_ReportsNothing")]
	[TestCase("new PanelSelector { CompanyPicked = OpenCompany, SelectedIndex = 0 }", TestName = "Bind_ControlInTheContentGetsAMethodThatShowsACompany_ReportsNothing")]
	[TestCase("new PanelSelector { Panel = companyPanel, SelectedIndex = 0 }", TestName = "Bind_ControlInTheContentGetsThePanelInAProperty_ReportsNothing")]
	[TestCase("new PanelSelector { Panel = companyPanel }.SelectFirst()", TestName = "Bind_MethodOfAControlInTheContentThatGotThePanel_ReportsNothing")]
	[TestCase("new PanelSelector().Invoke(selector => { selector.Panel = companyPanel; selector.SelectedIndex = 0; })", TestName = "Bind_InvokeInTheContentGivesThePanelToTheControl_ReportsNothing")]
	[TestCase("new CompanyTabs(new List<View> { companyPanel })", TestName = "Bind_ControlInTheContentGetsThePanelInANewList_ReportsNothing")]
	[TestCase("companyPanel.ShowFirstIn()", TestName = "Bind_ExtensionMethodInTheContentShowsACompany_ReportsNothing")]
	[TestCase("new CompanySelector(companyPanel)", TestName = "Bind_ControlInTheContentSelectsACompany_ReportsNothing")]
	[TestCase("new CompanyFrame(companyPanel)", TestName = "Bind_ControlInTheContentPassesThePanelToAnotherControl_ReportsNothing")]
	[TestCase("new CompanyBar(companyPanel) { Company = new CompanyViewModel() }", TestName = "Bind_PropertyOfAControlInTheContentThatKeepsThePanel_ReportsNothing")]
	[TestCase("new CompanyBar(companyPanel).ShowFirst()", TestName = "Bind_MethodOfAControlInTheContentThatKeepsThePanel_ReportsNothing")]
	[TestCase("Companies.ShowFirstIn(companyPanel)", TestName = "Bind_StaticMethodInTheContentShowsACompany_ReportsNothing")]
	[TestCase("new Picker { ItemsSource = new[] { new CompanyViewModel() } }.Invoke(picker => { picker.SelectedIndexChanged += OnCompanyPicked; picker.SelectedIndex = 0; })", TestName = "Bind_InvokeInTheContentSelectsACompany_ReportsNothing")]
	public async Task Bind_CodeInTheContentSetsTheContextOfAnotherView_ReportsNothing(string view)
	{
		// Arrange
		string[] pages =
		[
			CreatePage($"BindingContext = viewModel; Shell.SetNavBarIsVisible(this, false); Content = new VerticalStackLayout {{ {companyPanel}, {view} }};", companyCode),
			CreatePage($"Content = new VerticalStackLayout {{ {companyPanel}, {view} }}; BindingContext = viewModel;", companyCode),
			CreatePage($"Content = new VerticalStackLayout {{ {companyPanel}, {view} }};", companyCode, "BasePage", " : base(viewModel)")
		];

		foreach (var page in pages)
		{
			// Act & Assert
			await VerifyAnalyzerAsync(CreateSource(page));
		}
	}

	[TestCase("new CompanyCard { Command = new Command(OpenCompany) }", TestName = "Bind_CommandOfTheAppsOwnControlShowsACompany_ReportsNothing")]
	[TestCase("new CompanyCard().Command(new Command(OpenCompany))", TestName = "Bind_GeneratedCommandMethodOfTheAppsOwnControlShowsACompany_ReportsNothing")]
	public async Task Bind_AppsOwnControlRunsItsCommandAtOnce_ReportsNothing(string view)
	{
		// Arrange
		const string companyCard =
			"""

			class CompanyCard : Label
			{
				public System.Windows.Input.ICommand? Command
				{
					get;
					set
					{
						field = value;
						value?.Execute(null);
					}
				}
			}
			""";
		const string generatedMethod =
			"""
			#nullable enable
			using System.CodeDom.Compiler;
			using System.Windows.Input;

			namespace CommunityToolkit.Maui.Markup;

			static class CompanyCard_MarkupExtensions
			{
				[GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
				public static TCompanyCard Command<TCompanyCard>(this TCompanyCard companyCard, ICommand? command) where TCompanyCard : Sample.CompanyCard
				{
					companyCard.Command = command;
					return companyCard;
				}
			}
			""";
		var page = CreatePage($"BindingContext = viewModel; Content = new VerticalStackLayout {{ {companyPanel}, {view} }};", companyCode);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page + companyCard), generatedMethod);
	}

	[TestCase("CompanyPicker", TestName = "Bind_PropertyInACardSelectsACompany_ReportsNothing")]
	[TestCase("CreateCompanyPicker()", TestName = "Bind_MethodInACardSelectsACompany_ReportsNothing")]
	[TestCase("new Label().Invoke(_ => companyPanel.BindingContext = new CompanyViewModel())", TestName = "Bind_InvokeInACardSetsTheContextOfAnotherView_ReportsNothing")]
	public async Task Bind_CodeInACardSetsTheContextOfAnotherView_ReportsNothing(string view)
	{
		// Arrange
		string[] pages =
		[
			CreatePage($"Content = new Border {{ BindingContext = viewModel, Content = new VerticalStackLayout {{ {companyPanel}, {view} }} }};", companyCode),
			CreatePage($"Content = new Border {{ BindingContext = viewModel }}.Content(new VerticalStackLayout {{ {companyPanel}, {view} }});", companyCode),
			CreatePage($"Content = new CollectionView {{ ItemsSource = new[] {{ viewModel }}, ItemTemplate = new DataTemplate(() => new VerticalStackLayout {{ {companyPanel}, {view} }}) }};", companyCode)
		];

		foreach (var page in pages)
		{
			// Act & Assert
			await VerifyAnalyzerAsync(CreateSource(page));
		}
	}

	[TestCase("CompanyPicker.SelectedIndexChanged += OnCompanyPicked;", TestName = "Bind_EventHandlerAddedBeforeTheContentShowsACompany_ReportsNothing")]
	[TestCase("CompanyPicker.OnSelectedIndexChanged(() => OpenCompany(CompanyPicker.SelectedItem));", TestName = "Bind_OnSelectedIndexChangedLambdaBeforeTheContentShowsACompany_ReportsNothing")]
	[TestCase("CompanyPicker.OnSelectedIndexChanged(ShowPickedCompany);", TestName = "Bind_OnSelectedIndexChangedMethodBeforeTheContentShowsACompany_ReportsNothing")]
	[TestCase("companySelector.CompanySelected += OnCompanyPicked; CompanyPicker = companySelector;", TestName = "Bind_HandlerOfTheAppsOwnControlShowsACompany_ReportsNothing")]
	[TestCase("CompanyPicker.Behaviors.Add(new CompanyPickedBehavior { Command = new Command(OpenCompany) });", TestName = "Bind_CommandAddedBeforeTheContentShowsACompany_ReportsNothing")]
	public async Task Bind_StatementBeforeTheContentAddsAMethodThatShowsACompany_ReportsNothing(string statement)
	{
		// Arrange
		const string members =
			"""

				void OnCompanyPicked(object? sender, EventArgs e) => ShowCompany(CompanyPicker.SelectedItem);

				void ShowPickedCompany() => ShowCompany(CompanyPicker.SelectedItem);

				void OpenCompany(object? company) => ShowCompany(company);

				void ShowCompany(object? company) => companyPanel.BindingContext = company;
			""";
		const string pickerProperty =
			"""

				readonly EventPicker companySelector = new() { ItemsSource = new[] { new CompanyViewModel() } };

				Picker CompanyPicker { get; set; } = new() { ItemsSource = new[] { new CompanyViewModel() } };
			""";
		const string content = $"Content = new VerticalStackLayout {{ CompanyPicker.Bind(Picker.SelectedIndexProperty, static (PersonViewModel vm) => vm.Name.Length), {companyPanel} }};";
		const string pickedBehavior =
			"""
			class EventPicker : Picker
			{
				public EventPicker() => SelectedIndexChanged += (_, _) => CompanySelected?.Invoke(this, EventArgs.Empty);

				public event EventHandler? CompanySelected;
			}

			class CompanyPickedBehavior : Behavior<Picker>
			{
				public Command? Command { get; set; }

				protected override void OnAttachedTo(Picker picker) => picker.SelectedIndexChanged += (_, _) => Command?.Execute(picker.SelectedItem);
			}

			""";
		string[] pages =
		[
			CreatePage($"BindingContext = viewModel; {statement} {content}", members + pickerProperty) + pickedBehavior,
			CreatePage($"{statement} {content}", members + pickerProperty, "BasePage", " : base(viewModel)") + pickedBehavior
		];

		foreach (var page in pages)
		{
			// Act & Assert
			await VerifyAnalyzerAsync(CreateSource(page));
		}
	}

	[Test]
	public async Task Bind_PropertyOfTheBasePageInTheContentShowsACompany_ReportsNothing()
	{
		// Arrange
		var page = CreatePage($"Content = new VerticalStackLayout {{ {companyPanel}, CompanyHeader }};", "\tprotected override void ShowCompany() => companyPanel.BindingContext = new CompanyViewModel();", "HeaderPage", " : base(viewModel)")
			+ """
			abstract class HeaderPage(object viewModel) : RootPage(viewModel)
			{
				protected Label CompanyHeader
				{
					get
					{
						ShowCompany();
						return new Label();
					}
				}

				protected abstract void ShowCompany();
			}

			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page));
	}

	[Test]
	public async Task Bind_BasePageConstructorAddsAHandlerThatShowsACompany_ReportsNothing()
	{
		// Arrange
		const string basePage =
			"""
			abstract class CompanyPage : ContentPage
			{
				protected VerticalStackLayout companyPanel = [];

				protected CompanyPage(object viewModel)
				{
					BindingContext = viewModel;
					CompanyPicker.SelectedIndexChanged += OnCompanyPicked;
				}

				protected Picker CompanyPicker { get; } = new() { ItemsSource = new[] { new CompanyViewModel() } };

				void OnCompanyPicked(object? sender, EventArgs e) => companyPanel.BindingContext = CompanyPicker.SelectedItem;
			}

			class HomePage : CompanyPage
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(
			$$"""
			{{basePage}}
					Content = new VerticalStackLayout { CompanyPicker.Bind(Picker.SelectedIndexProperty, static (PersonViewModel vm) => vm.Name.Length), {{companyPanel}} };
				}
			}
			"""));
	}

	[TestCase("new PanelSelector { Panel = companyPanel }.SelectFirst();", TestName = "Bind_NewControlThatGotThePanelSelectsACompanyAfterTheContent_ReportsNothing")]
	[TestCase("new CompanyBar(companyPanel).ShowFirst();", TestName = "Bind_NewControlThatKeepsThePanelShowsACompanyAfterTheContent_ReportsNothing")]
	[TestCase("var presenter = new CompanyPresenter(); presenter.ShowIn(new Border { Content = companyPanel });", TestName = "Bind_PresenterGetsANewBorderWithThePanelAfterTheContent_ReportsNothing")]
	[TestCase("var presenter = new CompanyPresenter(); presenter.ShowIn(new Border().Content(companyPanel));", TestName = "Bind_PresenterGetsANewBorderWithThePanelFromAFluentCallAfterTheContent_ReportsNothing")]
	[TestCase("var presenter = new CompanyPresenter(); presenter.ShowAll(new Dictionary<string, View> { { \"Company\", companyPanel } });", TestName = "Bind_PresenterGetsANewDictionaryWithThePanelAfterTheContent_ReportsNothing")]
	[TestCase("_ = new CompanyTabs(new List<View> { companyPanel });", TestName = "Bind_NewControlGetsThePanelInANewListAfterTheContent_ReportsNothing")]
	public async Task Bind_StatementAfterTheContentGivesThePanelToOtherCode_ReportsNothing(string statement)
	{
		// Arrange
		var page = CreatePage($"Content = new VerticalStackLayout {{ {companyPanel} }}; {statement} BindingContext = viewModel;", string.Empty);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page));
	}

	[TestCase("new Button().Invoke(button => button.Clicked += OnShowCompany)", TestName = "Bind_InvokeInTheContentAddsAClickHandler_ReportsError")]
	[TestCase("new Button().OnClicked(OpenCompany)", TestName = "Bind_OnClickedInTheContentGetsAMethod_ReportsError")]
	[TestCase("new Button().OnClicked(() => OpenCompany())", TestName = "Bind_OnClickedInTheContentGetsALambda_ReportsError")]
	[TestCase("new Button().OnClicked(async () => { await System.Threading.Tasks.Task.Yield(); OpenCompany(); })", TestName = "Bind_OnClickedInTheContentGetsAnAsyncLambda_ReportsError")]
	[TestCase("new Entry().Invoke(entry => entry.Completed += OnShowCompany)", TestName = "Bind_InvokeInTheContentAddsACompletedHandler_ReportsError")]
	[TestCase("new Label().Invoke(label => label.Loaded += OnShowCompany)", TestName = "Bind_InvokeInTheContentAddsALoadedHandler_ReportsError")]
	[TestCase("CreateCompanyButton()", TestName = "Bind_MethodInTheContentAddsAClickLambda_ReportsError")]
	[TestCase("new Button { Command = new Command(OpenCompany) }", TestName = "Bind_ButtonInTheContentGetsACommand_ReportsError")]
	[TestCase("CreateCompanyLink()", TestName = "Bind_MethodInTheContentAddsATapGesture_ReportsError")]
	[TestCase("""CreateButton("Save", OnSaveClicked)""", TestName = "Bind_MethodInTheContentAddsAClickHandler_ReportsError")]
	[TestCase("""CreateHeader("Company")""", TestName = "Bind_MethodInTheContentOnlyCreatesAView_ReportsError")]
	[TestCase("CreateCard(new Label())", TestName = "Bind_MethodInTheContentOnlySetsPropertiesInAnInvoke_ReportsError")]
	[TestCase("Sections[0].Body", TestName = "Bind_PropertyInTheContentGivesANewViewToARecord_ReportsError")]
	[TestCase("Header", TestName = "Bind_PropertyInTheContentOnlyCreatesAView_ReportsError")]
	[TestCase("new PanelSelector { Panel = new VerticalStackLayout() }", TestName = "Bind_ControlInTheContentGetsANewPanel_ReportsError")]
	[TestCase("new SizeWatcher(companyPanel)", TestName = "Bind_ControlInTheContentOnlyReadsAnotherView_ReportsError")]
	public async Task Bind_CodeInTheContentKeepsEveryContext_ReportsError(string view)
	{
		// Arrange
		var page = CreatePage($"BindingContext = {{|#1:viewModel|}}; Content = new VerticalStackLayout {{ {wrongPanel}, {view} }};", harmlessCode);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	[Test]
	public async Task Bind_PropertyOfTheBasePageThatSetsTheContextIsOnlyRead_ReportsError()
	{
		// Arrange
		var page = CreatePage($"Title = ViewModel.Name; Content = new VerticalStackLayout {{ {wrongPanel}, new Button {{ CommandParameter = ViewModel }} }};", string.Empty, "PersonPage", " : base({|#1:viewModel|})")
			+ """
			abstract class PersonPage(PersonViewModel viewModel) : RootPage(viewModel)
			{
				protected PersonViewModel ViewModel
				{
					get => (PersonViewModel)BindingContext;
					set => BindingContext = value;
				}
			}

			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the RootPage constructor"));
	}

	[TestCase("ToolbarItems.Add(new ToolbarItem { Command = new Command(OpenCompany) });", TestName = "Bind_ToolbarCommandAddedBeforeTheContent_ReportsError")]
	[TestCase("ToolbarItems.Add(new ToolbarItem().Command(new Command(OpenCompany)));", TestName = "Bind_ToolbarCommandMethodAddedBeforeTheContent_ReportsError")]
	[TestCase("this.ToolbarItems(new ToolbarItem().Command(new Command<CompanyViewModel>(_ => OpenCompany()), new CompanyViewModel()));", TestName = "Bind_ToolbarItemsMethodWithACommandAndAParameterBeforeTheContent_ReportsError")]
	[TestCase("this.MenuBarItems(new MenuBarItem().Text(\"File\").Items(new MenuFlyoutItem().Command(new Command(OpenCompany))));", TestName = "Bind_MenuCommandMethodAddedBeforeTheContent_ReportsError")]
	[TestCase("ToolbarItems.Add(new ToolbarItem(\"Company\", \"company.png\", OpenCompany));", TestName = "Bind_ToolbarItemCreatedWithAMethodBeforeTheContent_ReportsError")]
	[TestCase("saveButton.Command = new Command(OpenCompany);", TestName = "Bind_ButtonCommandSetBeforeTheContent_ReportsError")]
	[TestCase("companies.RefreshFailed += OnShowCompany;", TestName = "Bind_HandlerOfAViewModelEventAddedBeforeTheContent_ReportsError")]
	[TestCase("this.OnLoaded(OpenCompany);", TestName = "Bind_OnLoadedMethodAddedBeforeTheContent_ReportsError")]
	[TestCase("this.OnPropertyChanged(saveCommand.Execute);", TestName = "Bind_CommandExecuteIsTheHandlerBeforeTheContent_ReportsError")]
	[TestCase("saveButton.OnClicked(() => OpenCompany());", TestName = "Bind_OnClickedLambdaAddedBeforeTheContent_ReportsError")]
	[TestCase("Loaded += OnShowCompany;", TestName = "Bind_LoadedHandlerAddedBeforeTheContent_ReportsError")]
	[TestCase("Title = PageTitle;", TestName = "Bind_VirtualTitleReadBeforeTheContent_ReportsError")]
	public async Task Bind_StatementBeforeTheContentKeepsEveryContext_ReportsError(string statement)
	{
		// Arrange
		const string members =
			"""

				readonly CompanyList companies = new();

				readonly Button saveButton = new();

				readonly Command saveCommand = new(static () => { });

				protected virtual string PageTitle => "Home";
			""";
		var page = CreatePage($"BindingContext = {{|#1:viewModel|}}; {statement} Content = new VerticalStackLayout {{ {wrongPanel} }};", harmlessCode + members)
			+ """
			class CompanyList
			{
				public event EventHandler? RefreshFailed;

				public void Refresh() => RefreshFailed?.Invoke(this, EventArgs.Empty);
			}

			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	const string toolkitBehavior =
		"""
		using System.Windows.Input;
		using Microsoft.Maui.Controls;

		namespace CommunityToolkit.Maui.Behaviors;

		public class EventToCommandBehavior : Behavior<VisualElement>
		{
			public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(EventToCommandBehavior));

			public string? EventName { get; set; }

			public ICommand? Command
			{
				get => (ICommand?)GetValue(CommandProperty);
				set => SetValue(CommandProperty, value);
			}
		}
		""";

	[Test]
	public async Task Bind_BoundBehaviorOfTheMauiToolkit_ReportsError()
	{
		// Arrange
		var page = CreatePage(
			$$"""
			BindingContext = {|#1:viewModel|};
			Behaviors.Add(new CommunityToolkit.Maui.Behaviors.EventToCommandBehavior { EventName = nameof(Loaded) }
				.Bind(CommunityToolkit.Maui.Behaviors.EventToCommandBehavior.CommandProperty, static (PersonViewModel vm) => vm.SaveCommand));
			Content = new VerticalStackLayout { {{wrongPanel}} };
			""", string.Empty);

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(CreateSource(page), toolkitBehavior, "CommunityToolkit.Maui", CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	[TestCase("CreateCard()", TestName = "Bind_MethodInTheContentStylesANewViewWithAPackage_ReportsError")]
	[TestCase("new Button().BindCommand(static (HomePage page) => page.SaveCommand, source: this).Assign(out saveButton).Rounded()", TestName = "Bind_ButtonInTheContentBindsACommandOfThePageAndIsStyledWithAPackage_ReportsError")]
	[TestCase("new Drawer { Content = status }", TestName = "Bind_ControlOfAPackageInTheContentGetsAnExistingView_ReportsError")]
	[TestCase("CreateFrame()", TestName = "Bind_MethodInTheContentGivesANewViewToAPackage_ReportsError")]
	[TestCase("CreateBadge()", TestName = "Bind_MethodInTheContentBindsANewControlOfAPackage_ReportsError")]
	public async Task Bind_ContentUsesAPackage_ReportsError(string view)
	{
		// Arrange
		const string package =
			"""
			using Microsoft.Maui.Controls;

			namespace Sample;

			public static class CardExtensions
			{
				public static TView Rounded<TView>(this TView view) where TView : View => view;
			}

			public class Drawer : ContentView;

			public class Badge : Label
			{
				public static readonly BindableProperty CaptionProperty = BindableProperty.Create(nameof(Caption), typeof(string), typeof(Badge));

				public string? Caption
				{
					get => (string?)GetValue(CaptionProperty);
					set => SetValue(CaptionProperty, value);
				}
			}
			""";
		var page = CreatePage($"BindingContext = {{|#1:viewModel|}}; Content = new VerticalStackLayout {{ {wrongPanel}, {view} }};",
			"""

				readonly Label status = new();

				Button saveButton = new();

				Command SaveCommand { get; } = new(static () => { });

				Border CreateCard() => new Border().Rounded().Padding(12);

				Border CreateFrame() => CardExtensions.Rounded(new Border());

				Badge CreateBadge() => new Badge().Bind(Badge.CaptionProperty, static (PersonViewModel vm) => vm.Name);
			""");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(CreateSource(page), package, expected: CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	// Such a property adds the behavior by itself, so that a style can turn it on. The page never creates the behavior.
	[Test]
	public async Task Bind_AttachedPropertyAddsABehaviorOfTheApp_ReportsNothing()
	{
		// Arrange
		var page = CreatePage($"BindingContext = viewModel; SetValue(CompanyBehavior.IsAttachedProperty, true); Content = new VerticalStackLayout {{ {companyPanel} }};", string.Empty)
			+ """
			class CompanyBehavior : Behavior<ContentPage>
			{
				public static readonly BindableProperty IsAttachedProperty = BindableProperty.CreateAttached("IsAttached", typeof(bool), typeof(CompanyBehavior), false, propertyChanged: OnIsAttachedChanged);

				protected override void OnAttachedTo(ContentPage page)
				{
					base.OnAttachedTo(page);
					page.BindingContext = new CompanyViewModel();
				}

				static void OnIsAttachedChanged(BindableObject page, object oldValue, object newValue) => ((ContentPage)page).Behaviors.Add(new CompanyBehavior());
			}

			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page));
	}

	static string CreatePage(string statements, string members, string baseType = "ContentPage", string baseCall = "")
		=> $$"""
			class HomePage : {{baseType}}
			{
				VerticalStackLayout companyPanel = [];

				public HomePage(PersonViewModel viewModel){{baseCall}}
				{
					{{statements}}
				}
			{{members}}
			}
			""" + appTypes;
}