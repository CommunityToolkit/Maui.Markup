using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.Sample.Views.AnyControl;
using CommunityToolkit.Maui.Views;

// The attribute can't go on a class from another library, so it names the control
[assembly: GenerateMarkupExtensions(typeof(Expander))]
[assembly: GenerateMarkupExtensions(typeof(AvatarView))]

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class AnyControlPage : BaseContentPage<AnyControlViewModel>
{
	public AnyControlPage(AnyControlViewModel anyControlViewModel) : base(anyControlViewModel, "Any Control")
	{
		Build();
	}

	public override void Build()
	{
		Content = new VerticalStackLayout()
			.Spacing(16)
			.Children(
				new Label().Text("This page uses Markup methods on controls from another library and from this app. Tap \"Order Details\" to close and open it."),

				new Expander()
					.IsExpanded(true)
					.Header(new Label().Text("Order Details").Bold())
					// Expander hides ContentView.Content with `new`, so Markup's Content() would set the hidden property
					.Set(Expander.ContentProperty, new Label().Text("Two items")),

				new PriceTag()
					.Amount(9.99)
					.Currency("EUR")
					.TextCenterHorizontal()
					// Markup has no method for this attached property
					.Set(ToolTipProperties.TextProperty, "Order total"),

				new AvatarView()
					.Text("AB")
					.TextColor(Colors.White)
					.BackgroundColor(Colors.DarkSlateBlue))
			.Padding(16);
	}
}