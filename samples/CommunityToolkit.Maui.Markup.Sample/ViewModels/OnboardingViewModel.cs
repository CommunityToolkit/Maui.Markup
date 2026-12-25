namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class OnboardingViewModel : BaseViewModel
{
	public IReadOnlyList<OnboardingStep> Steps { get; } =
	[
		new("Welcome", "Swipe to see the next step."),
		new("Follow the dots", "The dots show which step you are on."),
		new("Tap a dot", "The carousel moves to that step.")
	];
}