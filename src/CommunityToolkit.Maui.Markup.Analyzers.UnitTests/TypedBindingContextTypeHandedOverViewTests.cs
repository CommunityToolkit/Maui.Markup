using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeHandedOverViewTests
{
	const string companyLabel = "new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)";
	const string wrongLabel = "new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)";

	const string appCode =
		"""

		static class CompanyExtensions
		{
			public static T ShowCompany<T>(this T view) where T : VisualElement
			{
				view.AttachCompany();
				return view;
			}

			public static void AttachCompany(this BindableObject view) => view.BindingContext = new CompanyViewModel();

			extension(BindableObject view)
			{
				public object? ViewModel { set => view.BindingContext = value; }
			}
		}

		static class CompanyLocator
		{
			public static BindableProperty AutoWireProperty { get; } = BindableProperty.CreateAttached("AutoWire", typeof(bool), typeof(CompanyLocator), false, propertyChanged: static (view, _, _) => view.AttachCompany());
		}

		class CompanyPresenter
		{
			public View? Panel { get; set; }

			public void Keep(View panel) => Panel = panel;

			public void Show() => Panel?.AttachCompany();

			public void ShowIn(System.Collections.Generic.IEnumerable<View> panels)
			{
				foreach (var panel in panels)
				{
					panel.AttachCompany();
				}
			}

			public void Load(System.Action show) => show();
		}

		class PagePresenter
		{
			readonly List<Page> pages = [];
			Page? page;

			public void SetPage(Page newPage) => page = newPage;

			public void Register(Page newPage) => pages.Add(newPage);

			public void Show()
			{
				page?.AttachCompany();
				pages.ForEach(static page => page.AttachCompany());
			}
		}

		class BindablePresenter : BindableObject
		{
			View? panel;

			public void Keep(View newPanel) => panel = newPanel;

			public void Show() => panel?.AttachCompany();
		}

		class PanelRegistry
		{
			readonly System.Collections.Generic.Dictionary<string, View> panels = [];

			public void Register(string name, View panel) => panels[name] = panel;

			public void Show(string name) => panels[name].AttachCompany();
		}

		class CompanyFooter : ContentView
		{
			public CompanyFooter(View panel) => panel.AttachCompany();
		}

		static class Navigator
		{
			public static Page? CurrentPage { get; set; }
		}

		class CopyingBehavior : Behavior<ContentPage>
		{
			protected override void OnAttachedTo(ContentPage associated)
			{
				base.OnAttachedTo(associated);
				BindingContext = associated.BindingContext;
			}
		}
		""";

	[TestCase("companyLayout.ShowCompany();", TestName = "Bind_GenericExtensionOfTheAppSetsTheContextOfALayout_ReportsNothing")]
	[TestCase("companyLayout.SetValue(CompanyLocator.AutoWireProperty, true);", TestName = "Bind_BindablePropertyDeclaredAsAPropertySetsTheContextOfALayout_ReportsNothing")]
	[TestCase("presenter.Panel = companyLayout; presenter.Show();", TestName = "Bind_ObjectThatGotALayoutInAPropertySetsItsContext_ReportsNothing")]
	[TestCase("new CompanyPresenter { Panel = companyLayout }.Show();", TestName = "Bind_ObjectThatGotALayoutInItsInitializerSetsItsContext_ReportsNothing")]
	[TestCase("presenter.Keep(companyLayout); presenter.Show();", TestName = "Bind_ObjectThatKeepsALayoutSetsItsContextLater_ReportsNothing")]
	[TestCase("var bindablePresenter = new BindablePresenter(); bindablePresenter.Keep(companyLayout); bindablePresenter.Show();", TestName = "Bind_BindableObjectThatKeepsALayoutSetsItsContextLater_ReportsNothing")]
	[TestCase("var registry = new PanelRegistry(); registry.Register(\"company\", companyLayout); registry.Show(\"company\");", TestName = "Bind_ObjectThatKeepsALayoutInADictionarySetsItsContextLater_ReportsNothing")]
	[TestCase("presenter.ShowIn([companyLayout]);", TestName = "Bind_ObjectThatGetsACollectionOfLayoutsSetsTheirContext_ReportsNothing")]
	[TestCase("Footer = new CompanyFooter(companyLayout);", TestName = "Bind_ConstructorOfAnotherViewSetsTheContextOfALayout_ReportsNothing")]
	[TestCase("presenter.Load(ShowCompany);", TestName = "Bind_MethodPassedToOtherCodeSetsTheContextOfALayout_ReportsNothing")]
	[TestCase("var show = new Command(ShowCompany); show.Execute(null);", TestName = "Bind_CommandSetsTheContextOfALayout_ReportsNothing")]
	[TestCase("picker.SelectedIndexChanged += OnPicked; picker.SelectedIndex = 0;", TestName = "Bind_EventHandlerSetsTheContextOfALayout_ReportsNothing")]
	public async Task Bind_LayoutWhoseContextIsSetBeforeThePageGetsOne_ReportsNothing(string statements)
	{
		// Arrange
		var code =
			$$"""
			class HomePage : ContentPage
			{
				readonly CompanyPresenter presenter = new();
				readonly Picker picker = new() { ItemsSource = new[] { "Contoso" } };
				readonly VerticalStackLayout companyLayout;

				public HomePage(PersonViewModel viewModel)
				{
					Content = new VerticalStackLayout { new VerticalStackLayout { {{companyLabel}} }.Assign(out companyLayout) };
					{{statements}}
					BindingContext = viewModel;
				}

				View? Footer { get; set; }

				void OnPicked(object? sender, System.EventArgs e) => ShowCompany();

				void ShowCompany() => companyLayout.ShowCompany();
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + appCode));
	}

	[TestCase("new RefreshView { Command = new Command(() => companyLayout.ShowCompany()) }", TestName = "Bind_CommandLambdaInTheContentSetsTheContextOfALayout_ReportsNothing")]
	[TestCase("new RefreshView { Command = new Command(ShowCompany) }", TestName = "Bind_CommandMethodInTheContentSetsTheContextOfALayout_ReportsNothing")]
	public async Task Bind_CommandInTheContentRunsBeforeThePageGetsItsContext_ReportsNothing(string refreshView)
	{
		// Arrange
		var code =
			$$"""
			class HomePage : ContentPage
			{
				readonly RefreshView refreshView;
				VerticalStackLayout companyLayout = [];

				public HomePage(PersonViewModel viewModel)
				{
					Content = {{refreshView}}.Assign(out refreshView).Content(new VerticalStackLayout { {{companyLabel}} }.Assign(out companyLayout));
					refreshView.IsRefreshing = true;
					BindingContext = viewModel;
				}

				void ShowCompany() => companyLayout.ShowCompany();
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + appCode));
	}

	[TestCase(".Invoke(list => list.SelectionChanged += OnCompanySelected)", TestName = "Bind_HandlerInTheContentSetsTheContextOfTheDetails_ReportsNothing")]
	[TestCase(".OnSelectionChanged(ShowDetails)", TestName = "Bind_OnSelectionChangedMethodInTheContentSetsTheContextOfTheDetails_ReportsNothing")]
	[TestCase(".OnSelectionChanged(() => ShowDetails())", TestName = "Bind_OnSelectionChangedLambdaInTheContentSetsTheContextOfTheDetails_ReportsNothing")]
	[TestCase(".OnSelectionChanged(e => details!.Set(BindableObject.BindingContextProperty, e.CurrentSelection[0]))", TestName = "Bind_OnSelectionChangedLambdaInTheContentSetsTheContextPropertyOfTheDetails_ReportsNothing")]
	[TestCase(".OnSelectionChanged((list, _) => details!.Bind(BindableObject.BindingContextProperty, static (CollectionView list) => list.SelectedItem, source: list))", TestName = "Bind_OnSelectionChangedLambdaInTheContentBindsTheContextOfTheDetails_ReportsNothing")]
	[TestCase(".OnSelectionChanged(showSelectedCompany)", TestName = "Bind_OnSelectionChangedDelegateInTheContentSetsTheContextOfTheDetails_ReportsNothing")]
	[TestCase(".OnSelectionChanged(showSelectedCompany.Invoke)", TestName = "Bind_OnSelectionChangedInvokeOfADelegateInTheContentSetsTheContextOfTheDetails_ReportsNothing")]
	[TestCase("", "companies.OnSelectionChanged(showSelectedCompany);", TestName = "Bind_OnSelectionChangedDelegateAfterTheContentSetsTheContextOfTheDetails_ReportsNothing")]
	public async Task Bind_HandlerInTheContentSetsTheContextOfTheDetails_ReportsNothing(string addHandler, string statementAfterContent = "")
	{
		// Arrange
		var code =
			$$"""
			class CompaniesPage : ContentPage
			{
				readonly CollectionView companies;
				readonly VerticalStackLayout details;
				readonly Action showSelectedCompany;

				public CompaniesPage(PersonViewModel viewModel)
				{
					showSelectedCompany = () => ShowDetails();
					Content = new VerticalStackLayout
					{
						new CollectionView { ItemsSource = new[] { "Contoso" }, SelectionMode = SelectionMode.Single }.Assign(out companies){{addHandler}},
						new VerticalStackLayout { {{companyLabel}} }.Assign(out details)
					};
					{{statementAfterContent}}
					companies.SelectedItem = "Contoso";
					BindingContext = viewModel;
				}

				void OnCompanySelected(object? sender, SelectionChangedEventArgs e) => ShowDetails();

				void ShowDetails() => details.ShowCompany();
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + appCode));
	}

	[TestCase("var presenter = new PagePresenter(); presenter.SetPage(this); presenter.Show();", companyLabel, TestName = "Bind_ObjectThatKeepsThePageSetsItsContextLater_ReportsNothing")]
	[TestCase("var presenter = new PagePresenter(); presenter.Register(this); presenter.Show();", companyLabel, TestName = "Bind_ObjectThatAddsThePageToAListSetsItsContextLater_ReportsNothing")]
	[TestCase("this.ShowCompany();", companyLabel, TestName = "Bind_GenericExtensionOfTheAppSetsTheContextOfThePage_ReportsNothing")]
	[TestCase("", $"new ContentView {{ ViewModel = new CompanyViewModel(), Content = {companyLabel} }}", TestName = "Bind_ExtensionPropertyInTheInitializerOfTheParentSetsItsContext_ReportsNothing")]
	[TestCase("", "new Label { ViewModel = new CompanyViewModel() }.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)", TestName = "Bind_ExtensionPropertyInTheInitializerOfTheViewSetsItsContext_ReportsNothing")]
	public async Task Bind_ContextReplacedByAnExtensionOfTheApp_ReportsNothing(string statement, string content)
	{
		// Arrange
		var code = CreatePage(string.Empty, statement, content, "viewModel") + appCode;

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("Navigator.CurrentPage = this;", "", TestName = "Bind_PageKeptByOtherCodeBeforeTheContext_ReportsError")]
	[TestCase("", "Navigator.CurrentPage?.Focus();", TestName = "Bind_HarmlessCallOnAnotherPage_ReportsError")]
	[TestCase("", "var visibleLabels = labels.Where(static label => label.IsVisible).ToList();", TestName = "Bind_LinqQueryOnViews_ReportsError")]
	[TestCase("", "button.Clicked += OnClicked;", TestName = "Bind_ClickHandlerSetsTheContextLater_ReportsError")]
	[TestCase("", "Behaviors.Add(new CopyingBehavior());", TestName = "Bind_BehaviorCopiesTheContextOfItsPage_ReportsError")]
	[TestCase("", "this.Behaviors(new CopyingBehavior());", TestName = "Bind_BehaviorAddedWithMarkupCopiesTheContextOfItsPage_ReportsError")]
	public async Task Bind_CodeThatKeepsTheContextWhileThePageIsBuilt_ReportsError(string statementBeforeContext, string statementAfterContext)
	{
		// Arrange
		var code = CreatePage(statementBeforeContext, statementAfterContext, wrongLabel, "{|#1:viewModel|}") + appCode;

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	// An IDE sees the source of the other project, a build only its compiled library. Both must give the same answer.
	[TestCase("Behaviors.Add(new Shared.SharedBehavior());", companyLabel, TestName = "Bind_BehaviorOfAnotherProjectOnThePage_ReportsNothing")]
	[TestCase("", "new Shared.SharedCard { BindingContext = viewModel }.Bind(VisualElement.IsVisibleProperty, static (CompanyViewModel vm) => vm.Name != string.Empty)", TestName = "Bind_ControlOfAnotherProjectWithItsOwnContext_ReportsNothing")]
	public async Task Bind_CodeOfAnotherProjectThatCanChangeTheContext_ReportsNothing(string statement, string content)
	{
		// Arrange
		const string sharedProject =
			"""
			using Microsoft.Maui.Controls;

			namespace Shared;

			public class SharedBehavior : Behavior<ContentPage>
			{
				protected override void OnAttachedTo(ContentPage associated)
				{
					base.OnAttachedTo(associated);
					SharedContext.Attach(associated);
				}
			}

			public class SharedCard : ContentView
			{
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					SharedContext.Attach(this);
				}
			}

			static class SharedContext
			{
				public static void Attach(BindableObject view) => view.BindingContext = null;
			}
			""";
		var source = CreateSource(CreatePage(string.Empty, statement, content, "viewModel") + appCode);

		// Act & Assert
		await VerifyAnalyzerWithReferencedProjectAsync(source, sharedProject);
		await VerifyAnalyzerWithReferencedAssemblyAsync(source, sharedProject);
	}

	static string CreatePage(string statementBeforeContext, string statementAfterContext, string content, string bindingContext)
		=> $$"""
			class HomePage : ContentPage
			{
				readonly Button button = new();
				readonly Label[] labels = [new()];

				public HomePage(PersonViewModel viewModel)
				{
					{{statementBeforeContext}}
					BindingContext = {{bindingContext}};
					{{statementAfterContext}}
					Content = {{content}};
				}

				void OnClicked(object? sender, System.EventArgs e) => this.AttachCompany();
			}
			""";
}