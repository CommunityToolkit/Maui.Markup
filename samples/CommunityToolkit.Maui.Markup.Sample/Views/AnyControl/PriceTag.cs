namespace CommunityToolkit.Maui.Markup.Sample.Views.AnyControl;

[GenerateMarkupExtensions]
sealed partial class PriceTag : Label
{
	public static readonly BindableProperty AmountProperty =
		BindableProperty.Create(nameof(Amount), typeof(double), typeof(PriceTag), 0d, propertyChanged: OnPricePropertyChanged);

	public static readonly BindableProperty CurrencyProperty =
		BindableProperty.Create(nameof(Currency), typeof(string), typeof(PriceTag), string.Empty, propertyChanged: OnPricePropertyChanged);

	public double Amount
	{
		get => (double)GetValue(AmountProperty);
		set => SetValue(AmountProperty, value);
	}

	public string Currency
	{
		get => (string)GetValue(CurrencyProperty);
		set => SetValue(CurrencyProperty, value);
	}

	static void OnPricePropertyChanged(BindableObject bindable, object oldValue, object newValue)
	{
		var priceTag = (PriceTag)bindable;
		priceTag.Text = string.Create(CultureInfo.CurrentCulture, $"{priceTag.Amount:N2} {priceTag.Currency}");
	}
}