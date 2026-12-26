using System.ComponentModel;
using System.Net;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class WebViewExtensionsTests : BaseMarkupTestFixture<WebView>
{
	const string html = "<h1>Help</h1>";
	const string baseUrl = "https://example.com/";
	const string address = "https://example.com/account";

	[TestCase(null)]
	[TestCase(baseUrl)]
	public void SourceFromHtml_SetsAnHtmlSourceAndReturnsTheSameWebView(string? expectedBaseUrl)
	{
		// Act
		var result = Bindable.SourceFromHtml(html, expectedBaseUrl);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(Bindable));
			Assert.That(Bindable.Source, Is.TypeOf<HtmlWebViewSource>());
			Assert.That(((HtmlWebViewSource)Bindable.Source).Html, Is.EqualTo(html));
			Assert.That(((HtmlWebViewSource)Bindable.Source).BaseUrl, Is.EqualTo(expectedBaseUrl));
		}
	}

	[Test]
	public void SourceFromHtml_CalledWithoutBaseUrl_LeavesTheBaseUrlUnset()
	{
		// Act
		Bindable.SourceFromHtml(html);

		// Assert
		Assert.That(((HtmlWebViewSource)Bindable.Source).BaseUrl, Is.Null);
	}

	[Test]
	public void SourceFromHtml_CalledTwice_ReplacesTheSource()
	{
		// Arrange
		Bindable.SourceFromHtml(html, baseUrl);
		var firstSource = Bindable.Source;

		// Act
		Bindable.SourceFromHtml("<p>Second</p>");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Source, Is.Not.SameAs(firstSource));
			Assert.That(((HtmlWebViewSource)Bindable.Source).Html, Is.EqualTo("<p>Second</p>"));
			Assert.That(((HtmlWebViewSource)Bindable.Source).BaseUrl, Is.Null);
		}
	}

	[TestCase(null)]
	[TestCase("")]
	public void SourceFromHtml_NullOrEmptyHtml_SetsAnHtmlSourceWithThatHtml(string? nullOrEmptyHtml)
	{
		// Arrange
		Bindable.SourceFromHtml(html);

		// Act
		Bindable.SourceFromHtml(nullOrEmptyHtml);

		// Assert
		Assert.That(Bindable.Source, Is.TypeOf<HtmlWebViewSource>().With.Property(nameof(HtmlWebViewSource.Html)).EqualTo(nullOrEmptyHtml));
	}

	[Test]
	public void SupportDerivedFromWebView_KeepsTheTypeThroughTheChain()
	{
		// Arrange
		var cookies = new CookieContainer();

		// Act
		DerivedWebView webView = new DerivedWebView()
			.Source(address)
			.UserAgent("App/1.0")
			.Cookies(cookies)
			.SourceFromHtml(html);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(webView.UserAgent, Is.EqualTo("App/1.0"));
			Assert.That(webView.Cookies, Is.SameAs(cookies));
			Assert.That(((HtmlWebViewSource)webView.Source).Html, Is.EqualTo(html));
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public void SourceFromHtml_UnderATurkicCulture_KeepsEveryLetter(string cultureName)
	{
		// Arrange
		const string turkicHtml = "<I>Info</I> ıİ";
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new(cultureName);

		// Act
		Bindable.SourceFromHtml(turkicHtml, baseUrl);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((HtmlWebViewSource)Bindable.Source).Html, Is.EqualTo(turkicHtml));
			Assert.That(((HtmlWebViewSource)Bindable.Source).BaseUrl, Is.EqualTo(baseUrl));
		}
	}

	[Test]
	public void Source_StringAndUri_SetWhatTheInitializerSets()
	{
		// Arrange
		var uri = new Uri(address);
		var expectedFromString = new WebView { Source = address };
		var expectedFromUri = new WebView { Source = uri };

		// Act
		var fromString = new WebView().Source(address);
		var fromUri = new WebView().Source(uri);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((UrlWebViewSource)fromString.Source).Url, Is.EqualTo(((UrlWebViewSource)expectedFromString.Source).Url));
			Assert.That(((UrlWebViewSource)fromUri.Source).Url, Is.EqualTo(((UrlWebViewSource)expectedFromUri.Source).Url));
		}
	}

	[Test]
	public void Source_Null_ClearsTheSource()
	{
		// Arrange
		Bindable.Source(address);

		// Act
		Bindable.Source(null);

		// Assert
		Assert.That(Bindable.Source, Is.Null);
	}

	[Test]
	public void Source_NullStringVariable_SetsAUrlSourceWithoutAUrl()
	{
		// Arrange
		string? url = null;

		// Act
		Bindable.Source(url);

		// Assert
		Assert.That(Bindable.Source, Is.TypeOf<UrlWebViewSource>().With.Property(nameof(UrlWebViewSource.Url)).Null);
	}

	[Test]
	public void Cookies_Container_KeepsTheSameInstance()
	{
		// Arrange
		var cookies = new CookieContainer();

		// Act
		Bindable.Cookies(cookies);

		// Assert
		Assert.That(Bindable.Cookies, Is.SameAs(cookies));
	}

	[Test]
	public void Cookies_Null_ClearsTheContainer()
	{
		// Arrange
		Bindable.Cookies(new CookieContainer());

		// Act
		Bindable.Cookies(null);

		// Assert
		Assert.That(Bindable.Cookies, Is.Null);
	}

	[Test]
	public void UserAgent_Null_KeepsTheValueThatWasSet()
	{
		// Arrange
		Bindable.UserAgent("App/1.0");

		// Act
		Bindable.UserAgent(null);

		// Assert
		Assert.That(Bindable.UserAgent, Is.EqualTo("App/1.0"));
	}

	[Test]
	public void Source_BoundHtmlSource_ShowsTheViewModelsTextOfThePage()
	{
		// Arrange
		var viewModel = new ViewModel { Html = html };
		var webView = new WebView().Source(new HtmlWebViewSource().Bind(HtmlWebViewSource.HtmlProperty, static (ViewModel vm) => vm.Html));

		// Act
		_ = new ContentPage { BindingContext = viewModel, Content = webView };
		var htmlBeforeTheChange = ((HtmlWebViewSource)webView.Source).Html;
		viewModel.Html = "<p>Changed</p>";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(htmlBeforeTheChange, Is.EqualTo(html));
			Assert.That(((HtmlWebViewSource)webView.Source).Html, Is.EqualTo("<p>Changed</p>"));
		}
	}

	sealed class DerivedWebView : WebView;

	sealed class ViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string Html
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Html)));
			}
		} = "";
	}
}