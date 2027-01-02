namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class ImagesPage : BaseContentPage<ImagesViewModel>
{
	public ImagesPage(ImagesViewModel imagesViewModel) : base(imagesViewModel, "Images")
	{
		Content = new ScrollView()
			.Content(new VerticalStackLayout()
				.Spacing(12)
				.Padding(16)
				.Children(
					new Label().Text("Images from an icon font, the web and a stream, and an animated GIF. Press the heart or the colors, and use the switch to play the GIF."),

					CreateHeading("Icon font"),

					new Image()
						.Source(new FontImageSource()
							.Glyph(IconConstants.Star)
							.FontFamily("FontAwesome")
							.Size(48)
							.Color(Colors.DarkOrange))
						.Size(48)
						.SemanticDescription("Star"),

					// An icon without a Color is white, so it needs a color for each theme
					new ImageButton()
						.Source(new FontImageSource()
							.Glyph(IconConstants.Heart)
							.FontFamily("FontAwesome")
							.Size(48)
							.AppThemeBinding(FontImageSource.ColorProperty, Colors.Crimson, Colors.HotPink))
						.Size(48)
						.CenterHorizontal()
						.SemanticDescription("Like")
						.BindCommand(static (ImagesViewModel vm) => vm.LikeCommand, mode: BindingMode.OneTime),

					new Label()
						.TextCenterHorizontal()
						.Bind(Label.TextProperty, static (ImagesViewModel vm) => vm.LikeCount, convert: static (int count) => $"Likes: {count}"),

					CreateHeading("Remote image"),

					new Image()
						.Source(new UriImageSource()
							.Uri(new Uri("https://avatars.githubusercontent.com/u/41346473?s=200&v=4"))
							// For an address whose image can change. Leave caching on for other images
							.CachingEnabled(false))
						.Size(96)
						.SemanticDescription("CommunityToolkit logo"),

					CreateHeading("Image from a stream"),

					new Image()
						.SourceFromStream(static _ => FileSystem.OpenAppPackageFileAsync("stream_picture.png"))
						.Height(140)
						.SemanticDescription("Mountains and the sun"),

					new Label().Text("Press the colors to change them").TextCenterHorizontal(),

					// Without a width, iOS leaves a centered ImageButton 0 wide when its image arrives from a stream
					new ImageButton()
						.Size(240, 80)
						.CenterHorizontal()
						.SemanticDescription("Change the colors")
						.Invoke(ShowGradient)
						.OnClicked(ShowNextGradient),

					CreateHeading("Animated GIF"),

					new Image()
						.Source("bouncing_ball.gif")
						.Height(120)
						.SemanticDescription("Bouncing ball")
						.Bind(Image.IsAnimationPlayingProperty, static (ImagesViewModel vm) => vm.IsAnimationPlaying),

					new Label().Text("Play the animation").TextCenterHorizontal(),

					new Switch()
						.CenterHorizontal()
						.SemanticDescription("Play the animation")
						.Bind(Switch.IsToggledProperty, static (ImagesViewModel vm) => vm.IsAnimationPlaying, static (vm, isToggled) => vm.IsAnimationPlaying = isToggled)));
	}

	static Label CreateHeading(string text) => new Label().Text(text).Font(size: 18, bold: true);

	void ShowNextGradient(ImageButton imageButton, EventArgs e)
	{
		BindingContext.ShowNextGradient();
		ShowGradient(imageButton);
	}

	void ShowGradient(ImageButton imageButton)
	{
		var bitmap = BindingContext.GradientBitmap;
		imageButton.SourceFromStream(() => new MemoryStream(bitmap));
	}
}