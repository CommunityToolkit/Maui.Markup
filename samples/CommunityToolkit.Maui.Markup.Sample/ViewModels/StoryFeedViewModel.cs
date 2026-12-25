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
		new(6, "katherine", 43, 1_798_050_000, "Show a message when there are no stories", string.Empty),
		new(7, "barbara", 40, 1_798_060_000, "Choose a template for each row", string.Empty),
		new(8, "edsger", 37, 1_798_070_000, "Group stories under a heading", string.Empty),
		new(9, "donald", 34, 1_798_080_000, "Keep the last message in view", string.Empty),
		new(10, "frances", 31, 1_798_090_000, "Swipe through the first steps", string.Empty),
		new(11, "ken", 28, 1_798_100_000, "Dots that follow a carousel", string.Empty),
		new(12, "radia", 25, 1_798_110_000, "Say what an empty list means", string.Empty),
		new(13, "hedy", 22, 1_798_120_000, "Select one story at a time", string.Empty),
		new(14, "tim", 19, 1_798_130_000, "Space the columns apart", string.Empty),
		new(15, "john", 16, 1_798_140_000, "Add a footer below the rows", string.Empty),
		new(16, "anita", 13, 1_798_150_000, "Build a list without XAML", string.Empty),
		new(17, "sophie", 13, 1_798_150_000, "Reuse one card for every column", string.Empty),
		new(18, "claude", 12, 1_798_160_000, "Count the characters in a message", string.Empty),
		new(19, "lynn", 11, 1_798_170_000, "Give each card a visible edge", string.Empty),
		new(20, "vint", 10, 1_798_180_000, "Scroll to see the older stories", string.Empty),
		new(21, "karen", 9, 1_798_190_000, "Keep the header above the grid", string.Empty),
		new(22, "guido", 8, 1_798_200_000, "Bind the list to a view model", string.Empty),
		new(23, "jean", 7, 1_798_210_000, "Clear the selection after a tap", string.Empty),
		new(24, "alonzo", 6, 1_798_220_000, "Write templates as lambdas", string.Empty)
	];
}