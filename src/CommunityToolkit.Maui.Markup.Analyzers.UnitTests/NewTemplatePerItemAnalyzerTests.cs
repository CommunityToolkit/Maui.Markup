using Microsoft.CodeAnalysis;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NewTemplatePerItemAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NewTemplatePerItemCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.NewTemplatePerItemSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class NewTemplatePerItemAnalyzerTests
{
	const string message = "This lambda creates a new DataTemplate each time the list asks for one, so the list can't reuse its rows. Keep the templates in fields, or use TemplateSelector<Person>.";

	[Test]
	public void DiagnosticId_IsMCTM016AndAWarning()
	{
		// Act
		var rules = new NewTemplatePerItemAnalyzer().SupportedDiagnostics;

		// Assert
		Assert.That(rules.Select(static rule => (rule.Id, rule.DefaultSeverity, rule.Category, rule.HelpLinkUri)), Is.EqualTo(new[] { ("MCTM016", DiagnosticSeverity.Warning, "Usage", "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm016") }));
	}

	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}(() => new OnlineRow()));")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}(typeof(OnlineRow)));")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}(CreateRow));")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate<OnlineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => {|#0:new(() => new OnlineRow())|});")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:RowTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => ((new {|#0:DataTemplate|}())));")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|} { LoadTemplate = () => new OnlineRow() });")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}(() => new OnlineRow()).Set(VisualElement.HeightRequestProperty, 40d).Bind(SemanticProperties.DescriptionProperty, new Binding(\"Name\")));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}().Bind(SemanticProperties.DescriptionProperty, new Binding(\"Name\")));")]
	[TestCase("people.ItemTemplate(new FuncDataTemplateSelector<Person>(person => new {|#0:DataTemplate<OnlineRow>|}().Set(VisualElement.HeightRequestProperty, 40d)));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? new {|#0:DataTemplate<OnlineRow>|}() : new {|#1:RowTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person switch { { IsOnline: true } => new {|#0:DataTemplate|}(), _ => person.IsAway ? storedTemplate : new {|#1:DataTemplate<AwayRow>|}() });")]
	[TestCase("people.ItemTemplateSelector((Person person) => { if (person.IsOnline) { return new {|#0:DataTemplate|}(); } return new {|#1:DataTemplate|}(); });")]
	[TestCase("people.ItemTemplateSelector((Person person) => { if (person.IsOnline) { return storedTemplate; } return {|#0:new()|}; });")]
	[TestCase("people.ItemTemplateSelector(delegate (Person person) { return new {|#0:DataTemplate|}(); });")]
	[TestCase("people.ItemTemplateSelector(((Person person) => new {|#0:DataTemplate|}()));")]
	[TestCase("people.ItemTemplateSelector(selectTemplate: (Person person) => new {|#0:DataTemplate|}());")]
	[TestCase("people?.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}());")]
	[TestCase("people.ItemTemplateSelector<CollectionView, Person>(person => new {|#0:DataTemplate|}());")]
	[TestCase("ItemsViewExtensions.ItemTemplateSelector(people, (Person person) => new {|#0:DataTemplate|}());")]
	[TestCase("people.ItemTemplate(new FuncDataTemplateSelector<Person>(person => new {|#0:DataTemplate|}()));")]
	[TestCase("people.ItemTemplate(new FuncDataTemplateSelector<Person>((person, container) => new {|#0:DataTemplate|}()));")]
	[TestCase("people.ItemTemplate(new CommunityToolkit.Maui.Markup.FuncDataTemplateSelector<Person>(person => new {|#0:DataTemplate|}()));")]
	[TestCase("FuncDataTemplateSelector<Person> selector = new(person => new {|#0:DataTemplate|}());")]
	[TestCase("FuncDataTemplateSelector<Person> selector = new((person, container) => person.IsOnline ? storedTemplate : {|#0:new()|});")]
	[TestCase("stack.ItemTemplateSelector(new FuncDataTemplateSelector<Person>(person => new {|#0:DataTemplate|}()));")]
	public async Task SelectorLambda_CreatesItsTemplate_ReportsWarning(string statement)
	{
		// Arrange
		var expected = Diagnostic().WithLocation(0).WithMessage(message);
		if (statement.Contains("{|#1:", StringComparison.Ordinal))
		{
			expected = expected.WithLocation(1);
		}

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement), expected);
	}

	[TestCase("people.ItemTemplateSelector((Person person) => storedTemplate);")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? sharedTemplate : GettableTemplate);")]
	[TestCase("var local = new DataTemplate(); people.ItemTemplateSelector((Person person) => local);")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.Template);")]
	[TestCase("people.ItemTemplateSelector((Person person) => CreatingTemplate);")]
	[TestCase("people.ItemTemplateSelector((Person person) => CreateTemplate());")]
	[TestCase("Func<Person, DataTemplate> select = person => new DataTemplate(); people.ItemTemplateSelector(select);")]
	[TestCase("people.ItemTemplateSelector((Person person) => cachedTemplate ??= new DataTemplate(() => new OnlineRow()));")]
	[TestCase("people.ItemTemplateSelector((Person person) => cachedTemplate ?? new DataTemplate(() => new OnlineRow()));")]
	[TestCase("people.ItemTemplateSelector((Person person) => templates[person.IsOnline]);")]
	[TestCase("people.ItemTemplateSelector((Person person) => templates.TryGetValue(person.IsOnline, out var found) ? found : storedTemplate);")]
	[TestCase("people.ItemTemplateSelector((Person person) => { var template = new DataTemplate(); templates[person.IsOnline] = template; return template; });")]
	[TestCase("people.ItemTemplateSelector((Person person) => { DataTemplate Create() { return new DataTemplate(); } return Create(); });")]
	[TestCase("people.ItemTemplateSelector((Person person) => new DataTemplate().Keep());")]
	[TestCase("people.ItemTemplateSelector((Person person) => storedTemplate.Set(VisualElement.HeightRequestProperty, 40d));")]
	// Assign and Invoke can store the template
	[TestCase("DataTemplate? created = null; people.ItemTemplateSelector((Person person) => created is null ? new DataTemplate().Assign(out created) : created);")]
	[TestCase("people.ItemTemplateSelector((Person person) => new DataTemplate().Invoke(template => templates[person.IsOnline] = template));")]
	[TestCase("people.ItemTemplateSelector((Person person) => (new DataTemplate()).Invoke(template => cachedTemplate = template).Assign(out DataTemplate created));")]
	[TestCase("people.ItemTemplateSelector((Person person) => new RowSelector());")]
	[TestCase("people.ItemTemplateSelector((Person person) => throw new NotSupportedException());")]
	[TestCase("people.ItemTemplate(new FuncDataTemplateSelector<Person>(person => storedTemplate));")]
	[TestCase("people.ItemTemplate(new FuncDataTemplateSelector<Person>((person, container) => container is CollectionView ? storedTemplate : sharedTemplate));")]
	[TestCase("FuncDataTemplateSelector<Person> selector = new(person => storedTemplate);")]
	[TestCase("people.ItemTemplate(() => new OnlineRow());")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Person>().When(person => person.IsOnline, () => new OnlineRow()).Default(new DataTemplate()));")]
	[TestCase("Func<Person, DataTemplate> select = new(person => new DataTemplate());")]
	// The docs give this for a template that shows a value of the item
	[TestCase("new CollectionView().ItemTemplate(() => new Label().Bind(Label.TextProperty, static (Person person) => person.Name));")]
	public async Task SelectorLambda_DoesNotCreateItsTemplate_ReportsNothing(string statement)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement));
	}

	// Real apps' own selector classes keep their templates in fields, so they are left alone
	[Test]
	public async Task OwnSelectorClass_CreatesItsTemplate_ReportsNothing()
	{
		// Arrange
		const string statement = "people.ItemTemplate(new RowSelector()).ItemTemplate(new OwnSelector(person => new DataTemplate()));";
		const string members = "class OwnSelector(Func<Person, DataTemplate> select) : DataTemplateSelector { protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => select((Person)item); public void ItemTemplateSelector(Func<Person, DataTemplate> create) { } public void Use() => ItemTemplateSelector(person => new DataTemplate()); }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement, members));
	}

	[Test]
	public async Task OwnSelectorClass_WithTargetTypedNew_ReportsNothing()
	{
		// Arrange
		const string statement = "OwnSelector selector = new(person => new DataTemplate());";
		const string members = "class OwnSelector(Func<Person, DataTemplate> select) : DataTemplateSelector { protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => select((Person)item); }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statement, members));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task SelectorLambda_TurkishOrAzerbaijani_KeepsTheNames(string cultureName)
	{
		// Arrange
		using var culture = new TypedBindingContextTypeCultureTests.CultureScope(cultureName);

		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}());"), Diagnostic().WithLocation(0).WithMessage(message));
	}

	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new DataTemplate(() => new {|#0:PersonPage|}()));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? new DataTemplate(typeof({|#0:PersonPage|})) : storedTemplate);")]
	[TestCase("people.ItemTemplate(new TemplateSelector<Person>().When(person => person.IsOnline, storedTemplate).Default(() => new {|#0:PersonPage|}()));")]
	public async Task WrongPageType_InSelectorAndFixedCode_StillReportsMCTM014(string statement)
	{
		// Arrange
		var expected = CSharpCodeFixVerifier<TemplateContentAnalyzer, TemplateContentCodeFixProvider>.Diagnostic().WithLocation(0).WithArguments("ItemTemplate", "View", "PersonPage");

		// Act & Assert
		await CSharpCodeFixVerifier<TemplateContentAnalyzer, TemplateContentCodeFixProvider>.VerifyAnalyzerAsync(CreatePage(statement), expected);
	}

	[TestCase("new CollectionView().{|#1:ItemTemplateSelector|}((StoryModel story) => story.Title is \"A\" ? new DataTemplate(() => new Label()) : new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)))", "an item that ItemTemplateSelector matches")]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<StoryModel>().{|#1:When|}(story => story.Title is \"A\", () => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)).Default(() => new Label()))", "an item that When matches")]
	public async Task WrongBindingType_InSelectorAndFixedCode_StillReportsMCTM001(string view, string origin)
	{
		// Arrange
		var source = TestSources.CreateSource($$"""class Controls { public static object Create() => {{view}}; }""");
		var expected = TestSources.CreateExpectedDiagnostic("PersonViewModel", "StoryModel", origin);

		// Act & Assert
		await CSharpCodeFixVerifier<TypedBindingContextTypeAnalyzer, TypedBindingContextTypeCodeFixProvider>.VerifyAnalyzerAsync(source, expected);
	}
}