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
	[TestCase("people.ItemTemplate({|#0:CreateTemplate|});", "people.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("people.ItemTemplate(new DataTemplate({|#0:CreateTemplate|}));", "people.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("people.ItemTemplate(new DataTemplate(() => {|#0:CreateTemplate()|}));", "people.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("stack.ItemTemplate(() => {|#0:CreateTemplate()|});", "stack.ItemTemplate(CreateTemplate());", "View", "DataTemplate")]
	[TestCase("_ = new TabbedPage { ItemTemplate = new DataTemplate(() => new {|#0:PersonRow|}().Padding(4)) };", "_ = new TabbedPage { ItemTemplate = new DataTemplate(() => new ContentPage { Content = new PersonRow().Padding(4) }) };", "Page", "PersonRow")]
	[TestCase("_ = new ShellContent { ContentTemplate = new DataTemplate(() => { var row = new PersonRow(); return {|#0:row|}; }) };", "_ = new ShellContent { ContentTemplate = new DataTemplate(() => { var row = new PersonRow(); return new ContentPage { Content = row }; }) };", "Page", "PersonRow")]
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
	public async Task Fix_FunctionForValueProperty_PassesWhatItCreates(string statement, string fixedStatement, string propertyName)
	{
		// Arrange
		var expected = new DiagnosticResult(new TemplateContentAnalyzer().SupportedDiagnostics[2]).WithLocation(0).WithArguments(propertyName);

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
							// A name
							View = new Grid
							{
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

	[TestCase("people.ItemTemplate(() => new {|#0:PersonPage|}());", "View", "PersonPage")]
	[TestCase("people.ItemTemplate(new DataTemplate(typeof({|#0:PersonPage|})));", "View", "PersonPage")]
	[TestCase("people.ItemTemplate({|#0:CreatePersonPage|});", "View", "PersonPage")]
	[TestCase("people.ItemTemplate(() => new {|#0:ContentPage|} { Title = \"A\", Content = new PersonRow() });", "View", "ContentPage")]
	[TestCase("people.ItemTemplate(() => new {|#0:ContentPage|} { Content = new PersonRow() }.Padding(4));", "View", "ContentPage")]
	[TestCase("people.ItemTemplate(() => { var template = CreateTemplate(); return {|#0:template|}; });", "View", "DataTemplate")]
	[TestCase("_ = new TabbedPage { ItemTemplate = new DataTemplate(typeof({|#0:PersonRow|})) };", "Page", "PersonRow")]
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
	}
}