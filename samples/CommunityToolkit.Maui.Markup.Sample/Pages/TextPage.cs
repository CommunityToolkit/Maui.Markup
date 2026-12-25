using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class TextPage : BaseContentPage<TextViewModel>
{
	const string longSentence = "C# Markup is a set of fluent helper methods that build a .NET MAUI user interface in code, without any XAML.";

	enum Row { Coffee, Sandwich }

	enum Column { Item, Price }

	public TextPage(TextViewModel textViewModel) : base(textViewModel, "Text")
	{
		Content = new ScrollView()
			.Content(new VerticalStackLayout()
				.Spacing(10)
				.Padding(16)
				.Children(
					CreateHeading("Fonts"),

					new Label().Text("Bold and italic at once").FontAttributes(FontAttributes.Bold | FontAttributes.Italic),

					new Label().Text("\uf35d").FontFamily("FontAwesome").FontSize(24),

					new Label().Text("Ignores the text size setting of the device").FontAutoScalingEnabled(false),

					CreateHeading("Letter spacing and line height"),

					new Label().Text("Letters spread apart").CharacterSpacing(4),

					new Label().Text(longSentence).LineHeight(1.5),

					CreateHeading("Truncation"),

					new Label().Text(longSentence).LineBreakMode(LineBreakMode.TailTruncation).MaxLines(1),

					new Label().Text(longSentence).LineBreakMode(LineBreakMode.MiddleTruncation).MaxLines(1),

					new Label().Text($"{longSentence} {longSentence}").LineBreakMode(LineBreakMode.TailTruncation).MaxLines(2),

					CreateHeading("Alignment chosen by the value"),

					new Grid()
						.RowDefinitions(
							(Row.Coffee, Auto),
							(Row.Sandwich, Auto))
						.ColumnDefinitions(
							(Column.Item, Star),
							(Column.Price, Star))
						.RowSpacing(4)
						.Children(
							CreateCell("Coffee").Row(Row.Coffee).Column(Column.Item),
							CreateCell(4.50m).Row(Row.Coffee).Column(Column.Price),
							CreateCell("Sandwich").Row(Row.Sandwich).Column(Column.Item),
							CreateCell(12.25m).Row(Row.Sandwich).Column(Column.Price)),

					CreateHeading("Rich text"),

					new Label()
						.FormattedText(
							new Span().Text("A span can be "),
							new Span().Text("bold").FontAttributes(FontAttributes.Bold),
							new Span().Text(", "),
							new Span().Text("colored", Colors.OrangeRed),
							new Span().Text(" or "),
							new Span().Text("struck through").Strikethrough(),
							new Span().Text(". "))
						.AddSpans(new Span().Text("AddSpans keeps them and adds this one.").Underline()),

					CreateHeading("Upper and lower case"),

					new Label().Text("Shown in capitals").Uppercase(),

					new Label().Text("SHOWN IN SMALL LETTERS").Lowercase(),

					new Label()
						.FontSize(14)
						// Not a padding: on iOS, .NET MAUI would then place the links' tap areas above their text
						.Margins(top: 16)
						.TextCenterHorizontal()
						.FormattedText(
							new Span().Text("Read the "),
							CreateLink("Markup documentation", "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/markup"),
							new Span().Text(" or the "),
							CreateLink("source code on GitHub", "https://github.com/CommunityToolkit/Maui.Markup"),
							new Span().Text("."))));
	}

	static Label CreateHeading(string text) => new Label().Text(text).FontSize(18).Bold().Paddings(top: 8);

	static Label CreateCell(object value) => new Label()
		.Text(string.Format(CultureInfo.CurrentCulture, "{0:N2}", value))
		.HorizontalTextAlignment(value is decimal ? TextAlignment.End : TextAlignment.Start);

	static Span CreateLink(string text, string url) => new Span()
		.Text(text, Colors.DodgerBlue)
		.Hyperlink(new Uri(url));
}