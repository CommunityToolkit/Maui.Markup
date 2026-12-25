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

		try
		{
			// Act & Assert
			await VerifyCodeFixAsync(before, Diagnostic().WithLocation(0).WithMessage("'ItemTemplate' doesn't allow null for 'template'. Pass a value, or remove the call."), after);
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}
}