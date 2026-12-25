using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NullArgumentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NullArgumentCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture("enable")]
[TestFixture("disable")]
public class NullArgumentAnalyzerTests(string nullable)
{
	[TestCase("page.ItemTemplate([|null|]);")]
	[TestCase("page.ItemTemplate(([|null|]));")]
	[TestCase("page.ItemTemplate([|null|]!);")]
	[TestCase("page.ItemTemplate([|default|]);")]
	[TestCase("page.ItemTemplate([|default(DataTemplate)|]);")]
	[TestCase("page.ItemTemplate([|(DataTemplate)null|]);")]
	[TestCase("page.ItemTemplate([|null|] as DataTemplate);")]
	[TestCase("label.DynamicResource(Label.TextProperty, [|NoKey|]);")]
	[TestCase("page.ItemTemplate(flag ? template : [|null|]);")]
	[TestCase("page.ItemTemplate(flag ? [|null|] : template);")]
	[TestCase("page.ItemTemplate((flag ? template : [|null|])!);")]
	[TestCase("page.ItemTemplate(flag ? template : kind > 1 ? template : [|null|]);")]
	[TestCase("page.ItemTemplate(kind switch { 1 => template, 2 => [|null|], _ => [|null|] });")]
	[TestCase("page.ItemTemplate(template: [|null|]);")]
	[TestCase("page?.ItemTemplate([|null|]);")]
	[TestCase("MultiPageExtensions.ItemTemplate(template: [|null|], multiPage: page);")]
	[TestCase("label.FormattedText(span, flag ? span : [|null|]);")]
	[TestCase("label.FormattedText([|(Span)null|]);")]
	[TestCase("label.FormattedText([span, [|null|]]);")]
	[TestCase("label.Bind(Label.TextProperty, bindings: [new Binding(\"Name\"), [|null|]], converter: null, stringFormat: \"{0}\");")]
	[TestCase("_ = new ToStringConverter([|null|]);")]
	[TestCase("new Style<Label>().Add([|null|], \"text\");")]
	public async Task Argument_NullThatIsNotAllowed_ReportsError(string statement)
	{
		// Arrange
		var source = NullArgumentSources.CreateStatementSource(statement, nullable);

		// Act & Assert
		await VerifyAsync(source);
	}

	[TestCase("page.ItemTemplate(template);")]
	[TestCase("page.ItemTemplate(template ?? null);")]
	[TestCase("DataTemplate none = null; page.ItemTemplate(none);")]
	[TestCase("label.AppThemeBinding(Label.TextProperty, null, \"text\");")]
	[TestCase("label.FormattedText(null);")]
	[TestCase("new VerticalStackLayout().Children(label, flag ? entry : null);")]
	[TestCase("label.DynamicResources((Label.TextProperty, null));")]
	[TestCase("_ = new Style<Label>((Style<Label>)null);")]
	[TestCase("page.ItemTemplate = null;")]
	[TestCase("label.Text(null).BindingContext(null).BackgroundColor(flag ? Colors.Red : null);")]
	public async Task Argument_NotANullThatIsWrittenInTheCallOrAllowed_ReportsNothing(string statement)
	{
		// Arrange
		var source = NullArgumentSources.CreateStatementSource(statement, nullable);

		// Act & Assert
		await VerifyAsync(source);
	}

	// Shipped in 9.0.0 with a parameter that wasn't nullable, although null works
	[TestCase("new VerticalStackLayout().EmptyView(null);")]
	[TestCase("new VerticalStackLayout().EmptyViewTemplate(flag ? template : null);")]
	[TestCase("new VerticalStackLayout().ItemsSource(null);")]
	[TestCase("new VerticalStackLayout().ItemTemplate(flag ? template : null);")]
	[TestCase("new VerticalStackLayout().ItemTemplateSelector(null);")]
	[TestCase("label.Style(flag ? mauiStyle : null);")]
	[TestCase("label.Style(flag ? labelStyle : null);")]
	[TestCase("label.AutomationId(flag ? \"title\" : null);")]
	[TestCase("label.AppThemeColorBinding(Label.TextColorProperty, null, Colors.White);")]
	[TestCase("label.Bind(Label.TextProperty, [new Binding(\"Name\")], converter: null, stringFormat: \"{0}\");")]
	[TestCase("_ = new Style<Label>(Label.TextColorProperty, null);")]
	[TestCase("labelStyle.Add(Label.TextColorProperty, null);")]
	[TestCase("labelStyle.AddAppThemeBinding(Label.TextColorProperty, null, Colors.White);")]
	[TestCase("labelStyle.BasedOn(null);")]
	[TestCase("new FuncMultiConverter<string, object>(static values => \"\").Convert([], null, null, null);")]
	[TestCase("new FuncMultiConverter<string, object>(static values => \"\").ConvertBack(\"\", null, null, null);")]
	public async Task Argument_NullThatWorkedIn900_ReportsNothing(string statement)
	{
		// Arrange
		var source = NullArgumentSources.CreateStatementSource(statement, nullable);

		// Act & Assert
		await VerifyAsync(source);
	}

	[Test]
	public async Task Argument_OfAnAppsOwnOrGeneratedMethod_ReportsNothing()
	{
		// Arrange
		var source = NullArgumentSources.CreateSource("void Build(Chart chart, Label label) { chart.Caption(null); label.Note(null); }", nullable)
			+ """

			public class Chart : ContentView { public string Caption { get; set; } = ""; }

			static class AppExtensions { public static Label Note(this Label label, string text) => label; }
			""";
		source = source.Replace("class App\n", "[assembly: GenerateMarkupExtensions(typeof(Chart))]\n\nclass App\n", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAsync(source);
	}

	[TestCase("page.ItemTemplate({|#0:null|});", "'ItemTemplate' doesn't allow null for 'template'. Pass a value, or remove the call.")]
	[TestCase("_ = new ToStringConverter({|#0:null|});", "'ToStringConverter' doesn't allow null for 'format'. Pass a value, or remove the call.")]
	public async Task Message_NamesTheMethodAndTheParameter(string statement, string message)
	{
		// Arrange
		var source = NullArgumentSources.CreateStatementSource(statement, nullable);

		// Act & Assert
		await VerifyAsync(source, Diagnostic().WithLocation(0).WithMessage(message));
	}

	// NullArgumentAnalyzerBenchmarks measures this one
	[Test]
	public async Task Argument_HundredCallsInOneChain_ReportsNothing()
	{
		// Arrange
		var source = NullArgumentSources.CreateStatementSource($"label{string.Concat(Enumerable.Repeat(".Text(flag ? \"a\" : null).FormattedText(span).FontSize(12).Row(1).Bold()", 20))};", nullable);

		// Act & Assert
		await VerifyAsync(source);
	}

	async Task VerifyAsync(string source, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new Test
		{
			TestCode = source,
			// The compiler's own nullable warnings would be in the way, and the same code runs with "disable", which shows any other compiler error
			CompilerDiagnostics = nullable is "enable" ? CompilerDiagnostics.None : CompilerDiagnostics.Errors,
			SourceGenerators = [typeof(GenerateMarkupExtensionsGenerator)],
			TestBehaviors = TestBehaviors.SkipGeneratedSourcesCheck
		};

		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}