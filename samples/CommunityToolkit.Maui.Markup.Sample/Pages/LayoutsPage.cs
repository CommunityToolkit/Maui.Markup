using Microsoft.Maui.Layouts;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class LayoutsPage : BaseContentPage<LayoutsViewModel>
{
	static readonly string[] topics = [".NET MAUI", "C# Markup", "Hot Reload", "NativeAOT", "Source Generators", "Analyzers"];

	public LayoutsPage(LayoutsViewModel layoutsViewModel) : base(layoutsViewModel, "Layouts")
	{
		Build();
	}

	public override void Build()
	{
		Content = new ScrollView()
			.VerticalScrollBarVisibility(ScrollBarVisibility.Never)
			.Content(new VerticalStackLayout()
				.Spacing(16)
				.Padding(16)
				.Children(
					new Label().Text("This page shows the same topics in a ScrollView and in a FlexLayout. Swipe the first row sideways to see all of them."),

					new Label().Text("One row that scrolls sideways").Bold(),

					new ScrollView()
						.Orientation(ScrollOrientation.Horizontal)
						.ScrollBarVisibility(ScrollBarVisibility.Never)
						.Content(new StackLayout()
							.Orientation(StackOrientation.Horizontal)
							.Spacing(8)
							.Children([.. topics.Select(CreateTopic)])),

					new Label().Text("Two topics in each row").Bold(),

					new Border { Stroke = Colors.Gray }
						.Padding(8)
						.Content(new FlexLayout()
							.Wrap(FlexWrap.Wrap)
							.JustifyContent(FlexJustify.Start)
							.AlignItems(FlexAlignItems.Center)
							.Children([.. topics.Select(static topic => CreateTopic(topic).BasisPercentage(50))]))));
	}

	static Label CreateTopic(string topic) => new Label().Text(topic).Padding(8);
}