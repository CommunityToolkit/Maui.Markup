using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TemplateContentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TemplateContentCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TemplateContentSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TemplateContentCodeFixTests
{
	[TestCase("people.ItemTemplate(() => new {|#0:ViewCell|} { View = new PersonRow() });", "people.ItemTemplate(() => new PersonRow());", "View", "ViewCell")]
	[TestCase("people.ItemTemplate(new DataTemplate(() => new {|#0:ViewCell|} { View = CreateView() }));", "people.ItemTemplate(new DataTemplate(() => CreateView()));", "View", "ViewCell")]
	[TestCase("people.ItemTemplate(() => { var row = new PersonRow(); return new {|#0:ViewCell|} { View = row }; });", "people.ItemTemplate(() => { var row = new PersonRow(); return row; });", "View", "ViewCell")]
	[TestCase("people.ItemTemplate(() => new {|#0:ContentPage|}() { Content = new PersonRow() });", "people.ItemTemplate(() => new PersonRow());", "View", "ContentPage")]
	[TestCase("people.ItemTemplate(() => new {|#0:DataTemplate|}(() => new PersonRow()));", "people.ItemTemplate(new DataTemplate(() => new PersonRow()));", "View", "DataTemplate")]
	[TestCase("people.ItemTemplate(() => new {|#0:DataTemplate|}(() => new PersonRow()).Set(VisualElement.HeightRequestProperty, 40d));", "people.ItemTemplate(new DataTemplate(() => new PersonRow()).Set(VisualElement.HeightRequestProperty, 40d));", "View", "DataTemplate")]
	[TestCase("people.ItemTemplate({|#0:CreateTemplate|});", "people.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("people.ItemTemplate(new DataTemplate({|#0:CreateTemplate|}));", "people.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("people.ItemTemplate(new DataTemplate(() => {|#0:CreateTemplate()|}));", "people.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("stack.ItemTemplate(() => {|#0:CreateTemplate()|});", "stack.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("_ = new TabbedPage { ItemTemplate = new DataTemplate(() => new {|#0:PersonRow|}().Padding(4)) };", "_ = new TabbedPage { ItemTemplate = new DataTemplate(() => new ContentPage { Content = new PersonRow().Padding(4) }) };", "Page", "PersonRow")]
	[TestCase("new TabbedPage().ItemTemplate(() => new {|#0:PersonRow|}().Padding(4));", "new TabbedPage().ItemTemplate(() => new ContentPage { Content = new PersonRow().Padding(4) });", "Page", "PersonRow")]
	[TestCase("_ = new ShellContent { ContentTemplate = new DataTemplate(() => { var row = new PersonRow(); return {|#0:row|}; }) };", "_ = new ShellContent { ContentTemplate = new DataTemplate(() => { var row = new PersonRow(); return new ContentPage { Content = row }; }) };", "Page", "PersonRow")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => animal is Cat ? storedTemplate : new DataTemplate(() => new {|#0:ViewCell|} { View = new PersonRow() }));", "people.ItemTemplateSelector((Animal animal) => animal is Cat ? storedTemplate : new DataTemplate(() => new PersonRow()));", "View", "ViewCell")]
	[TestCase("people.ItemTemplateSelector((Animal animal) => new DataTemplate(() => new {|#0:DataTemplate|}(() => new PersonRow())));", "people.ItemTemplateSelector((Animal animal) => new DataTemplate(() => new PersonRow()));", "View", "DataTemplate")]
	public async Task Fix_TemplateSaysWhatWasMeant_CreatesTheRightType(string statement, string fixedStatement, string neededType, string createdType)
	{
		// Arrange
		var propertyName = statement.Contains("ContentTemplate", StringComparison.Ordinal) ? "ContentTemplate" : "ItemTemplate";
		var expected = Diagnostic().WithLocation(0).WithArguments(propertyName, neededType, createdType);

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), expected, CreatePage(fixedStatement));
	}

	[TestCase("this.ControlTemplate({|#0:CreateControlTemplate|});", "this.ControlTemplate(CreateControlTemplate());")]
	[TestCase("this.ControlTemplate(() => {|#0:CreateControlTemplate()|});", "this.ControlTemplate(CreateControlTemplate());")]
	public async Task Fix_ControlTemplateInLambda_UsesTheControlTemplate(string statement, string fixedStatement)
	{
		// Arrange
		var expected = Diagnostic().WithLocation(0).WithArguments("ControlTemplate", "View", "ControlTemplate");

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), expected, CreatePage(fixedStatement));
	}

	[TestCase("people.Header({|#0:() => new Label().Padding(4)|});", "people.Header(new Label().Padding(4));", "Header")]
	[TestCase("stack.EmptyView({|#0:() => \"Nobody\"|});", "stack.EmptyView(\"Nobody\");", "EmptyView")]
	[TestCase("_ = new CollectionView { Footer = {|#0:() => CreateView()|} };", "_ = new CollectionView { Footer = CreateView() };", "Footer")]
	[TestCase("people.Header({|#0:CreateView|});", "people.Header(CreateView());", "Header")]
	[TestCase("people.Header({|#0:CreateSubtitle|});", "people.Header(CreateSubtitle());", "Header")]
	[TestCase("people.Header(/* kept */ {|#0:CreateView|});", "people.Header(/* kept */ CreateView());", "Header")]
	public async Task Fix_FunctionForValueProperty_PassesWhatItCreates(string statement, string fixedStatement, string propertyName)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[2]).WithLocation(0).WithArguments(propertyName);

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), expected, CreatePage(fixedStatement));
	}

	[TestCase("people.Header({|#0:storedTemplate|});", "people.HeaderTemplate(storedTemplate);", "Header")]
	[TestCase("people.Footer({|#0:new DataTemplate(() => new Label())|});", "people.FooterTemplate(new DataTemplate(() => new Label()));", "Footer")]
	[TestCase("stack.EmptyView({|#0:storedTemplate|});", "stack.EmptyViewTemplate(storedTemplate);", "EmptyView")]
	[TestCase("BindableLayout.SetEmptyView(stack, {|#0:storedTemplate|});", "BindableLayout.SetEmptyViewTemplate(stack, storedTemplate);", "EmptyView")]
	[TestCase("people.Header<CollectionView>({|#0:storedTemplate|});", "people.HeaderTemplate<CollectionView>(storedTemplate);", "Header")]
	[TestCase("_ = new CollectionView { Header = {|#0:storedTemplate|} };", "_ = new CollectionView { HeaderTemplate = storedTemplate };", "Header")]
	[TestCase("people.EmptyView = {|#0:storedTemplate|};", "people.EmptyViewTemplate = storedTemplate;", "EmptyView")]
	[TestCase("_ = new CollectionView\n\t\t{\n#if ANDROID\n\t\t\tItemSizingStrategy = ItemSizingStrategy.MeasureAllItems,\n#endif\n\t\t\tHeader = {|#0:storedTemplate|}\n\t\t};", "_ = new CollectionView\n\t\t{\n#if ANDROID\n\t\t\tItemSizingStrategy = ItemSizingStrategy.MeasureAllItems,\n#endif\n\t\t\tHeaderTemplate = storedTemplate\n\t\t};", "Header")]
	public async Task Fix_TemplateForValueProperty_UsesTheTemplateProperty(string statement, string fixedStatement, string propertyName)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[2]).WithLocation(0).WithArguments(propertyName);

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), expected, CreatePage(fixedStatement));
	}

	[TestCase("people.HeaderTemplate(storedTemplate).Header({|#0:storedTemplate|});")]
	[TestCase("people.Header({|#0:storedTemplate|}).HeaderTemplate(storedTemplate);")]
	[TestCase("_ = new CollectionView { HeaderTemplate = storedTemplate, Header = {|#0:storedTemplate|} };")]
	[TestCase("_ = new CollectionView { HeaderTemplate = storedTemplate }.Header({|#0:storedTemplate|});")]
	[TestCase("people.Header({|#0:personTemplateSelector|});")]
	[TestCase("people.Header(\n#if ANDROID\n\t\t\t\"Android\"\n#else\n\t\t\t{|#0:storedTemplate|}\n#endif\n\t\t);")]
	public async Task Fix_TemplateForValuePropertyWouldReplaceOrGuess_IsNotOffered(string statement)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[2]).WithLocation(0).WithArguments("Header");
		var source = CreatePage(statement);

		// Act & Assert
		await VerifyCodeFixAsync(source, expected, source);
	}

	[TestCase("people.Header({|#0:CreateTitle|});")]
	[TestCase("people.Header({|#0:() => /* why */ new Label()|});")]
	[TestCase("people.Header({|#0:static (Animal animal) => animal.ToString()|});")]
	[TestCase("people.Header({|#0:async () => await System.Threading.Tasks.Task.FromResult(\"A\")|});")]
	[TestCase("people.Header({|#0:() =>\n#if ANDROID\n\t\t\tnew Label().Text(\"A\")\n#else\n\t\t\tnew Label().Text(\"B\")|}\n#endif\n\t\t);")]
	public async Task Fix_FunctionWouldLoseSomethingOrGuess_IsNotOffered(string statement)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[2]).WithLocation(0).WithArguments("Header");
		var source = CreatePage(statement);

		// Act & Assert
		await VerifyCodeFixAsync(source, expected, source);
	}

	[Test]
	public async Task FixAll_SeveralErrorsInOneFile_FixesEachOfThem()
	{
		// Arrange
		const string statement = "people.ItemTemplate(() => new {|#0:ViewCell|} { View = new PersonRow() }); people.HeaderTemplate(() => new {|#1:ViewCell|} { View = new Label() }); BindableLayout.SetItemTemplate(stack, {|#2:personTemplateSelector|});";
		const string fixedStatement = "people.ItemTemplate(() => new PersonRow()); people.HeaderTemplate(() => new Label()); BindableLayout.SetItemTemplateSelector(stack, personTemplateSelector);";
		var test = new CSharpCodeFixVerifier<TemplateContentAnalyzer, TemplateContentCodeFixProvider>.Test
		{
			TestCode = CreatePage(statement),
			FixedCode = CreatePage(fixedStatement),
			// Fix All takes one kind of fix at a time
			NumberOfIncrementalIterations = 3,
			NumberOfFixAllIterations = 2
		};
		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithArguments("ItemTemplate", "View", "ViewCell"));
		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(1).WithArguments("HeaderTemplate", "View", "ViewCell"));
		test.ExpectedDiagnostics.Add(new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[1]).WithLocation(2));

		// Act & Assert
		await test.RunAsync();
	}

	[Test]
	public async Task Fix_PageAroundViewOnMoreLines_PutsThePageOnItsOwnLines()
	{
		// Arrange
		const string statement =
			"""
			_ = new ShellContent
					{
						ContentTemplate = new DataTemplate(() => new {|#0:Grid|}()
							.Padding(4))
					};
			""";
		const string fixedStatement =
			"""
			_ = new ShellContent
					{
						ContentTemplate = new DataTemplate(() => new ContentPage
						{
							Content = new Grid()
								.Padding(4)
						})
					};
			""";

		var test = new CSharpCodeFixVerifier<TemplateContentAnalyzer, TemplateContentCodeFixProvider>.Test
		{
			TestCode = CreatePage(statement),
			FixedCode = CreatePage(fixedStatement)
		};
		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithArguments("ContentTemplate", "Page", "Grid"));

		// Act & Assert
		await test.RunAsync();
	}

	[Test]
	public async Task Fix_CallOfAnotherPlatformContinuesTheView_IsNotOffered()
	{
		// Arrange
		var source = CreatePage("_ = new ShellContent { ContentTemplate = new DataTemplate(() => new {|#0:Grid|}()\n#if IOS\n\t\t\t.Margin(2)\n#endif\n\t\t) };");

		// Act & Assert
		await VerifyCodeFixAsync(source, Diagnostic().WithLocation(0).WithArguments("ContentTemplate", "Page", "Grid"), source);
	}

	[Test]
	public async Task Fix_ViewInTheBranchOfOnePlatform_ChangesOnlyThatBranch()
	{
		// Arrange
		const string statement = "_ = new ShellContent { ContentTemplate = new DataTemplate(() =>\n#if ANDROID\n\t\t\tnew ContentPage()\n#else\n\t\t\tnew {|#0:Grid|}()\n#endif\n\t\t) };";
		const string fixedStatement = "_ = new ShellContent { ContentTemplate = new DataTemplate(() =>\n#if ANDROID\n\t\t\tnew ContentPage()\n#else\n\t\t\tnew ContentPage { Content = new Grid() }\n#endif\n\t\t) };";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), Diagnostic().WithLocation(0).WithArguments("ContentTemplate", "Page", "Grid"), CreatePage(fixedStatement));
	}

	[Test]
	public async Task Fix_InnerTemplateOnMoreLines_MovesItsLines()
	{
		// Arrange
		const string statement =
			"""
			people.ItemTemplate(() =>
						new {|#0:DataTemplate|}(() =>
							new PersonRow
							{
								Padding = 4
							}));
			""";
		const string fixedStatement =
			"""
			people.ItemTemplate(new DataTemplate(() =>
						new PersonRow
						{
							Padding = 4
						}));
			""";
		var expected = Diagnostic().WithLocation(0).WithArguments("ItemTemplate", "View", "DataTemplate");

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), expected, CreatePage(fixedStatement));
	}

	[Test]
	public async Task Fix_ViewOnMoreLines_MovesItsLines()
	{
		// Arrange
		const string statement =
			"""
			Content = new CollectionView
					{
						ItemTemplate = new DataTemplate(() => new {|#0:ViewCell|}
						{
							View = new Grid
							{
								// A name
								Children =
								{
									new Label()
										.Text("A")
								}
							}
						})
					};
			""";
		const string fixedStatement =
			"""
			Content = new CollectionView
					{
						ItemTemplate = new DataTemplate(() => new Grid
						{
							// A name
							Children =
							{
								new Label()
									.Text("A")
							}
						})
					};
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), Diagnostic().WithLocation(0).WithArguments("ItemTemplate", "View", "ViewCell"), CreatePage(fixedStatement));
	}

	[TestCase("stack.ItemTemplate({|#0:personTemplateSelector|}).Padding(4);", "stack.ItemTemplateSelector(personTemplateSelector).Padding(4);")]
	[TestCase("stack?.ItemTemplate({|#0:new TemplateSelector<Animal>().Default(() => new PersonRow())|});", "stack?.ItemTemplateSelector(new TemplateSelector<Animal>().Default(() => new PersonRow()));")]
	[TestCase("BindableLayout.SetItemTemplate(stack, {|#0:personTemplateSelector|});", "BindableLayout.SetItemTemplateSelector(stack, personTemplateSelector);")]
	public async Task Fix_SelectorForLayout_UsesItemTemplateSelector(string statement, string fixedStatement)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[1]).WithLocation(0);

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statement), expected, CreatePage(fixedStatement));
	}

	// Set and Bind on the template would go to another object, or be dropped
	[TestCase("people.ItemTemplate(new DataTemplate(() => new {|#0:ViewCell|} { View = new PersonRow() }).Set(VisualElement.HeightRequestProperty, 40d));", "View", "ViewCell")]
	[TestCase("people.ItemTemplate(new DataTemplate(() => new {|#0:DataTemplate|}(() => new PersonRow())).Set(VisualElement.HeightRequestProperty, 40d));", "View", "DataTemplate")]
	[TestCase("_ = new TabbedPage { ItemTemplate = new DataTemplate(() => new {|#0:PersonRow|}()).Bind(SemanticProperties.DescriptionProperty, new Binding(\".\")) };", "Page", "PersonRow")]
	[TestCase("people.ItemTemplate(() => new {|#0:PersonPage|}());", "View", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof({|#0:PersonPage|})));", "View", "PersonPage")]
	[TestCase("people.ItemTemplate({|#0:CreatePersonPage|});", "View", "PersonPage")]
	[TestCase("people.ItemTemplate(() => new {|#0:ContentPage|} { Title = \"A\", Content = new PersonRow() });", "View", "ContentPage")]
	[TestCase("people.ItemTemplate(() => new {|#0:ContentPage|} { Content = new PersonRow() }.Padding(4));", "View", "ContentPage")]
	[TestCase("people.ItemTemplate(() => { var template = CreateTemplate(); return {|#0:template|}; });", "View", "DataTemplate")]
	[TestCase("_ = new TabbedPage { ItemTemplate = new DataTemplate(typeof({|#0:PersonRow|})) };", "Page", "PersonRow")]
	[TestCase("people.ItemTemplate(() => new {|#0:PersonCell|} { View = new PersonRow() });", "View", "PersonCell")]
	[TestCase("people.ItemTemplate(() => new {|#0:ViewCell|} { /* keep */ View = new PersonRow() });", "View", "ViewCell")]
	[TestCase("people.ItemTemplate(() => new {|#0:ViewCell|}\n\t\t{\n#if ANDROID\n\t\t\tView = new Grid()\n#else\n\t\t\tView = new PersonRow()\n#endif\n\t\t});", "View", "ViewCell")]
	public async Task Fix_WouldLoseSomethingOrGuess_IsNotOffered(string statement, string neededType, string createdType)
	{
		// Arrange
		var source = CreatePage(statement);

		// Act & Assert
		await VerifyCodeFixAsync(source, Diagnostic().WithLocation(0).WithArguments("ItemTemplate", neededType, createdType), source);
	}

	// Turkish and Azerbaijani map i to İ and I to ı, which would change the names in the message and in the fixed code.
	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Fix_TurkishOrAzerbaijani_KeepsTheNames(string cultureName)
	{
		// Arrange
		using var culture = new TypedBindingContextTypeCultureTests.CultureScope(cultureName);
		var expected = Diagnostic().WithLocation(0).WithMessage("'ItemTemplate' needs a template that creates a 'View'. This one creates 'ViewCell', so .NET MAUI throws an exception or doesn't show it.");
		var expectedForSelector = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[1]).WithLocation(0).WithMessage("A layout's 'ItemTemplate' throws NotSupportedException for a DataTemplateSelector. Use 'ItemTemplateSelector' instead.");

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage("people.ItemTemplate(() => new {|#0:ViewCell|} { View = new PersonRow() });"), expected, CreatePage("people.ItemTemplate(() => new PersonRow());"));
		await VerifyCodeFixAsync(CreatePage("BindableLayout.SetItemTemplate(stack, {|#0:personTemplateSelector|});"), expectedForSelector, CreatePage("BindableLayout.SetItemTemplateSelector(stack, personTemplateSelector);"));
		await VerifyCodeFixAsync(CreatePage("people.Header({|#0:storedTemplate|});"), new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[2]).WithLocation(0).WithArguments("Header"), CreatePage("people.HeaderTemplate(storedTemplate);"));
	}
}