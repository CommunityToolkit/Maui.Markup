using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class SubmitStoryPage : BaseContentPage<SubmitStoryViewModel>
{
	enum Row { Heading, Description, Title, TitlePrefix, Link, Text, Submit }

	enum Column { Label, Input }

	static readonly string[] titlePrefixes = ["Ask HN", "Show HN", "Tell HN"];

	public SubmitStoryPage(SubmitStoryViewModel submitStoryViewModel) : base(submitStoryViewModel, "Submit")
	{
		// A form this tall doesn't fit a phone in landscape or above the keyboard, so it has to scroll
		Content = new ScrollView()
			.Content(new Grid()
				.RowDefinitions(
					(Row.Heading, Auto),
					(Row.Description, Auto),
					(Row.Title, Auto),
					(Row.TitlePrefix, Auto),
					(Row.Link, Auto),
					(Row.Text, Star),
					(Row.Submit, Auto))
				.ColumnDefinitions(
					(Column.Label, Auto),
					(Column.Input, Star))
				.Spacing(12)
				.Padding(16)
				.Children(
					new Image().Source("dotnet_bot.png")
						.Row(Row.Heading, Row.Description).Column(Column.Label)
						.Size(48)
						.AutomationIsInAccessibleTree(false),

					CreateLabel("Submit a Story")
						.Row(Row.Heading).Column(Column.Input)
						.Font(size: 20, bold: true),

					CreateLabel("Share a link, a question, or both")
						.Row(Row.Description).Column(Column.Input),

					CreateLabel("Title")
						.Row(Row.Title).Column(Column.Label)
						.CenterVertical(),

					new Entry()
						.Row(Row.Title).Column(Column.Input)
						.Placeholder("Show HN: My App")
						.SemanticDescription("Title")
						.Bind(Entry.TextProperty, static (SubmitStoryViewModel vm) => vm.Title, static (vm, title) => vm.Title = title),

					new Grid()
						.Row(Row.TitlePrefix).Column(Column.Input)
						.ColumnDefinitions(Repeat(Star, titlePrefixes.Length))
						.ColumnSpacing(8)
						.Children([.. titlePrefixes.Select(CreateTitlePrefixButton)]),

					CreateLabel("Link")
						.Row(Row.Link).Column(Column.Label)
						.CenterVertical(),

					new Entry { Keyboard = Keyboard.Url }
						.Row(Row.Link).Column(Column.Input)
						.Placeholder("https://")
						.SemanticDescription("Link")
						.Bind(Entry.TextProperty, static (SubmitStoryViewModel vm) => vm.Url, static (vm, url) => vm.Url = url),

					CreateLabel("Text")
						.Row(Row.Text).Column(Column.Label),

					new Editor()
						.Row(Row.Text).Column(Column.Input)
						.Placeholder("Optional details")
						.SemanticDescription("Text")
						.MinHeight(100)
						.Bind(Editor.TextProperty, static (SubmitStoryViewModel vm) => vm.Text, static (vm, text) => vm.Text = text),

					new Button()
						.Row(Row.Submit).Column(Column.Label, Column.Input)
						.Text("Submit")
						.Style(AppStyles.ButtonStyle)
						.Invoke(button => button.Clicked += HandleSubmitClicked)));
	}

	static Label CreateLabel(string text) => new Label()
		.Text(text)
		.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark);

	Button CreateTitlePrefixButton(string titlePrefix, int column) => new Button()
		.Row(0).Column(column)
		.Text(titlePrefix)
		.Style(AppStyles.ButtonStyle)
		.Invoke(button => button.Clicked += (_, _) => StartTitleWith(titlePrefix));

	void StartTitleWith(string titlePrefix)
	{
		var title = BindingContext.Title ?? string.Empty;
		var previousPrefix = titlePrefixes.Select(static prefix => $"{prefix}: ").FirstOrDefault(prefix => title.StartsWith(prefix, StringComparison.Ordinal));
		BindingContext.Title = $"{titlePrefix}: {title[(previousPrefix?.Length ?? 0)..]}";
	}

	async void HandleSubmitClicked(object? sender, EventArgs e) =>
		await DisplayAlertAsync("Nothing Was Sent", $"This sample only shows the form. Your title: {BindingContext.Title}", "OK");
}