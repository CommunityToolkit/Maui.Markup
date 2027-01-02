using static Microsoft.Maui.Controls.Button.ButtonContentLayout;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class ButtonsPage : BaseContentPage<ButtonsViewModel>
{
	public ButtonsPage(ButtonsViewModel buttonsViewModel) : base(buttonsViewModel, "Buttons")
	{
		Content = new ScrollView()
			.Content(new VerticalStackLayout()
				.Spacing(12)
				.Padding(16)
				.Children(
					new Label().Text("Buttons with borders, icons and commands. Press \"Press me\" or the star to see its name below the first button."),

					CreateHeading("Command with a parameter"),

					new Button()
						.Text("Press me")
						.Style(AppStyles.ButtonStyle)
						.Command(BindingContext.PressCommand, "Press me"),

					new Label()
						.TextCenterHorizontal()
						.Bind(Label.TextProperty, static (ButtonsViewModel vm) => vm.LastPressedDescription),

					CreateHeading("Filled, outlined and rounded"),

					new Button()
						.Text("Filled")
						.Style(AppStyles.ButtonStyle),

					new Button()
						.Text("Outlined")
						.BackgroundColor(Colors.Transparent)
						.AppThemeBinding(Button.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						.BorderColor(AppStyles.OutlineColor)
						.BorderWidth(2),

					new Button()
						.Text("Rounded")
						.Style(AppStyles.ButtonStyle)
						.CornerRadius(12),

					CreateHeading("Icon and text"),

					CreateIconButton("Icon on the left")
						.ContentLayout(ImagePosition.Left),

					CreateIconButton("Icon on top")
						.ContentLayout(ImagePosition.Top, 4),

					CreateIconButton("Icon on the right")
						.ContentLayout(ImagePosition.Right, 16),

					CreateIconButton("Icon at the bottom")
						.ContentLayout(ImagePosition.Bottom, 4),

					CreateHeading("Styled text"),

					new Button()
						.Text("Bold and uppercase")
						.Style(AppStyles.ButtonStyle)
						.FontAttributes(FontAttributes.Bold)
						.CharacterSpacing(2)
						.TextTransform(TextTransform.Uppercase),

					CreateHeading("A long caption that wraps"),

					new Button()
						.Text("This caption is too long for one line, so LineBreakMode wraps it onto the next line of the button")
						.Style(AppStyles.ButtonStyle)
						.LineBreakMode(LineBreakMode.WordWrap)
						.Width(280)
						.CenterHorizontal(),

					CreateHeading("Image only"),

					new ImageButton()
						.Source("button_star.png")
						.SemanticDescription("Favorite")
						.Size(56)
						.Padding(12)
						.CornerRadius(28)
						.BorderColor(AppStyles.OutlineColor)
						.BorderWidth(2)
						.CenterHorizontal()
						.Command(BindingContext.PressCommand, "Favorite")));
	}

	static Label CreateHeading(string text) => new Label().Text(text).Bold();

	static Button CreateIconButton(string text) => new Button()
		.Text(text)
		.Style(AppStyles.ButtonStyle)
		.ImageSource("button_star.png");
}