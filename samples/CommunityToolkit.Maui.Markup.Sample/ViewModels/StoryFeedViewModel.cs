namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class StoryFeedViewModel : BaseViewModel
{
	public IReadOnlyList<StoryModel> Stories { get; } =
	[
		new(1, "ada", 128, 1_798_000_000, "Write a list in C#", string.Empty),
		new(2, "grace", 96, 1_798_010_000, "Open a story with one tap", string.Empty),
		new(3, "linus", 72, 1_798_020_000, "Two columns, no XAML", string.Empty),
		new(4, "margaret", 64, 1_798_030_000, "A header that scrolls with the stories", string.Empty),
		new(5, "alan", 51, 1_798_040_000, "One row template for every story", string.Empty),
		new(6, "katherine", 43, 1_798_050_000, "Show a message when there are no stories", string.Empty)
	];
}