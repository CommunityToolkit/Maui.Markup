using Microsoft.Maui.Layouts;
namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class NewsDetailPage : BaseContentPage<NewsDetailViewModel>
{
	public NewsDetailPage(NewsDetailViewModel newsDetailViewModel) : base(newsDetailViewModel, newsDetailViewModel.Title)
	{
		this.Bind(TitleProperty, static (NewsDetailViewModel vm) => vm.Title)
			.ShellTabBarIsVisible(false)
			.ShellNavBarHasShadow(false)
			// One color in both themes, so the white text on it stays readable
			.ShellBackgroundColor(AppStyles.ArticleBarColor)
			// Windows puts the back button in the window's title bar, where white can't be read
			.ShellForegroundColor(OperatingSystem.IsWindows() ? null : Colors.White)
			.ShellTitleColor(Colors.White)
			// An icon, not TextOverride: .NET MAUI cuts off more than about four characters on Android
			.ShellBackButtonBehavior(new BackButtonBehavior()
				.IconOverride(new FontImageSource().FontFamily("FontAwesome").Glyph("\uf00d").Size(20).Color(Colors.White))
				.AccessibilityLabel("Close")
				.Command(new AsyncRelayCommand(NavigateBack)));

		Content = new FlexLayout()
			.Direction(FlexDirection.Column)
			.AlignContent(FlexAlignContent.Center)
			.Style(AppStyles.ArticleLayoutStyle)
			// The background still fills the whole screen, only the children stay out of the home indicator's area
			.SafeAreaEdges(SafeAreaRegions.Container)
			.Children(
				new Label()
					.Text("This page hides the tab bar and sets its own navigation bar color and back button.")
					.TextCenter()
					.AlignSelf(FlexAlignSelf.Stretch)
					.Padding(10, 8)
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

	static Task NavigateBack() => Shell.Current.GoToAsync("..");
}