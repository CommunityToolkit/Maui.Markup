using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class OnboardingPage : BaseContentPage<OnboardingViewModel>
{
	public OnboardingPage(OnboardingViewModel onboardingViewModel) : base(onboardingViewModel, "Onboarding")
	{
		Content = new Grid()
			.RowDefinitions(
				(Row.Steps, Star),
				(Row.Dots, Auto))
			.Padding(16)
			.Children(
				new CarouselView()
					.Row(Row.Steps).Column(0)
					.Assign(out CarouselView steps)
					.Loop(false)
					.PeekAreaInsets(new Thickness(24, 0))
					.ItemTemplate(() => new OnboardingStepView())
					.Bind(ItemsView.ItemsSourceProperty, static (OnboardingViewModel vm) => vm.Steps),

				new IndicatorView()
					.Row(Row.Dots).Column(0)
					.LinkTo(steps)
					.IndicatorColor(Colors.LightGray)
					.SelectedIndicatorColor(Colors.DarkOrange)
					.IndicatorSize(12)
					.CenterHorizontal());
	}

	enum Row { Steps, Dots }
}