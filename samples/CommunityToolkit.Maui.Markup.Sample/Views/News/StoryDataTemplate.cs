using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Views.News;

class StoryDataTemplate() : DataTemplate(CreateGrid)
{
	enum Row { Title, Description, BottomPadding }

	enum Column { Story, Hide }

	static Grid CreateGrid() => new Grid()
		.RowSpacing(1)
		.RowDefinitions(
			(Row.Title, Auto),
			(Row.Description, Auto),
			(Row.BottomPadding, 6))
		.ColumnDefinitions(
			(Column.Story, Star),
			(Column.Hide, Auto))
		.Children(
			new Label { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 }
				.Row(Row.Title).Column(Column.Story)
				.Font(size: 16).AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
				.Top().Padding(10, 0)
				.Bind(Label.TextProperty, static (StoryModel m) => m.Title, mode: BindingMode.OneTime)
				.SemanticHint("The title of the news article."),

			new Label { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 }
				.Row(Row.Description).Column(Column.Story)
				.Font(size: 13).AppThemeBinding(Label.TextColorProperty, AppStyles.SecondaryTextColorLight, AppStyles.SecondaryTextColorDark)
				.Padding(10, 0)
				// StoryModel.ToString() returns the description
				.Bind(Label.TextProperty, static (StoryModel story) => story, mode: BindingMode.OneTime)
				.SemanticHint("The description of the news article."),

			// A button, not a swipe gesture: on Android a swipe gesture on the row takes the tap that opens the story
			new Button { Style = AppStyles.TextButtonStyle }.Text("Hide")
				.Row(Row.Title).RowSpan(2).Column(Column.Hide)
				.Font(size: 13)
				.CenterVertical().Height(44).Paddings(12, 0, 12, 0).Margins(right: 10)
				.BindCommand(
					static (NewsViewModel vm) => vm.HideStoryCommand,
					source: Relative.AncestorBindingContext<NewsViewModel>(),
					parameterGetter: static (StoryModel story) => story,
					parameterBindingMode: BindingMode.OneTime)
				.Bind(SemanticProperties.DescriptionProperty, static (StoryModel story) => story.Title, mode: BindingMode.OneTime, stringFormat: "Hide {0}")
				.SemanticHint("Removes the news article from the list."));
}