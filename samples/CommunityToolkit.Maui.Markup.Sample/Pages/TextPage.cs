namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class TextPage : BaseContentPage<TextViewModel>
{
	const string longSentence = "C# Markup is a set of fluent helper methods that build a .NET MAUI user interface in code, without any XAML.";

	static readonly Color lightLinkColor = Colors.Blue;
	static readonly Color darkLinkColor = Colors.LightSkyBlue;

	public TextPage(TextViewModel textViewModel) : base(textViewModel, "Text")
	{
		Content = new ScrollView()
			.Content(new VerticalStackLayout()
				.Spacing(10)
				.Padding(16)
				.Children(
					new Label().Text("Fonts, spacing, truncation, alignment, letter case, spans, HTML text and links. Tap a link to open it in the browser."),

					CreateHeading("Fonts"),

					new Label().Text("Bold and italic at once").FontAttributes(FontAttributes.Bold | FontAttributes.Italic),

					new Label().Text("\uf35d").FontFamily("FontAwesome").FontSize(24).SemanticDescription("External link"),

					new Label().Text("Ignores the text size setting of the device").FontAutoScalingEnabled(false),

					CreateHeading("Letter spacing and line height"),

					new Label().Text("Letters spread apart").CharacterSpacing(4),

					new Label().Text(longSentence).LineHeight(1.5),

					CreateHeading("Truncation"),

					new Label().Text(longSentence).LineBreakMode(LineBreakMode.TailTruncation).MaxLines(1),

					new Label().Text(longSentence).LineBreakMode(LineBreakMode.MiddleTruncation).MaxLines(1),

					new Label().Text($"{longSentence} {longSentence}").LineBreakMode(LineBreakMode.TailTruncation).MaxLines(2),

					CreateHeading("Alignment chosen by the value"),

					CreateMessage("Are we still on for lunch?", isMine: false),

					CreateMessage("Yes, see you at noon", isMine: true),

					CreateHeading("Rich text"),

					new Label()
						.FormattedText(
							new Span().Text("A span can be "),
							new Span().Text("bold").FontAttributes(FontAttributes.Bold),
							new Span().Text(", "),
							new Span().Text("colored", Colors.OrangeRed),
							new Span().Text(", "),
							new Span().Text("underlined").Underline(),
							new Span().Text(" or "),
							new Span().Text("struck through").Strikethrough(),
							new Span().Text(".")),

					CreateProduct("Espresso", isNew: false),

					CreateProduct("Oat milk latte", isNew: true),

					new Label()
						.Text("<b>Bold</b> and <i>italic</i> written as HTML")
						.TextType(TextType.Html)
						// Without its own color, HTML text stays black in dark mode on iOS
						.AppThemeColorBinding(Label.TextColorProperty, Colors.Black, Colors.White),

					CreateHeading("Upper and lower case"),

					new Label().Text("Shown in capitals").Uppercase(),

					new Label().Text("SHOWN IN SMALL LETTERS").Lowercase(),

					new Label()
						.FontSize(14)
						// Not a padding, which moves the links' tap areas on iOS: https://github.com/dotnet/maui/issues/42422
						.Margins(top: 16)
						.TextCenterHorizontal()
						.FormattedText(
							new Span().Text("Read the "),
							CreateLink("Markup documentation", "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/markup"),
							new Span().Text(" or the "),
							CreateLink("source code on GitHub", "https://github.com/CommunityToolkit/Maui.Markup"),
							new Span().Text(".")),

					new Label()
						.Text("Get the NuGet package")
						.FontSize(14)
						.TextCenterHorizontal()
						.Hyperlink(new Uri("https://www.nuget.org/packages/CommunityToolkit.Maui.Markup"))
						.AppThemeColorBinding(Label.TextColorProperty, lightLinkColor, darkLinkColor)));
	}

	static Label CreateHeading(string text) => new Label()
		.Text(text)
		.FontSize(18)
		.Bold()
		.Paddings(top: 8)
		.SemanticHeadingLevel(SemanticHeadingLevel.Level2);

	static Label CreateMessage(string text, bool isMine) => new Label()
		.Text(text)
		.HorizontalTextAlignment(isMine ? TextAlignment.End : TextAlignment.Start);

	static Label CreateProduct(string name, bool isNew) => new Label()
		.FormattedText(new Span().Text(name))
		.AddSpans(isNew ? [new Span().Text(" NEW").FontAttributes(FontAttributes.Bold)] : []);

	static Span CreateLink(string text, string url) => new Span()
		.Text(text)
		.AppThemeColorBinding(Span.TextColorProperty, lightLinkColor, darkLinkColor)
		.Hyperlink(new Uri(url));
}