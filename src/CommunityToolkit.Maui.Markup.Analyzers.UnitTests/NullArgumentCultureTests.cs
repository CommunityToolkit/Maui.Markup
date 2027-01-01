using System.Globalization;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NullArgumentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NullArgumentCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture("tr-TR")]
[TestFixture("az-Latn-AZ")]
[TestFixture("de-DE")]
public class NullArgumentCultureTests(string cultureName)
{
	[Test]
	public async Task Fix_NamesWithI_WritesInvariantCodeAndMessage()
	{
		// Arrange
		var (previousCulture, previousUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		var before = NullArgumentSources.CreateSource("TabbedPage Build(DataTemplate itemTemplate, bool isWide) => new TabbedPage().ItemTemplate(isWide ? itemTemplate : {|#0:null|}).Title(\"Items\");");
		var after = NullArgumentSources.CreateSource("TabbedPage Build(DataTemplate itemTemplate, bool isWide) => new TabbedPage().Invoke(multiPage => { if (isWide) { multiPage.ItemTemplate(itemTemplate); } }).Title(\"Items\");");

		var listBefore = NullArgumentSources.CreateSource("void Build(Label label, Behavior inputItem, bool isWide) => label.Behaviors(isWide ? inputItem : {|#0:null|});");
		var listAfter = NullArgumentSources.CreateSource("void Build(Label label, Behavior inputItem, bool isWide) => label.Behaviors(isWide ? [inputItem] : []);");

		var removeBefore = NullArgumentSources.CreateSource("TabbedPage Build() => new TabbedPage().ItemTemplate({|#0:null|}).Title(\"Items\");");
		var removeAfter = NullArgumentSources.CreateSource("TabbedPage Build() => new TabbedPage().Title(\"Items\");");

		try
		{
			// Act & Assert
			await VerifyTitledFixAsync(before, "'ItemTemplate' doesn't allow null for 'template'. Pass a value, or remove the call.", after, "Call 'ItemTemplate' only when there is a value");
			await VerifyTitledFixAsync(listBefore, "'Behaviors' doesn't allow a null item in 'behaviors'. To add an item only sometimes, choose between two whole lists: isNew ? [first, second] : [first]. With no other item: isNew ? [item] : [].", listAfter, "Use an empty list when there is no value");
			await VerifyTitledFixAsync(removeBefore, "'ItemTemplate' doesn't allow null for 'template'. Pass a value, or remove the call.", removeAfter, "Remove the 'ItemTemplate' call");
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}

	static async Task VerifyTitledFixAsync(string before, string message, string after, string title)
	{
		var test = new Test
		{
			TestCode = before,
			FixedCode = after,
			CodeActionVerifier = (action, verifier) => verifier.Equal(title, action.Title)
		};

		test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage(message));
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}