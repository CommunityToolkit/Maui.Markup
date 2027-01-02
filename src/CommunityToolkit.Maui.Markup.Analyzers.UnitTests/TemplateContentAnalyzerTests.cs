using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TemplateContentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TemplateContentCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TemplateContentSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TemplateContentAnalyzerTests
{
	[Test]
	public void DiagnosticId_IsMCTM014AndAnError()
	{
		// Act
		var rules = new TemplateContentAnalyzer().SupportedDiagnostics;

		// Assert
		Assert.That(rules.Select(static rule => (rule.Id, rule.DefaultSeverity)), Is.All.EqualTo(("MCTM014", DiagnosticSeverity.Error)));
	}

	[TestCase("people.ItemTemplate(() => new {|#0:PersonPage|}());", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(() => new {|#0:PersonPage|} { Title = \"A\" }.Padding(4));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(() => { var row = new PersonCell(); return {|#0:row|}; });", "ItemTemplate", "PersonCell")]
	[TestCase("people.ItemTemplate(() => { if (isCompact) { return new PersonRow(); } return new {|#0:PersonPage|}(); });", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate({|#0:CreatePersonPage|});", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(() => isCompact ? new PersonRow() : new {|#0:PersonCell|}());", "ItemTemplate", "PersonCell")]
	[TestCase("people.ItemTemplate(() => isCompact switch { true => new PersonRow(), _ => (new {|#0:PersonPage|}()) });", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(() => {|#0:CreatePersonPage()|});", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate({|#0:CreateTemplate|});", "ItemTemplate", "DataTemplate")]
	[TestCase("people.ItemTemplate(() => new {|#0:DataTemplate|}(() => new PersonRow()));", "ItemTemplate", "DataTemplate")]
	[TestCase("people.ItemTemplate(() => {|#0:\"A person\"|});", "ItemTemplate", "string")]
	[TestCase("people.ItemTemplate(new DataTemplate(() => new {|#0:PersonPage|}()));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof({|#0:PersonPage|})));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate({|#0:CreatePersonPage|}));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate<{|#0:PersonPage|}>());", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new(() => new {|#0:PersonPage|}()));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate((new DataTemplate((() => (new {|#0:PersonPage|}())))));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate(delegate { return new {|#0:PersonPage|}(); }));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Animal>().Case<Cat>(() => new {|#0:PersonPage|}()).Default(() => new PersonRow()));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Animal>().When(animal => animal is Cat, () => new {|#0:PersonPage|}()));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Animal>().When(loadTemplate: () => new {|#0:PersonPage|}(), isMatch: animal => animal is Cat));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Animal>().Default(() => new {|#0:PersonPage|}()));", "ItemTemplate", "PersonPage")]
	[TestCase("people?.ItemTemplate(() => new {|#0:PersonPage|}());", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => new DataTemplate(() => new {|#0:PersonPage|}()));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => { if (animal is Cat) { return storedTemplate; } return new DataTemplate(typeof({|#0:PersonPage|})); });", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => animal is Cat ? storedTemplate : new(() => new {|#0:PersonPage|}()));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => animal switch { Cat => storedTemplate, _ => (new DataTemplate<{|#0:PersonPage|}>()) });", "ItemTemplate", "PersonPage")]
	[TestCase("ItemsViewExtensions.ItemTemplate(people, () => new {|#0:PersonPage|}());", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate = new DataTemplate(() => new {|#0:PersonPage|}());", "ItemTemplate", "PersonPage")]
	[TestCase("Content = new CollectionView { ItemTemplate = new(typeof({|#0:PersonPage|})) };", "ItemTemplate", "PersonPage")]
	[TestCase("Content = new CarouselView().ItemTemplate(() => new {|#0:PersonPage|}());", "ItemTemplate", "PersonPage")]
	[TestCase("people.HeaderTemplate(() => new {|#0:PersonCell|}());", "HeaderTemplate", "PersonCell")]
	[TestCase("people.FooterTemplate(() => new {|#0:PersonCell|}());", "FooterTemplate", "PersonCell")]
	[TestCase("people.GroupHeaderTemplate(() => new {|#0:PersonCell|}());", "GroupHeaderTemplate", "PersonCell")]
	[TestCase("people.GroupFooterTemplate(() => new {|#0:PersonCell|}());", "GroupFooterTemplate", "PersonCell")]
	[TestCase("people.EmptyViewTemplate(() => new {|#0:PersonCell|}());", "EmptyViewTemplate", "PersonCell")]
	[TestCase("Content = new IndicatorView().IndicatorTemplate(() => new {|#0:PersonCell|}());", "IndicatorTemplate", "PersonCell")]
	[TestCase("people.ItemTemplate(new DataTemplate<{|#0:PersonPage|}>().Set(Page.TitleProperty, \"A\"));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof({|#0:PersonPage|})).Bind(Page.TitleProperty, new Binding(\"Name\")));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate(() => new {|#0:PersonPage|}()).Set(Page.TitleProperty, \"A\").Bind(Page.IconImageSourceProperty, new Binding(\"Icon\")));", "ItemTemplate", "PersonPage")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => animal is Cat ? storedTemplate : new DataTemplate<{|#0:PersonPage|}>().Set(Page.TitleProperty, \"A\"));", "ItemTemplate", "PersonPage")]
	[TestCase("Content = new ContentView().ControlTemplate(() => new {|#0:PersonPage|}());", "ControlTemplate", "PersonPage")]
	[TestCase("this.ControlTemplate(() => new {|#0:PersonPage|}());", "ControlTemplate", "PersonPage")]
	[TestCase("ControlTemplate = new ControlTemplate(typeof({|#0:PersonPage|}));", "ControlTemplate", "PersonPage")]
	[TestCase("stack.ItemTemplate(() => new {|#0:PersonCell|}());", "ItemTemplate", "PersonCell")]
	[TestCase("stack.EmptyViewTemplate(() => new {|#0:PersonCell|}());", "EmptyViewTemplate", "PersonCell")]
	[TestCase("stack.ItemTemplateSelector(new TemplateSelector<Animal>().Default(() => new {|#0:PersonCell|}()));", "ItemTemplateSelector", "PersonCell")]
	[TestCase("BindableLayout.SetItemTemplate(stack, new DataTemplate(() => new {|#0:PersonCell|}()));", "ItemTemplate", "PersonCell")]
	[TestCase("Shell.SetItemTemplate(this, new DataTemplate(() => new {|#0:PersonCell|}()));", "ItemTemplate", "PersonCell")]
	[TestCase("Shell.SetMenuItemTemplate(this, new DataTemplate(() => new {|#0:PersonCell|}()));", "MenuItemTemplate", "PersonCell")]
	[TestCase("this.ShellItemTemplate(() => new {|#0:PersonCell|}());", "ItemTemplate", "PersonCell")]
	[TestCase("this.ShellMenuItemTemplate(new DataTemplate(typeof({|#0:PersonCell|})));", "MenuItemTemplate", "PersonCell")]
	[TestCase("new Shell().ItemTemplate(() => new {|#0:PersonCell|}());", "ItemTemplate", "PersonCell")]
	[TestCase("new Shell().FlyoutHeaderTemplate(() => new {|#0:PersonPage|}());", "FlyoutHeaderTemplate", "PersonPage")]
	[TestCase("new SearchHandler().ItemTemplate(() => new {|#0:PersonCell|}());", "ItemTemplate", "PersonCell")]
	[TestCase("_ = new Shell { FlyoutHeaderTemplate = new DataTemplate(typeof({|#0:PersonPage|})) };", "FlyoutHeaderTemplate", "PersonPage")]
	[TestCase("_ = new Shell { FlyoutFooterTemplate = new DataTemplate(typeof({|#0:PersonPage|})) };", "FlyoutFooterTemplate", "PersonPage")]
	[TestCase("_ = new Shell { FlyoutContentTemplate = new DataTemplate(typeof({|#0:PersonPage|})) };", "FlyoutContentTemplate", "PersonPage")]
	[TestCase("_ = new SearchHandler { ItemTemplate = new DataTemplate(typeof({|#0:PersonCell|})) };", "ItemTemplate", "PersonCell")]
	public async Task Template_CreatesNoView_ReportsError(string statement, string propertyName, string createdType)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement), Diagnostic().WithLocation(0).WithArguments(propertyName, "View", createdType));
	}

	[TestCase("_ = new ShellContent { ContentTemplate = new DataTemplate(typeof({|#0:PersonRow|})) };", "ContentTemplate", "PersonRow")]
	[TestCase("_ = new ShellContent { ContentTemplate = new DataTemplate<{|#0:PersonRow|}>() };", "ContentTemplate", "PersonRow")]
	[TestCase("_ = new TabbedPage { ItemTemplate = new DataTemplate(() => new {|#0:PersonRow|}()) };", "ItemTemplate", "PersonRow")]
	[TestCase("new TabbedPage().ItemTemplate(() => new {|#0:PersonRow|}());", "ItemTemplate", "PersonRow")]
	[TestCase("new ShellContent().ContentTemplate(() => new {|#0:PersonRow|}());", "ContentTemplate", "PersonRow")]
	public async Task Template_CreatesNoPage_ReportsError(string statement, string propertyName, string createdType)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement), Diagnostic().WithLocation(0).WithArguments(propertyName, "Page", createdType));
	}

	[Test]
	public async Task Template_CreatesNoPageThroughAnAliasOfTheTemplate_ReportsError()
	{
		// Arrange
		const string statement = "_ = new ShellContent { ContentTemplate = new {|#0:RowTemplate|}() };";
		var source = CreatePage(statement).Replace("using Microsoft.Maui.Controls;", "using Microsoft.Maui.Controls;\nusing RowTemplate = CommunityToolkit.Maui.Markup.DataTemplate<Sample.PersonRow>;", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAnalyzerAsync(source, Diagnostic().WithLocation(0).WithArguments("ContentTemplate", "Page", "PersonRow"));
	}

	[Test]
	public async Task ItemTemplateOfListView_CreatesNoCell_ReportsError()
	{
		// Arrange
		const string statement = "_ = new ListView { ItemTemplate = new DataTemplate(() => new {|#0:PersonRow|}()) };";

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement), Diagnostic().WithLocation(0).WithArguments("ItemTemplate", "Cell", "PersonRow"));
	}

	[TestCase("stack.ItemTemplate({|#0:new TemplateSelector<Animal>().Default(() => new PersonRow())|});")]
	[TestCase("stack.ItemTemplate({|#0:personTemplateSelector|});")]
	[TestCase("BindableLayout.SetItemTemplate(stack, {|#0:personTemplateSelector|});")]
	public async Task ItemTemplateOfLayout_IsSelector_ReportsError(string statement)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[1]).WithLocation(0);

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement), expected);
	}

	[TestCase("people.Header({|#0:() => new Label()|});", "Header")]
	[TestCase("people.Footer({|#0:() => { return new Label(); }|});", "Footer")]
	[TestCase("people.EmptyView({|#0:() => \"Nobody\"|});", "EmptyView")]
	[TestCase("_ = new CollectionView { Header = {|#0:() => new Label()|} };", "Header")]
	[TestCase("people.Header({|#0:PeoplePage.CreateView|});", "Header")]
	[TestCase("stack.EmptyView({|#0:() => new Label()|});", "EmptyView")]
	[TestCase("BindableLayout.SetEmptyView(stack, {|#0:() => new Label()|});", "EmptyView")]
	[TestCase("people.Header({|#0:new DataTemplate(() => new Label())|});", "Header")]
	[TestCase("people.Footer({|#0:storedTemplate|});", "Footer")]
	[TestCase("people.EmptyView({|#0:new DataTemplate<Label>()|});", "EmptyView")]
	[TestCase("people.Header({|#0:CreateTemplate()|});", "Header")]
	[TestCase("people.Header({|#0:personTemplateSelector|});", "Header")]
	[TestCase("_ = new CollectionView { Footer = {|#0:storedTemplate|} };", "Footer")]
	[TestCase("stack.EmptyView({|#0:storedTemplate|});", "EmptyView")]
	[TestCase("BindableLayout.SetEmptyView(stack, {|#0:storedTemplate|});", "EmptyView")]
	public async Task ValueProperty_GetsFunctionOrTemplate_ReportsError(string statement, string propertyName)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[2]).WithLocation(0).WithArguments(propertyName);

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement), expected);
	}

	[TestCase("people.Header(new Label()).Footer(\"The end\").EmptyView(CreateView());")]
	[TestCase("people.Header(createRow()).Footer(isCompact).EmptyView(null);")]
	[TestCase("stack.EmptyView(new BoxView()); people.Header(new Label { Text = \"A\" });")]
	[TestCase("people.Header(createRow).Footer(CreateView().Margin(4)).EmptyView(storedTemplate.ToString());")]
	[TestCase("people.HeaderTemplate(storedTemplate).Header(new DataTemplate<Label>().CreateContent()); _ = new ListView { Header = storedTemplate };")]
	[TestCase("people.ItemTemplate(() => new PersonRow()).HeaderTemplate(() => new Label()).FooterTemplate(CreateRow).EmptyViewTemplate(CreateView);")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof(PersonRow))).GroupHeaderTemplate(new DataTemplate<PersonRow>()).GroupFooterTemplate(new(CreateRow));")]
	[TestCase("people.ItemTemplate(CreateAnything).HeaderTemplate(createRow).FooterTemplate(() => createRow()).EmptyViewTemplate(() => isCompact ? new PersonRow() : new Label());")]
	[TestCase("people.ItemTemplate(storedTemplate).HeaderTemplate(CreateTemplate()).FooterTemplate(new PersonTemplate());")]
	[TestCase("people.ItemTemplate(new DataTemplate<PersonRow>().Set(VisualElement.HeightRequestProperty, 40d).Bind(SemanticProperties.DescriptionProperty, new Binding(\"Name\"))).HeaderTemplate(new DataTemplate(() => new Label()).Set(Label.TextProperty, \"A\"));")]
	[TestCase("people.ItemTemplate(null).HeaderTemplate(null).FooterTemplate(default(DataTemplate));")]
	[TestCase("people.ItemTemplate(personTemplateSelector).HeaderTemplate(new PersonTemplateSelector());")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Animal>().Case<Cat>(() => new PersonRow()).When(animal => animal is Cat, () => new Label()).Default(() => new Label()));")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Animal>().When(loadTemplate: () => new PersonRow(), isMatch: animal => animal is Cat));")]
	[TestCase("people.ItemTemplate(new FuncDataTemplateSelector<Animal>(animal => storedTemplate));")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => storedTemplate);")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => CreateTemplate()).ItemTemplateSelector((Animal animal) => new DataTemplate(() => new PersonRow()));")]
	[TestCase("people.ItemTemplateSelector<CollectionView, Animal>(animal => animal is Cat ? new PersonTemplate() : new DataTemplate(CreateRow));")]
	[TestCase("people.ItemTemplate(() => { Func<object> createPage = () => { return new PersonPage(); }; return new PersonRow(); });")]
	[TestCase("stack.ItemTemplate(() => new PersonRow()).ItemTemplateSelector(personTemplateSelector).EmptyViewTemplate(() => new Label());")]
	[TestCase("Content = new ContentView().ControlTemplate(() => new PersonRow()); this.ControlTemplate(new ControlTemplate(() => new ContentPresenter()));")]
	[TestCase("_ = new ShellContent { ContentTemplate = new DataTemplate(typeof(PersonPage)) }; _ = new ShellContent { ContentTemplate = new DataTemplate(CreatePersonPage) };")]
	[TestCase("_ = new TabbedPage { ItemTemplate = new DataTemplate(() => new PersonPage()) };")]
	[TestCase("new TabbedPage().ItemTemplate(() => new PersonPage());")]
	[TestCase("_ = new ListView { ItemTemplate = new DataTemplate(typeof(PersonCell)) };")]
	[TestCase("_ = new Shell { ItemTemplate = new DataTemplate(typeof(PersonRow)), MenuItemTemplate = new DataTemplate(typeof(PersonRow)), FlyoutHeaderTemplate = new DataTemplate(typeof(PersonRow)), FlyoutFooterTemplate = new DataTemplate(typeof(PersonRow)), FlyoutContentTemplate = new DataTemplate(typeof(PersonRow)) };")]
	[TestCase("Shell.SetItemTemplate(this, new DataTemplate(() => new PersonRow())); Shell.SetMenuItemTemplate(this, new DataTemplate(() => new PersonRow())); _ = new SearchHandler { ItemTemplate = new DataTemplate(typeof(PersonRow)) };")]
	[TestCase("_ = new DataTemplate(() => new PersonPage());")]
	[TestCase("people.ItemTemplate(() => throw new NotSupportedException());")]
	[TestCase("people.ItemTemplate(CreateObjectFactory()).HeaderTemplate(new DataTemplate(CreateObjectFactory())).FooterTemplate(new DataTemplate(CreateObjectFactory())); this.ControlTemplate(new ControlTemplate(CreateObjectFactory()));")]
	[TestCase("people.ItemTemplate(CreateViewFactory()).HeaderTemplate(new DataTemplate(CreateViewFactory()));")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Animal>().When(animal => animal is Cat, CreateObjectFactory()).Default(CreateViewFactory()));")]
	[TestCase("_ = new ShellContent { ContentTemplate = new DataTemplate(CreateObjectFactory()) }; _ = new ShellContent { ContentTemplate = new DataTemplate(CreateViewFactory()) };")]
	[TestCase("stack.ItemTemplate(CreateViewFactory()).EmptyViewTemplate(CreateObjectFactory()); this.ControlTemplate(CreateViewFactory());")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof(PersonCell)).ToViewTemplate());")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof(PersonCell)).Set(VisualElement.HeightRequestProperty, 40d).ToViewTemplate());")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof(PersonCell)).ToViewTemplate().Set(VisualElement.HeightRequestProperty, 40d));")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof(PersonCell)).ToViewTemplate().Bind(SemanticProperties.DescriptionProperty, new Binding(\"Name\")));")]
	public async Task Template_CreatesRightTypeOrUnknownType_ReportsNothing(string statement)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement));
	}

	// The package with the base page isn't restored yet
	[Test]
	public async Task Template_CreatesTypeWithUnknownBaseType_ReportsNothing()
	{
		// Arrange
		const string statement = "_ = new ShellContent { ContentTemplate = new DataTemplate(typeof(HomePage)) }; people.ItemTemplate(() => new HomePage());";
		const string homePage = "class HomePage : {|CS0246:MissingPage|} { }";

		// Act & Assert
		await VerifyAnalyzerAsync(string.Concat(CreatePage(statement), homePage));
	}
}