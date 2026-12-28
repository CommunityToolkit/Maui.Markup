namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class TopicsTabbedPage : TabbedPage
{
	static readonly TopicModel[] topics =
	[
		new("Layouts", "\uf009", "Grid, stacks and FlexLayout"),
		new("Bindings", "\uf0c1", "Typed bindings without strings"),
		new("Styles", "\uf1fc", "Colors and fonts that follow light and dark")
	];

	public TopicsTabbedPage()
	{
		this.ThemedTabColors()
			.ItemTemplate(CreateTopicTab)
			.ItemsSource(topics);
	}

	NavigationPage CreateTopicTab() => new NavigationPage(new TopicPage(showLastTopic: () => this.SelectedItem(topics[^1])))
		.Bind(Page.TitleProperty, static (TopicModel topic) => topic.Name)
		.Bind(
			Page.IconImageSourceProperty,
			static (TopicModel topic) => topic.Glyph,
			convert: static glyph => new FontImageSource { FontFamily = "FontAwesome", Glyph = glyph, Size = 22 });
}