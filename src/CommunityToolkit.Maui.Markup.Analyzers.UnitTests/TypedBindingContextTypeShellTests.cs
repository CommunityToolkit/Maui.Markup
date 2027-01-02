using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// A title view is a logical child of its page, so a wrong BindingContext throws, as it does in the page's Content.
[TestFixture]
public class TypedBindingContextTypeShellTests
{
	const string wrongLabel = "new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)";

	[TestCase("this.ShellTitleView(" + wrongLabel + ");")]
	[TestCase("this.ShellTitleView(new HorizontalStackLayout().Children(new Image(), " + wrongLabel + "));")]
	[TestCase("this.ShellSearchHandler(new SearchHandler().Placeholder(\"Search\")).ShellTitleView(" + wrongLabel + ").ShellNavBarIsVisible(true);")]
	public async Task Bind_InsideTitleViewOfPage_ReportsPageContext(string statement)
	{
		// Arrange
		var code = $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					{{statement}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	// Only another title view takes a title view away, so the page's Content doesn't matter
	[TestCase("BindingContext = {|#1:person|}; Content = new Grid(); this.ShellTitleView(LABEL);")]
	[TestCase("BindingContext = {|#1:person|}; this.Content(new Grid()); this.ShellTitleView(LABEL);")]
	[TestCase("BindingContext = {|#1:person|}; this.Content(new Grid()).ShellTitleView(LABEL);")]
	[TestCase("BindingContext = {|#1:person|}; this.ShellTitleView(LABEL).Content(new Grid());")]
	[TestCase("this.ShellTitleView(LABEL); Content = new Grid(); BindingContext = {|#1:person|};")]
	[TestCase("this.ShellTitleView(LABEL); this.Content(new Grid()); BindingContext = {|#1:person|};")]
	[TestCase("this.ShellTitleView(LABEL).Content(new Grid()); BindingContext = {|#1:person|};")]
	[TestCase("this.Content(new Grid()).ShellTitleView(LABEL); BindingContext = {|#1:person|};")]
	// The binding throws before another title view replaces it, and an earlier one is replaced
	[TestCase("BindingContext = {|#1:person|}; this.ShellTitleView(LABEL); this.ShellTitleView(null);")]
	[TestCase("BindingContext = {|#1:person|}; this.ShellTitleView(LABEL).ShellTitleView(null);")]
	[TestCase("BindingContext = {|#1:person|}; this.ShellTitleView(new Label()); this.ShellTitleView(LABEL);")]
	[TestCase("BindingContext = {|#1:person|}; this.ShellTitleView(new Label()).ShellTitleView(LABEL);")]
	[TestCase("this.ShellTitleView(new Label()); this.ShellTitleView(LABEL); BindingContext = {|#1:person|};")]
	[TestCase("this.ShellTitleView(new Label()).ShellTitleView(LABEL); BindingContext = {|#1:person|};")]
	public async Task Bind_InsideTitleViewThatStaysUntilItGetsTheContext_ReportsPageContext(string statements)
	{
		// Arrange
		var code = $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					{{statements.Replace("LABEL", wrongLabel, StringComparison.Ordinal)}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[TestCase("this.ShellTitleView(LABEL); this.ShellTitleView(null);")]
	[TestCase("this.ShellTitleView(LABEL).ShellTitleView(null);")]
	[TestCase("this.ShellTitleView(LABEL).Padding(12).ShellTitleView(new Label());")]
	[TestCase("this.ShellTitleView(LABEL).Content(CreateContentWithTitle());")]
	[TestCase("this.ShellTitleView(LABEL); Shell.SetTitleView(this, null);")]
	[TestCase("this.ShellTitleView(LABEL); SetValue(Shell.TitleViewProperty, null);")]
	[TestCase("this.ShellTitleView(LABEL); ShowTitle();")]
	public async Task Bind_InsideTitleViewReplacedBeforeThePageGetsTheContext_ReportsNothing(string statements)
	{
		// Arrange
		var code = $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					{{statements.Replace("LABEL", wrongLabel.Replace("{|#0:CompanyViewModel|}", "CompanyViewModel", StringComparison.Ordinal), StringComparison.Ordinal)}}
					BindingContext = person;
				}

				void ShowTitle() => this.ShellTitleView(new Label());

					View CreateContentWithTitle()
					{
						ShowTitle();
						return new Grid();
					}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_InsideTitleViewOfPageWithContextFromBasePage_ReportsItAfterContent()
	{
		// Arrange
		const string code = """
			class BasePage : ContentPage
			{
				public BasePage(PersonViewModel person) => BindingContext = person;
			}

			class PersonPage : BasePage
			{
				public PersonPage(PersonViewModel person) : base({|#1:person|})
				{
					Content = new Grid();
					this.ShellTitleView(new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name));
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_InsideTitleViewOfNewPage_ReportsPageContext()
	{
		// Arrange
		const string code = "class Pages { ContentPage Create(PersonViewModel person) => new ContentPage { BindingContext = {|#1:person|} }.ShellTitleView(" + wrongLabel + "); }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "inherited from the ContentPage"));
	}

	// Each binding here reads the context that .NET MAUI gives it at run time. The last two never get a value, but they don't throw, as the message of MCTM001 says.
	[TestCase("this.ShellSearchHandler(new SearchHandler().Bind(SearchHandler.QueryProperty, static (PersonViewModel vm) => vm.Name, static (PersonViewModel vm, string? text) => vm.Name = text ?? string.Empty));")]
	[TestCase("this.ShellBackButtonBehavior(new BackButtonBehavior().Bind(BackButtonBehavior.CommandProperty, static (PersonViewModel vm) => vm.SaveCommand));")]
	[TestCase("this.ShellTitleView(new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name));")]
	[TestCase("this.ShellSearchHandler(new SearchHandler { BindingContext = company }.Bind(SearchHandler.QueryProperty, static (CompanyViewModel vm) => vm.Name));")]
	[TestCase("this.ShellSearchHandler(new SearchHandler().BindingContext(company).Bind(SearchHandler.QueryProperty, static (CompanyViewModel vm) => vm.Name));")]
	[TestCase("this.ShellSearchHandler(new SearchHandler().Bind(SearchHandler.QueryProperty, static (CompanyViewModel vm) => vm.Name).BindingContext(company));")]
	[TestCase("this.ShellSearchHandler(new SearchHandler().Bind(SearchHandler.QueryProperty, static (CompanyViewModel vm) => vm.Name, source: company));")]
	[TestCase("this.ShellTitleView(new HorizontalStackLayout { BindingContext = company }.Children(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)));")]
	[TestCase("this.ShellSearchHandler(new SearchHandler().ItemsSource(person.Stories).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))));")]
	[TestCase("this.ShellSearchHandler(new SearchHandler().Bind(SearchHandler.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))));")]
	[TestCase("this.ShellTitleView(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).BindingContext(company)).ShellSearchHandler(new SearchHandler().Placeholder(\"Search\"));")]
	[TestCase("this.ShellTitleView(null).ShellSearchHandler(null).ShellBackButtonBehavior(null);")]
	[TestCase("this.ShellSearchHandler(new SearchHandler().Bind(SearchHandler.QueryProperty, static (CompanyViewModel vm) => vm.Name));")]
	[TestCase("this.ShellBackButtonBehavior(new BackButtonBehavior().Bind(BackButtonBehavior.CommandProperty, static (CompanyViewModel vm) => vm.SaveCommand));")]
	public async Task Bind_InsideShellSetterThatDoesNotThrow_ReportsNothing(string statement)
	{
		// Arrange
		var code = $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person, CompanyViewModel company)
				{
					BindingContext = person;
					{{statement}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// A page in a Shell usually gets its own view model later, and the templates of a Shell get its items
	[TestCase("this.Items(new TabBar().Items(new Tab().Bind(BaseShellItem.TitleProperty, static (PersonViewModel vm) => vm.Name).Items(new ShellContent().Content(new ContentPage { BindingContext = company }.Content(COMPANY)))));")]
	[TestCase("this.Items(new TabBar().Items(new ShellContent().Content(new ContentPage().Content(COMPANY)), new ContentPage().Content(COMPANY)));")]
	[TestCase("Items.Add(new TabBar().Items(new ContentPage().Content(COMPANY)));")]
	[TestCase("this.Items(new ShellContent { Content = new ContentPage { Content = COMPANY } });")]
	[TestCase("this.Items(new ShellContent().ContentTemplate(new DataTemplate(() => new ContentPage().Content(COMPANY))));")]
	[TestCase("this.Items(new ShellContent().QueryParameters(new ShellContentQueryParameter().Name(\"id\").Bind(ShellContentQueryParameter.ValueProperty, static (PersonViewModel vm) => vm.Name)));")]
	[TestCase("this.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (BaseShellItem item) => item.Title)));")]
	[TestCase("this.MenuItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (MenuItem item) => item.Text)));")]
	[TestCase("this.Items(new FlyoutItem().ShellItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (BaseShellItem item) => item.Title))));")]
	[TestCase("this.FlyoutHeader(new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name));")]
	[TestCase("this.FlyoutHeaderTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)));")]
	[TestCase("this.FlyoutHeader(company).FlyoutHeaderTemplate(new DataTemplate(() => COMPANY));")]
	[TestCase("this.FlyoutFooterTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (AppShell shell) => shell.Title)));")]
	[TestCase("this.FlyoutContentTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)));")]
	public async Task Bind_InsideItemsOrTemplatesOfShell_ReportsNothing(string statement)
	{
		// Arrange
		var code = $$"""
			class AppShell : Shell
			{
				public AppShell(PersonViewModel person, CompanyViewModel company)
				{
					BindingContext = person;
					{{statement.Replace("COMPANY", "new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)", StringComparison.Ordinal)}}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_PageGetsAnotherContextAfterShellSetter_ReportsNothing()
	{
		// Arrange
		const string code = """
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person, CompanyViewModel company)
				{
					BindingContext = person;
					this.ShellTitleView(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
					BindingContext = company;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
}