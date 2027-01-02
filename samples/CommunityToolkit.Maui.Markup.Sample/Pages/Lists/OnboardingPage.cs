using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class OnboardingPage : BaseContentPage<OnboardingViewModel>
{
	public OnboardingPage(OnboardingViewModel onboardingViewModel) : base(onboardingViewModel, "Onboarding")
	{
		Content = new Grid()
			.RowDefinitions(
				(Row.Header, Auto),
				(Row.Steps, Star),
				(Row.Dots, Auto))
			.Padding(16)
			.Children(
				new Label()
					.Text("A short introduction in a CarouselView. Swipe or press a dot to change the step.")
					.Row(Row.Header).Column(0),

				new CarouselView()
					.Row(Row.Steps).Column(0)
					.Assign(out CarouselView steps)
					.Loop(false)
					.ItemTemplate(() => new OnboardingStepView())
					.Bind(ItemsView.ItemsSourceProperty, static (OnboardingViewModel vm) => vm.Steps),

				new IndicatorView()
					.Row(Row.Dots).Column(0)
					.LinkTo(steps)
					.IndicatorColor(Colors.Gray)
					.SelectedIndicatorColor(Colors.DarkOrange)
					.IndicatorSize(12)
					.CenterHorizontal());
	}

	enum Row { Header, Steps, Dots }
}