namespace CommunityToolkit.Maui.Markup.Sample.Services;

// Resources/Raw/web/tools.html calls this method by its name
sealed class TemperatureConverter(CultureInfo culture)
{
	public string DescribeInFahrenheit(double celsius) =>
		string.Format(culture, "C# says {0:0.##} °C is {1:0.##} °F", celsius, celsius * 9 / 5 + 32);
}