using System.Globalization;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.ObjectInitializerAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.ObjectInitializerCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture("tr-TR")]
[TestFixture("az-Latn-AZ")]
[TestFixture("de-DE")]
public class ObjectInitializerCultureTests(string cultureName)
{
	[Test]
	public async Task Fix_CasingAndDecimals_WritesInvariantCode()
	{
		// Arrange
		var (previousCulture, previousUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		const string before = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class V { View A() => {|#0:new Image|} { IsOpaque = true, Opacity = 0.25, MinimumWidthRequest = 1.5 }; }";
		const string after = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class V { View A() => new Image().IsOpaque(true).Opacity(0.25).MinWidth(1.5); }";

		try
		{
			// Act & Assert
			await VerifyCodeFixAsync(before, Diagnostic().WithLocation(0).WithMessage("Set the properties of 'Image' with Markup methods instead of an object initializer"), after);
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}

	[Test]
	public async Task Fix_NewCollectionWithI_PassesTheElementsUnchanged()
	{
		// Arrange
		var (previousCulture, previousUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		const string before = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class V { View A(Span i, Span I) => {|#0:new Label|} { FormattedText = new FormattedString { Spans = { i, I } } }; }";
		const string after = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class V { View A(Span i, Span I) => new Label().FormattedText(i, I); }";

		try
		{
			// Act & Assert
			await VerifyCodeFixAsync(before, Diagnostic().WithLocation(0).WithMessage("Set the properties of 'Label' with Markup methods instead of an object initializer"), after);
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}

	[Test]
	public async Task Fix_FirstPropertyHasNoMethod_NamesThePropertiesThatMove()
	{
		// Arrange
		var (previousCulture, previousUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		const string before = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class V { View A(View v) => {|#0:new Card|} { Elevation = 1.5, Padding = 2.5, Content = v }; } class Card : Border { public double Elevation { get; set; } }";
		const string after = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class V { View A(View v) => new Card { Elevation = 1.5 }.Padding(2.5).Content(v); } class Card : Border { public double Elevation { get; set; } }";

		try
		{
			// Act & Assert
			await VerifyCodeFixAsync(before, Diagnostic().WithLocation(0).WithMessage("Set 'Padding, Content' of 'Card' with Markup methods"), after);
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}
}