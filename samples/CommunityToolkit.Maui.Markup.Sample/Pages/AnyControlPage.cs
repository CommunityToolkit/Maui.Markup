using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.Sample.Views.AnyControl;
using CommunityToolkit.Maui.Views;

// The attribute can't go on a class from another library, so it names the control
[assembly: GenerateMarkupExtensions(typeof(Expander))]
[assembly: GenerateMarkupExtensions(typeof(AvatarView))]

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class AnyControlPage : BaseContentPage<AnyControlViewModel>
{
	public AnyControlPage(AnyControlViewModel anyControlViewModel) : base(anyControlViewModel, "Any Control")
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
					.ToolTipText("Order total"),

				new BoxView()
					.Height(1)
					.BackgroundColor(Colors.Grey)
					.HideFromScreenReader(),

				new Border()
					.Content(new Label().Text("Thank you for your order").TextCenter())
					.Padding(16, 12)
					.MaxWidth(480)
					// A shadow follows what the view draws, so without a background only the text casts one
					.BackgroundColor(light: Colors.White, dark: Colors.DarkSlateGray)
					.Shadow(Colors.Black, offsetY: 4, radius: 8, opacity: 0.3),

				new AvatarView()
					.Text("AB")
					.TextColor(Colors.White)
					.BackgroundColor(Colors.DarkSlateBlue))
			.Padding(16, 16, 16, 32);
	}
}