using System.Globalization;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// Turkish and Azerbaijani map i to İ and ı to I, so a culture-default message, name or help link would change the letters of the type names.
[TestFixture]
public class TypedBindingContextTypeCultureTests
{
	const string invoiceModels =
		"""

		public class InvoiceViewModel
		{
			public string Title { get; set; } = string.Empty;
		}

		public class IdentificationNumber
		{
			public string Title { get; set; } = string.Empty;
		}
		""";

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Bind_TypeNamesWithDottedAndDotlessI_ReportsNamesUnchanged(string cultureName)
	{
		// Arrange
		using var culture = new CultureScope(cultureName);
		const string code =
			"""
			class Views
			{
				Label Create(IdentificationNumber identification) => new Label { BindingContext = {|#1:identification|} }
					.Bind(Label.TextProperty, static ({|#0:InvoiceViewModel|} invoice) => invoice.Title);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithMessage("The Bind getter takes 'InvoiceViewModel', but the BindingContext here is 'IdentificationNumber' (set on this Label), which can never be 'InvoiceViewModel', so the binding throws InvalidOperationException; take 'IdentificationNumber' instead, or pass the 'InvoiceViewModel' to bind to as source");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code) + invoiceModels, expected);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Bind_ConstructorAndItemOriginsWithDotlessI_ReportsOriginsUnchanged(string cultureName)
	{
		// Arrange
		using var culture = new CultureScope(cultureName);
		const string code =
			"""
			class IdentificationPage : ContentPage
			{
				public IdentificationPage(IdentificationNumber identification)
				{
					BindingContext = {|#1:identification|};
					Content = new Label().Bind(Label.TextProperty, static ({|#0:InvoiceViewModel|} invoice) => invoice.Title);
				}
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithMessage("The Bind getter takes 'InvoiceViewModel', but the BindingContext here is 'IdentificationNumber' (set in the IdentificationPage constructor), which can never be 'InvoiceViewModel', so the binding throws InvalidOperationException; take 'IdentificationNumber' instead, or pass the 'InvoiceViewModel' to bind to as source");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code) + invoiceModels, expected);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public void HelpLink_InCultureWithDotlessI_IsLowercaseInvariant(string cultureName)
	{
		// Arrange
		using var culture = new CultureScope(cultureName);
		var analyzer = new TypedBindingContextTypeAnalyzer();

		// Act
		var helpLink = analyzer.SupportedDiagnostics[0].HelpLinkUri;

		// Assert
		Assert.That(helpLink, Is.EqualTo("https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm001"));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task UseBindingContextType_TypeNamesWithDottedAndDotlessI_WritesNamesUnchanged(string cultureName)
	{
		// Arrange
		using var culture = new CultureScope(cultureName);
		const string code =
			"""
			class Views
			{
				Label Create(IdentificationNumber identification) => new Label { BindingContext = {|#1:identification|} }
					.Bind(Label.TextProperty, static ({|#0:InvoiceViewModel|} invoice) => invoice.Title);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Label Create(IdentificationNumber identification) => new Label { BindingContext = identification }
					.Bind(Label.TextProperty, static (IdentificationNumber invoice) => invoice.Title);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code) + invoiceModels, ExpectedDiagnostic("InvoiceViewModel", "IdentificationNumber", "set on this Label"), CreateSource(fixedCode) + invoiceModels, "MCTM001_ChangeBindingContextType");
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task PassSource_TypeNamesWithDottedAndDotlessI_WritesNamesUnchanged(string cultureName)
	{
		// Arrange
		using var culture = new CultureScope(cultureName);
		const string code =
			"""
			class Views
			{
				Label Create(IdentificationNumber identification, InvoiceViewModel invoice) => new Label { BindingContext = {|#1:identification|} }
					.Bind(Label.TextProperty, static ({|#0:InvoiceViewModel|} item) => item.Title);
			}
			""";

		const string fixedCode =
			"""
			class Views
			{
				Label Create(IdentificationNumber identification, InvoiceViewModel invoice) => new Label { BindingContext = identification }
					.Bind(Label.TextProperty, static (InvoiceViewModel item) => item.Title, source: invoice);
			}
			""";

		// Act & Assert
		await VerifyCodeFixAsync(CreateSource(code) + invoiceModels, ExpectedDiagnostic("InvoiceViewModel", "IdentificationNumber", "set on this Label"), CreateSource(fixedCode) + invoiceModels, "MCTM001_PassSource_invoice");
	}

	[Test]
	public void CodeFixTitles_UnderTurkishCulture_KeepTheLettersOfTheTypeNames()
	{
		// Arrange
		using var culture = new CultureScope("tr-TR");

		// Act
		var changeTypeTitle = string.Format(CultureInfo.InvariantCulture, CodeFixResources.ChangeBindingContextTypeTitle, "IdentificationNumber");
		var passSourceTitle = string.Format(CultureInfo.InvariantCulture, CodeFixResources.PassSourceTitle, "invoice", "source");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(changeTypeTitle, Is.EqualTo("Change the binding's type to 'IdentificationNumber'"));
			Assert.That(passSourceTitle, Is.EqualTo("Pass 'invoice' as source"));
		});
	}

	sealed class CultureScope : IDisposable
	{
		readonly CultureInfo originalCulture = CultureInfo.CurrentCulture;
		readonly CultureInfo originalUICulture = CultureInfo.CurrentUICulture;

		public CultureScope(string cultureName)
		{
			CultureInfo.CurrentCulture = new CultureInfo(cultureName);
			CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		}

		public void Dispose()
		{
			CultureInfo.CurrentCulture = originalCulture;
			CultureInfo.CurrentUICulture = originalUICulture;
		}
	}
}
