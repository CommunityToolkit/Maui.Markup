using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// Markup's methods called on the page or layout itself, in its constructor.
[TestFixture]
public class TypedBindingContextTypePageMethodTests
{
	const string wrongLabel = "new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)";
	const string companyLabel = "new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)";

	[TestCase("BindingContext = {|#1:viewModel|}; this.Content(LABEL);")]
	[TestCase("this.Content(LABEL); BindingContext = {|#1:viewModel|};")]
	[TestCase("BindingContext = {|#1:viewModel|}; this.Padding(12).Content(new VerticalStackLayout().Children(new Button(), LABEL)).Height(400);")]
	[TestCase("BindingContext = {|#1:viewModel|}; this.Padding(12); this.Content(new ScrollView { Content = LABEL });")]
	[TestCase("BindingContext = {|#1:viewModel|}; Shell.SetNavBarIsVisible(this, false); this.Content(LABEL);")]
	[TestCase("BindingContext = {|#1:viewModel|}; this.Set(Shell.NavBarIsVisibleProperty, false); Content = LABEL;")]
	public async Task Bind_InContentOfPage_ReportsPageContext(string statements)
	{
		// Arrange
		var code = CreatePage(statements, wrongLabel);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	[TestCase("BindingContext = {|#1:viewModel|}; this.Children(new Button(), LABEL);")]
	[TestCase("this.Children(LABEL); BindingContext = {|#1:viewModel|};")]
	[TestCase("BindingContext = {|#1:viewModel|}; this.Children(new Button()); this.Spacing(8).Children(LABEL);")]
	[TestCase("this.Children(LABEL); this.Children(new Button()); BindingContext = {|#1:viewModel|};")]
	public async Task Bind_InChildrenOfLayout_ReportsLayoutContext(string statements)
	{
		// Arrange
		var code = $$"""
			class PersonCard : VerticalStackLayout
			{
				public PersonCard(PersonViewModel viewModel)
				{
					{{statements.Replace("LABEL", wrongLabel, StringComparison.Ordinal)}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonCard constructor"));
	}

	[Test]
	public async Task Bind_InContentOfPageWhoseBasePageSetsTheContext_ReportsBaseContext()
	{
		// Arrange
		const string code = $$"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object viewModel) => BindingContext = viewModel;
			}

			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					this.Content({{wrongLabel}});
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_ItemTemplateOfListInContentOfPage_ReportsItemType()
	{
		// Arrange
		const string code = """
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					this.Content(new CollectionView { ItemsSource = {|#1:viewModel.Stories|} }.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Text))));
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"));
	}

	[TestCase("BindingContext = viewModel; this.Content(new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name));")]
	[TestCase("BindingContext = viewModel; this.Content(new Border { BindingContext = new CompanyViewModel() }.Content(LABEL));")]
	[TestCase("this.Content(LABEL); this.Content(new Label()); BindingContext = viewModel;")]
	[TestCase("this.Content(LABEL).Content(new Label()); BindingContext = viewModel;")]
	[TestCase("Content = LABEL; this.Content(new Label()); BindingContext = viewModel;")]
	[TestCase("Content = LABEL; this.Set(ContentProperty, new Label()); BindingContext = viewModel;")]
	[TestCase("BindingContext = viewModel; this.Set(ViewModelLocator.AutoWireProperty, true); Content = LABEL;")]
	[TestCase("BindingContext = viewModel; this.Set(ViewModelLocator.AutoWireProperty, true).Content(LABEL);")]
	[TestCase("BindingContext = viewModel; this.UseViewModel().Content(LABEL);")]
	[TestCase("BindingContext = viewModel; this.Invoke(page => page.BindingContext = new CompanyViewModel()).Content(LABEL);")]
	[TestCase("BindingContext = viewModel; ViewModelLocator.Attach(this); this.Content(LABEL);")]
	[TestCase("if (viewModel is EmployeeViewModel) { BindingContext = viewModel; } this.Content(LABEL);")]
	public async Task Bind_InContentOfPageWhoseContextIsReplacedOrMatches_ReportsNothing(string statements)
	{
		// Arrange
		var code = CreatePage(statements, companyLabel);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + TypedBindingContextTypePageSetupTests.Locator));
	}

	// The locator's property replaces the context that the view or its parent already had.
	[TestCase("new Label { BindingContext = viewModel }.Set(ViewModelLocator.AutoWireProperty, true).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)")]
	[TestCase("new Border { BindingContext = viewModel }.Set(ViewModelLocator.AutoWireProperty, true).Content(LABEL)")]
	[TestCase("LABEL.Set(ViewModelLocator.AutoWireProperty, true)")]
	public async Task Bind_ViewWithAttachedPropertyOfTheApp_ReportsNothing(string view)
	{
		// Arrange
		var code = CreatePage($"BindingContext = viewModel; Content = {view};", companyLabel);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + TypedBindingContextTypePageSetupTests.Locator));
	}

	[TestCase("new Label { BindingContext = {|#1:viewModel|} }.Set(Grid.RowProperty, 1).Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)", "Label")]
	[TestCase("new Card { BindingContext = {|#1:viewModel|} }.Set(Card.HeadingProperty, \"a\").Bind(Card.HeadingProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)", "Card")]
	public async Task Bind_AfterSetOfMauiOrOwnProperty_ReportsError(string view, string viewType)
	{
		// Arrange
		var code = $$"""
			class Views
			{
				View Create(PersonViewModel viewModel) => {{view}};
			}

			class Card : ContentView
			{
				public static readonly BindableProperty HeadingProperty = BindableProperty.Create("Heading", typeof(string), typeof(Card));
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", $"set on this {viewType}"));
	}

	[TestCase("ContentPage", "this.Padding(12).Content(LABEL);")]
	[TestCase("VerticalStackLayout", "this.Children(new Button(), LABEL);")]
	public async Task CodeFix_BindInPageMethod_ChangesGetterToTheContextType(string baseType, string statement)
	{
		// Arrange
		var code = CreateView("{|#1:viewModel|}", wrongLabel);
		var fixedCode = CreateView("viewModel", "new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)");

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonView constructor"), CreateSource(fixedCode));

		string CreateView(string context, string label)
			=> $$"""
				class PersonView : {{baseType}}
				{
					public PersonView(PersonViewModel viewModel)
					{
						BindingContext = {{context}};
						{{statement.Replace("LABEL", label, StringComparison.Ordinal)}}
					}
				}
				""";
	}

	static string CreatePage(string statements, string label)
		=> $$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					{{statements.Replace("LABEL", label, StringComparison.Ordinal)}}
				}
			}
			""";
}