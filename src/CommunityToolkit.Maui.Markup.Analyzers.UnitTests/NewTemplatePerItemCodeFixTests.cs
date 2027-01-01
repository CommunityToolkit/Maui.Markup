using Microsoft.CodeAnalysis.CodeFixes;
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

	// What the cases without a fix need in the page
	const string unfixableMembers =
		"""
		readonly DataTemplate lateTemplate = null!;
		readonly Person person = new();
		readonly RowSource rowSource = null!;
		readonly DerivedSource derivedSource = null!;
		readonly ITemplateSource templateSource = null!;
		DataTemplate SettableTemplate { get; set; } = new(() => new OnlineRow());
		DataTemplate BodyTemplate { get { return new(() => new OnlineRow()); } }
		protected virtual DataTemplate VirtualTemplate { get; } = new(() => new OnlineRow());
		abstract class RowSource { public abstract DataTemplate AbstractTemplate { get; } }
		class DerivedSource : RowSource { public override DataTemplate AbstractTemplate { get; } = new(); }
		interface ITemplateSource { DataTemplate Template { get; } }
		class LoggedTemplate(Func<object> load) : DataTemplate(load);
		""";

	[TestCase(mistake, fixedMistake)]
	[TestCase(
		"people.ItemTemplateSelector(static (Person person) => person.IsOnline ? new {|#0:DataTemplate|}(() => new OnlineRow()) : person.IsAway ? new {|#1:DataTemplate<AwayRow>|}() : sharedTemplate).Margin(4);",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(static person => person.IsOnline, () => new OnlineRow())\n\t\t\t.When(static person => person.IsAway, new DataTemplate<AwayRow>())\n\t\t\t.Default(sharedTemplate)).Margin(4);")]
	[TestCase(
		"people.ItemTemplateSelector((Person person) => { return (person.IsOnline) ? (new {|#0:DataTemplate|}(typeof(OnlineRow))) : {|#1:new(typeof(OfflineRow))|}; });",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, new DataTemplate(typeof(OnlineRow)))\n\t\t\t.Default(new DataTemplate(typeof(OfflineRow))));")]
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
		"var selector = /* kept */ new FuncDataTemplateSelector<Person>(person => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow())); // and this",
		"var selector = /* kept */ new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(() => new OfflineRow()); // and this")]
	[TestCase(
		"DataTemplateSelector selector = new CommunityToolkit.Maui.Markup.FuncDataTemplateSelector<Person>(person => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"DataTemplateSelector selector = new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(() => new OfflineRow());")]
	[TestCase(
		"people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}() /* offline */);",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(new DataTemplate<OfflineRow>()) /* offline */);")]
	// A template's own lambda has its own parameter, not the one of the selector lambda
	[TestCase(
		"people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new Label().Bind(Label.TextProperty, static (Person person) => person.Name)));",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t.Default(() => new Label().Bind(Label.TextProperty, static (Person person) => person.Name)));")]
	// The lines of a template move with it
	[TestCase(
		"people.ItemTemplateSelector((Person person) =>\n\t\t\tperson.IsOnline\n\t\t\t\t? new {|#0:DataTemplate|}(() => new OnlineRow\n\t\t\t\t{\n\t\t\t\t\tPadding = 4\n\t\t\t\t})\n\t\t\t\t: storedTemplate);",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline, () => new OnlineRow\n\t\t\t{\n\t\t\t\tPadding = 4\n\t\t\t})\n\t\t\t.Default(storedTemplate));")]
	// A lambda on its own line: the calls of the chain go one step deeper than its line
	[TestCase(
		"people.ItemTemplateSelector(\n\t\t\t(Person person) => person.IsOnline ? new {|#0:DataTemplate|}(() => new OnlineRow()) : new {|#1:DataTemplate|}(() => new OfflineRow()));",
		"people.ItemTemplate(\n\t\t\tnew TemplateSelector<Person>()\n\t\t\t\t.When(person => person.IsOnline, () => new OnlineRow())\n\t\t\t\t.Default(() => new OfflineRow()));")]
	[TestCase(
		"ItemsViewExtensions.ItemTemplateSelector(\n\t\t\tpeople,\n\t\t\t(Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"ItemsViewExtensions.ItemTemplate(\n\t\t\tpeople,\n\t\t\tnew TemplateSelector<Person>()\n\t\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t\t.Default(() => new OfflineRow()));")]
	// A condition that starts its line keeps its other lines deeper than When
	[TestCase(
		"people.ItemTemplateSelector((Person person) =>\n\t\t\tperson.IsOnline\n\t\t\t&& person.Name is not null ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"people.ItemTemplate(new TemplateSelector<Person>()\n\t\t\t.When(person => person.IsOnline\n\t\t\t\t&& person.Name is not null, storedTemplate)\n\t\t\t.Default(() => new OfflineRow()));")]
	[TestCase(
		"people.ItemTemplateSelector(\n\t\t\tselectTemplate: (Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()));",
		"people.ItemTemplate(\n\t\t\tnew TemplateSelector<Person>()\n\t\t\t\t.When(person => person.IsOnline, storedTemplate)\n\t\t\t\t.Default(() => new OfflineRow()));")]
	public async Task Fix_ConditionalExpression_UsesTemplateSelector(string statement, string fixedStatement)
	{
		// Arrange
		var expected = CreateExpectedDiagnostic(statement);
		var source = CreatePage(statement);

		// Act & Assert
		await VerifyCodeFixAsync(source, expected, CreatePage(fixedStatement));
	}

	// What the lambda's parameter or a pattern variable holds is only there when an item is chosen
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? person.Template : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new Label().Text(person.Name)));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person is Admin admin ? new {|#0:DataTemplate|}(() => new Label().Text(admin.Title)) : storedTemplate);")]
	[TestCase("people.ItemTemplateSelector((Person person) => person is not Admin admin ? storedTemplate : admin.Title is \"A\" ? sharedTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	// The next condition needs what the one before it checked
	[TestCase("people.ItemTemplateSelector((Person person) => person.Name is null ? storedTemplate : person.Name.Length > 3 ? sharedTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person switch { { IsOnline: true } => new {|#0:DataTemplate<OnlineRow>|}(), _ => storedTemplate });")]
	[TestCase("people.ItemTemplateSelector((Person person) => { Console.WriteLine(person.Name); return person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}(); });")]
	[TestCase("people.ItemTemplateSelector((Person person) => { if (person.IsOnline) { return new {|#0:DataTemplate<OfflineRow>|}(); } return storedTemplate; });")]
	[TestCase("people.ItemTemplateSelector((Person person) => new {|#0:DataTemplate|}(() => new OnlineRow()));")]
	[TestCase("people.ItemTemplateSelector(delegate (Person person) { return person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}(); });")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}() { LoadTemplate = () => new OfflineRow() });")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate<OfflineRow>|}().Set(VisualElement.HeightRequestProperty, 40d));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(() => new OfflineRow()).Bind(SemanticProperties.DescriptionProperty, new Binding(\"Name\")));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:LoggedTemplate|}(() => new OfflineRow()));")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate : new {|#0:DataTemplate|}(CreateTemplate().LoadTemplate));")]
	// Read once, these could give another template than when they are read for each item
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? changingTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? CreatingTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? CreateTemplate() : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("var local = storedTemplate; people.ItemTemplateSelector((Person person) => person.IsOnline ? local : new {|#0:DataTemplate<OfflineRow>|}()); local = sharedTemplate;")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? lateTemplate : new {|#0:DataTemplate<OfflineRow>|}()); lateTemplate = new DataTemplate();")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? SettableTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? BodyTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	// A derived class or another implementation decides what these return, and it may not be set up yet
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? VirtualTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? rowSource.AbstractTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? derivedSource.AbstractTemplate : new {|#0:DataTemplate<OfflineRow>|}());")]
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? templateSource.Template : new {|#0:DataTemplate<OfflineRow>|}());")]
	// The fix would leave out the #if
	[TestCase("people.ItemTemplateSelector((Person person) => person.IsOnline ? storedTemplate\n#if DEBUG\n: new DataTemplate<AwayRow>());\n#else\n: new {|#0:DataTemplate<OfflineRow>|}());\n#endif")]
	// A method of an object that is read for each item, or a `new` without the name of its type
	[TestCase("people.ItemTemplateSelector((Person _) => isCompact ? new {|#0:DataTemplate|}(CreateRow) : {|#1:new(rows.Create)|});")]
	[TestCase("DataTemplateSelector selector = new FuncDataTemplateSelector<Person>((Person person) => person.IsOnline ? storedTemplate : {|#0:new()|});")]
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
		var source = CreatePage(statement, unfixableMembers);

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

	// CS0168 is there before and after the fix, so it says nothing about the fix
	[Test]
	public async Task Fix_FileThatAlreadyHasAWarning_IsOffered()
	{
		// Arrange
		const string unusedVariable = "int unused; ";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(unusedVariable + mistake), CreateExpectedDiagnostic(mistake), CreatePage(unusedVariable + fixedMistake));
	}

	// The field below the selector is still null when the fixed selector would read it
	[Test]
	public async Task Fix_TemplateInAStaticFieldBelowTheSelector_IsNotOffered()
	{
		// Arrange
		const string members = "#nullable disable\n\tstatic readonly DataTemplateSelector selector = new FuncDataTemplateSelector<Person>(person => person.IsOnline ? lowerTemplate : new {|#0:DataTemplate<OfflineRow>|}());\n\tstatic readonly DataTemplate lowerTemplate = new(() => new OnlineRow());\n#nullable enable";
		var source = CreatePage("", members);

		// Act & Assert
		await VerifyCodeFixAsync(source, Diagnostic().WithLocation(0).WithArguments("Person"), source);
	}

	[Test]
	public async Task Fix_Title_NamesTheSelectorOfTheItemType()
	{
		// Arrange
		var test = new CSharpCodeFixVerifier<NewTemplatePerItemAnalyzer, NewTemplatePerItemCodeFixProvider>.Test
		{
			TestCode = CreatePage(mistake),
			FixedCode = CreatePage(fixedMistake),
			CodeActionVerifier = static (action, _) => Assert.That(action.Title, Is.EqualTo("Use TemplateSelector<Person>"))
		};
		test.ExpectedDiagnostics.Add(CreateExpectedDiagnostic(mistake));

		// Act & Assert
		await test.RunAsync();
	}

	[Test]
	public async Task Fix_WindowsLineEndingsAndSpaces_KeepsThem()
	{
		// Arrange
		static string UseWindowsStyle(string code) => code.Replace("\t", "    ", StringComparison.Ordinal).ReplaceLineEndings("\r\n");

		// Act & Assert
		await VerifyCodeFixAsync(UseWindowsStyle(CreatePage(mistake)), CreateExpectedDiagnostic(mistake), UseWindowsStyle(CreatePage(fixedMistake)));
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

		// Act
		var fixAllProvider = new NewTemplatePerItemCodeFixProvider().GetFixAllProvider();

		// Assert
		// The test library skips Fix All for a provider that has none
		Assert.That(fixAllProvider, Is.SameAs(WellKnownFixAllProviders.BatchFixer));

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