using Microsoft.Maui.Layouts;
namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class NewsDetailPage : BaseContentPage<NewsDetailViewModel>
{
	public NewsDetailPage(NewsDetailViewModel newsDetailViewModel) : base(newsDetailViewModel, newsDetailViewModel.Title)
	{
		this.Bind(TitleProperty, static (NewsDetailViewModel vm) => vm.Title);

		Build();
	}

	public override void Build()
	{
		Content = new FlexLayout()
			.Direction(FlexDirection.Column)
			.AlignContent(FlexAlignContent.Center)
			.Style(AppStyles.ArticleLayoutStyle)
			// The background still fills the whole screen, only the children stay out of the home indicator's area
			.SafeAreaEdges(SafeAreaRegions.Container)
			.Children(
				new Label()
					.Text("This page shows the story in a WebView. Tap the button to open it in your browser.")
					.AlignSelf(FlexAlignSelf.Stretch)
					.Padding(16, 8)
					.Style(AppStyles.LabelStyle),

				new WebView()
					// Without a basis, the web page's full height pushes the button and the score off a rotated screen
					.Basis(0).Grow(1).AlignSelf(FlexAlignSelf.Stretch)
					.Bind(WebView.SourceProperty, static (NewsDetailViewModel vm) => vm.Uri, mode: BindingMode.OneWay),

				new Button()
					.Text("Launch in Browser \uf35d")
					.Font(size: 20, family: "FontAwesome")
					.Basis(50)
					.Style(AppStyles.ButtonStyle)
					.BindCommand(static (NewsDetailViewModel vm) => vm.OpenBrowserCommand, mode: BindingMode.OneWay)
					.SemanticHint("Launches the news article in the devices browser."),

				new Label()
					.TextCenter()
					.AlignSelf(FlexAlignSelf.Stretch)
					.Paddings(bottom: 20)
					.Style(AppStyles.LabelStyle)
					.Bind(Label.TextProperty, static (NewsDetailViewModel vm) => vm.ScoreDescription, mode: BindingMode.OneWay)
					.SemanticHint("Displays the score of the news article."));
	}
}