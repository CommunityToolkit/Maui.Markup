namespace CommunityToolkit.Maui.Markup.Sample.Views.Lists;

sealed class OnboardingStepView : VerticalStackLayout
{
	public OnboardingStepView()
	{
		this.Spacing(8)
			.CenterVertical()
			.Padding(16)
			.Children(
				new Label()
					.Font(size: 28, bold: true)
					.TextCenterHorizontal()
					.Bind(Label.TextProperty, static (OnboardingStep step) => step.Title, mode: BindingMode.OneTime),

				new Label()
					.TextCenterHorizontal()
					.Bind(Label.TextProperty, static (OnboardingStep step) => step.Description, mode: BindingMode.OneTime));
	}
}