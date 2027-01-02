using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class WebViewsPage : BaseContentPage<WebViewsViewModel>
{
	public WebViewsPage(WebViewsViewModel webViewsViewModel) : base(webViewsViewModel, "Web Views")
	{
		// A web view has no size of its own, so each one gets a Star row
		Content = new Grid()
			.RowDefinitions(
				(Row.Header, Auto),
				(Row.HtmlHeading, Auto),
				(Row.Html, Star),
				(Row.HybridHeading, Auto),
				(Row.Hybrid, Star))
			.RowSpacing(8)
			.Padding(16)
			.Children(
				new Label()
					.Row(Row.Header).Column(0)
					.Text("The top web view shows HTML from C#. In the bottom one, type a temperature and press Convert to Fahrenheit, and C# answers.")
					.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark),

				CreateHeading("HTML from C#")
					.Row(Row.HtmlHeading).Column(0),

				new WebView()
					.Row(Row.Html).Column(0)
					.UserAgent("MarkupSample/1.0")
					.SourceFromHtml(BindingContext.PageDetailsHtml, baseUrl: "https://example.com/"),

				CreateHeading("JavaScript calls C#")
					.Row(Row.HybridHeading).Column(0),

				// The page is Resources/Raw/web/tools.html
				new HybridWebView()
					.Row(Row.Hybrid).Column(0)
					.DefaultFile("tools.html")
					.HybridRoot("web")
					.Invoke(static hybridWebView => hybridWebView.SetInvokeJavaScriptTarget(new TemperatureConverter(CultureInfo.CurrentCulture), WebViewsJsonContext.Default)));
	}

	enum Row { Header, HtmlHeading, Html, HybridHeading, Hybrid }

	static Label CreateHeading(string text) => new Label()
		.Text(text)
		.Bold()
		.SemanticHeadingLevel(SemanticHeadingLevel.Level2)
		.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark);
}