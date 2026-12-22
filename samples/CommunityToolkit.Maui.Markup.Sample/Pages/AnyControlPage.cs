using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.Sample.Views.AnyControl;
using CommunityToolkit.Maui.Views;

// The attribute can't go on a class from another library, so it names the control
[assembly: GenerateMarkupExtensions(typeof(Expander))]

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class AnyControlPage : BaseContentPage<AnyControlViewModel>
{
	public AnyControlPage(AnyControlViewModel anyControlViewModel) : base(anyControlViewModel, "Any Control")
	{
		Content = new VerticalStackLayout
		{
			Spacing = 16,
			Children =
			{
				new Expander()
					.IsExpanded(true)
					.Header(new Label().Text("Order Details").Bold())
					// Expander hides ContentView.Content with `new`, so it gets no Content() method
					.Set(Expander.ContentProperty, new Label().Text("Two items")),

				new PriceTag()
					.Amount(9.99)
					.Currency("EUR")
					.TextCenterHorizontal()
					// Attached properties have no method of their own
					.Set(ToolTipProperties.TextProperty, "Order total")
			}
		}.Padding(16);
	}
}