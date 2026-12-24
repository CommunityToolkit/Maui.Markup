using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Views.News;

class StoryDataTemplate() : DataTemplate(CreateGrid)
{
	enum Row { Title, Description, BottomPadding }

	static Grid CreateGrid() => new Grid()
		.RowSpacing(1)
		.RowDefinitions(
			(Row.Title, Auto),
			(Row.Description, Auto),
			(Row.BottomPadding, 6))
		.Children(
			new Label { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 }
				.Row(Row.Title).Column(0)
				.Font(size: 16).AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
				.Top().Padding(10, 0)
				.Bind(Label.TextProperty, static (StoryModel m) => m.Title, mode: BindingMode.OneTime)
				.SemanticHint("The title of the news article."),

			new Label { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 }
				.Row(Row.Description).Column(0)
				.Font(size: 13).AppThemeBinding(Label.TextColorProperty, AppStyles.SecondaryTextColorLight, AppStyles.SecondaryTextColorDark)
				.Padding(10, 0)
				// StoryModel.ToString() returns the description
				.Bind(Label.TextProperty, static (StoryModel story) => story, mode: BindingMode.OneTime)
				.SemanticHint("The description of the news article."));
}