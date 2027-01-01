using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class SubmitStoryPage : BaseContentPage<SubmitStoryViewModel>
{
	public SubmitStoryPage(SubmitStoryViewModel submitStoryViewModel) : base(submitStoryViewModel, "Submit")
	{
		// A form this tall doesn't fit a phone in landscape or above the keyboard, so it has to scroll
		Content = new ScrollView()
			.Content(new Grid()
				.RowDefinitions(
					(Row.Introduction, Auto),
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
					CreateLabel("This page places a form in a Grid with named rows and columns. Fill it in and tap Submit: nothing is sent.")
						.Row(Row.Introduction).Column(Column.Label, Column.Input),

					new Image().Source("dotnet_bot.png")
						.Row(Row.Heading, Row.Description).Column(Column.Label)
						.Size(48)
						.HideFromScreenReader(),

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
						.Placeholder("Such as Show HN: My App")
						.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark)
						.ScreenReaderName("Title")
						.Bind(Entry.TextProperty, static (SubmitStoryViewModel vm) => vm.Title, static (vm, title) => vm.Title = title),

					new Grid()
						.Row(Row.TitlePrefix).Column(Column.Input)
						.ColumnDefinitions(Repeat(Star, SubmitStoryViewModel.TitlePrefixes.Count))
						.ColumnSpacing(8)
						.Children([.. SubmitStoryViewModel.TitlePrefixes.Select(CreateTitlePrefixButton)]),

					CreateLabel("Link")
						.Row(Row.Link).Column(Column.Label)
						.CenterVertical(),

					new Entry()
						.Row(Row.Link).Column(Column.Input)
						.Placeholder("Paste a link")
						.Keyboard(Keyboard.Url)
						.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark)
						.ScreenReaderName("Link")
						.Bind(Entry.TextProperty, static (SubmitStoryViewModel vm) => vm.Url, static (vm, url) => vm.Url = url),

					CreateLabel("Text")
						.Row(Row.Text).Column(Column.Label),

					new Editor()
						.Row(Row.Text).Column(Column.Input)
						.Placeholder("Optional details")
						.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark)
						.ScreenReaderName("Text")
						.MinHeight(100)
						.Bind(Editor.TextProperty, static (SubmitStoryViewModel vm) => vm.Text, static (vm, text) => vm.Text = text),

					new Button()
						.Row(Row.Submit).Column(Column.Label, Column.Input)
						.Text("Submit")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(ShowNothingWasSent)));
	}

	enum Row { Introduction, Heading, Description, Title, TitlePrefix, Link, Text, Submit }

	enum Column { Label, Input }

	static Label CreateLabel(string text) => new Label()
		.Text(text)
		.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark);

	static Button CreateTitlePrefixButton(string titlePrefix, int column) => new Button()
		.Row(0).Column(column)
		.Text(titlePrefix)
		.CommandParameter(titlePrefix)
		.Style(AppStyles.ButtonStyle)
		.BindCommand(static (SubmitStoryViewModel vm) => vm.StartTitleWithCommand, mode: BindingMode.OneTime);

	Task ShowNothingWasSent() =>
		DisplayAlertAsync("Nothing Was Sent", $"This sample only shows the form. Your title: {BindingContext.Title}", "OK");
}