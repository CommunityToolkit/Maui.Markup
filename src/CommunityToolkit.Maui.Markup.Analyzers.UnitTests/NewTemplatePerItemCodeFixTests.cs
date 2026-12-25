using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NewTemplatePerItemAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NewTemplatePerItemCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.NewTemplatePerItemSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class NewTemplatePerItemCodeFixTests
{
	const string mistake = "people.ItemTemplateSelector((Person person) => person.IsOnline ? new {|#0:DataTemplate|}(() => new OnlineRow()) : new {|#1:DataTemplate|}(() => new OfflineRow()));";
	const string fixedMistake = "people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, () => new OnlineRow())\n\t\t\t.Default(() => new OfflineRow()));";

	[TestCase(mistake, fixedMistake)]
	[TestCase(
		"people.ItemTemplateSelector(static (Person person) => person.IsOnline ? new {|#0:DataTemplate|}(() => new OnlineRow()) : person.IsAway ? new {|#1:DataTemplate<AwayRow>|}() : sharedTemplate).Margin(4);",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(static person => person.IsOnline, () => new OnlineRow())\n\t\t\t.When(static person => person.IsAway, new DataTemplate<AwayRow>())\n\t\t\t.Default(sharedTemplate)).Margin(4);")]
	[TestCase(
		"people.ItemTemplateSelector((Person person) => { return (person.IsOnline) ? (new {|#0:DataTemplate|}(typeof(OnlineRow))) : {|#1:new(typeof(OfflineRow))|}; });",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, new DataTemplate(typeof(OnlineRow)))\n\t\t\t.Default(new DataTemplate(typeof(OfflineRow))));")]
	[TestCase(
		"people.ItemTemplateSelector((Person _) => isCompact ? new {|#0:DataTemplate|}(CreateRow) : {|#1:new(rows.Create)|});",
		null)]
	[TestCase(
		"people.ItemTemplateSelector((Person _) => isCompact ? new {|#0:DataTemplate|}(CreateRow) : {|#1:new(PeoplePage.CreateRow)|});",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(_ => isCompact, CreateRow)\n\t\t\t.Default(PeoplePage.CreateRow));")]
	[TestCase(
		"var local = new DataTemplate(); people.ItemTemplateSelector((Person person) => person.IsOnline ? local : person.IsAway ? this.storedTemplate : person.Name is null ? PeoplePage.sharedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"var local = new DataTemplate(); people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, local)\n\t\t\t.When(person => person.IsAway, this.storedTemplate)\n\t\t\t.When(person => person.Name is null, PeoplePage.sharedTemplate)\n\t\t\t.Default(() => new OfflineRow()));")]
	[TestCase(
		"people.ItemTemplateSelector(selectTemplate: (Person person) => person.IsOnline ? GettableTemplate : new {|#0:DataTemplate|}(delegate { return new OfflineRow(); }));",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, GettableTemplate)\n\t\t\t.Default(delegate { return new OfflineRow(); }));")]
	[TestCase(
		"people?.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"people?.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(() => new OfflineRow()));")]
	[TestCase(
		"people.ItemTemplateSelector<CollectionView, Person>(person => person is Admin { Title: \"A\" } ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person is Admin { Title: \"A\" }, storedTemplate)\n\t\t\t.Default(() => new OfflineRow()));")]
	[TestCase(
		"people.ItemTemplate(new FuncDataTemplateSelector<Person>(person => person.IsOnline ? new {|#0:DataTemplate|}(() => new OnlineRow()) : new {|#1:DataTemplate|}(() => new OfflineRow())));",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, () => new OnlineRow())\n\t\t\t.Default(() => new OfflineRow()));")]
	[TestCase(
		"DataTemplateSelector selector = new FuncDataTemplateSelector<Person>((Person person) => person.IsOnline ? storedTemplate : {|#0:new()|});",
		null)]
	[TestCase(
		"var selector = /* kept */ new FuncDataTemplateSelector<Person>(person => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow())); // and this",
		"var selector = /* kept */ new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(() => new OfflineRow()); // and this")]
	[TestCase(
		"DataTemplateSelector selector = new CommunityToolkit.Maui.Markup.FuncDataTemplateSelector<Person>(person => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"DataTemplateSelector selector = new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(() => new OfflineRow());")]
	[TestCase(
		"people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}() /* offline */);",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(new DataTemplate<OfflineRow>()) /* offline */);")]
	public async Task Fix_ConditionalExpression_UsesTemplateSelector(string statement, string? fixedStatement)
	{
		// Arrange
		var expected = CreateExpectedDiagnostic(statement);
		var source = CreatePage(statement);

		// Act & Assert
		await VerifyCodeFixAsync(source, expected, fixedStatement is null ? source : CreatePage(fixedStatement));
	}

	// What the lambda's parameter or a pattern variable holds is only there when an item is chosen
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? person.Template : new {|#0:DataTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new Label().Text(person.Name)));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person is Admin admin ? new {|#0:DataTemplate|}(() => new Label().Text(admin.Title)) : storedTemplate);")]
	[TestCase("people.ItemTemplateSelector((Person person) => person is not Admin admin ? storedTemplate : admin.Title is \"A\" ? sharedTemplate : new {|#0:DataTemplate|}());")]
	// The next condition needs what the one before it checked
	[TestCase("people.ItemTemplateSelector((Person person) => person.Name is null ? storedTemplate : person.Name.Length > 3 ? sharedTemplate : new {|#0:DataTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person switch { { IsOnline: true } => new {|#0:DataTemplate|}(), _ => storedTemplate });")]
	[TestCase("people.ItemTemplateSelector((Person person) => { var online = person.IsOnline; return online ? storedTemplate : new {|#0:DataTemplate|}(); });")]
	[TestCase("people.ItemTemplateSelector((Person person) => { if (person.IsOnline) { return new {|#0:DataTemplate|}(); } return storedTemplate; });")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}(() => new OnlineRow()));")]
	[TestCase("people.ItemTemplateSelector(delegate (Person person) { return person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(); });")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}().Assign(out DataTemplate created));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|} { LoadTemplate = () => new OfflineRow() });")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:RowTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(CreateTemplate().LoadTemplate));")]
	// Read once, these could give another template than when they are read for each item
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? changingTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? CreatingTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? CreateTemplate() : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("var local = storedTemplate; people.ItemTemplateSelector((Person person) => person.IsOnline ? local : new {|#0:DataTemplate<OfflineRow>|}()); local = sharedTemplate;")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? lateTemplate : new {|#0:DataTemplate<OfflineRow>|}()); lateTemplate = new DataTemplate();")]
	// A comment would get lost
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate /* online */ : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => { /* why */ return person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}(); });")]
	// TemplateSelector doesn't fit here
	[TestCase("FuncDataTemplateSelector<Person> selector = new(person => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("FuncDataTemplateSelector<Person> selector = new FuncDataTemplateSelector<Person>(person => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplate(new FuncDataTemplateSelector<Person>((person, container) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}()));")]
	public async Task Fix_ResultCouldDiffer_IsNotOffered(string statement)
	{
		// Arrange
		var expected = CreateExpectedDiagnostic(statement);
		var source = CreatePage(statement, "readonly DataTemplate lateTemplate = null!;");

		// Act & Assert
		await VerifyCodeFixAsync(source, expected, source);
	}

	[Test]
	public async Task Fix_MoreLines_KeepsTheIndentationAndTheComments()
	{
		// Arrange
		const string statement =
			"""
			Content = new CollectionView()
						// The rows
						.ItemTemplateSelector((Person person) => person.IsOnline
							? new {|#0:DataTemplate|}(() => new OnlineRow
							{
								// Green
								Padding = 4
							})
							: new {|#1:DataTemplate|}(() => new OfflineRow()
								.Padding(4)))
						.Margin(4);
			""";
		const string fixedStatement =
			"""
			Content = new CollectionView()
						// The rows
						.ItemTemplate(new TemplateSelector<Person>()
							.When(person => person.IsOnline, () => new OnlineRow
							{
								// Green
								Padding = 4
							})
							.Default(() => new OfflineRow()
								.Padding(4)))
						.Margin(4);
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), CreateExpectedDiagnostic(statement), CreatePage(fixedStatement));
	}

	[Test]
	public async Task FixAll_SeveralLambdasInOneDocument_FixesEachOfThem()
	{
		// Arrange
		const string second = "\n\t\tpeople.ItemTemplate(new FuncDataTemplateSelector<Person>(person => person.IsAway ? new {|#2:DataTemplate<AwayRow>|}() : storedTemplate));";
		const string fixedSecond = "\n\t\tpeople.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsAway, new DataTemplate<AwayRow>())\n\t\t\t.Default(storedTemplate));";
		var test = new CSharpCodeFixVerifier<NewTemplatePerItemAnalyzer, NewTemplatePerItemCodeFixProvider>.Test
		{
			TestCode = CreatePage(mistake + second),
			FixedCode = CreatePage(fixedMistake + fixedSecond),
			NumberOfFixAllIterations = 1
		};
		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithLocation(1).WithArguments("Person"));
		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(2).WithArguments("Person"));

		// Act & Assert
		await test.RunAsync();
	}

	// Turkish and Azerbaijani map i to İ and I to ı, which would change the names in the fixed code.
	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Fix_TurkishOrAzerbaijani_KeepsTheNames(string cultureName)
	{
		// Arrange
		using var culture = new TypedBindingContextTypeCultureTests.CultureScope(cultureName);

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(mistake), CreateExpectedDiagnostic(mistake), CreatePage(fixedMistake));
	}

	static DiagnosticResult CreateExpectedDiagnostic(string statement)
	{
		var expected = Diagnostic().WithLocation(0).WithArguments("Person");
		return statement.Contains("{|#1:", StringComparison.Ordinal) ? expected.WithLocation(1) : expected;
	}
}
