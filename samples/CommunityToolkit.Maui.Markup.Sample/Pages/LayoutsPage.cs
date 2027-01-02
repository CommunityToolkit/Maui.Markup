using Microsoft.Maui.Layouts;
using static CommunityToolkit.Maui.Markup.MarkupValues;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class LayoutsPage : BaseContentPage<LayoutsViewModel>
{
	static readonly string[] topics = [".NET MAUI", "C# Markup", "Hot Reload", "NativeAOT", "Source Generators", "Analyzers"];

	public LayoutsPage(LayoutsViewModel layoutsViewModel) : base(layoutsViewModel, "Layouts")
	{
		var topicStyle = new Style<Label>().StaticResource(Label.PaddingProperty, "TopicPadding");

		Content = new ScrollView()
			.VerticalScrollBarVisibility(ScrollBarVisibility.Never)
			.Content(new VerticalStackLayout()
				.Spacing(16)
				.Padding(OnIdiom(16, tablet: 32, desktop: 32))
				.Children(
					new Label().Text("This page shows the same topics in a ScrollView and in a FlexLayout. Swipe the first row sideways to see all of them."),

					new Label().Text("One row that scrolls sideways").StaticResource(VisualElement.StyleProperty, "Headline"),

					new ScrollView()
						.Orientation(ScrollOrientation.Horizontal)
						.ScrollBarVisibility(ScrollBarVisibility.Never)
						.Content(new StackLayout()
							.Orientation(StackOrientation.Horizontal)
							.Spacing(8)
							.Children([.. topics.Select(topic => CreateTopic(topic, topicStyle))])),

					new Label().Text("Two topics in each row").StaticResource(VisualElement.StyleProperty, "Headline"),

					new Border()
						.Stroke(Colors.Gray)
						.Padding(8)
						.Content(new FlexLayout()
							.Wrap(FlexWrap.Wrap)
							.JustifyContent(FlexJustify.Start)
							.AlignItems(FlexAlignItems.Center)
							.Children([.. topics.Select(topic => CreateTopic(topic, topicStyle).BasisPercentage(50))]))));
	}

	static Label CreateTopic(string topic, Style topicStyle) => new Label().Text(topic).Style(topicStyle);
}