using System.ComponentModel;
using System.Globalization;

namespace CommunityToolkit.Maui.Markup;

// .NET MAUI finds the conversion operator of Style<T> with reflection, which is off with NativeAOT and TrimMode=full. There it uses this converter.
sealed class StyleTypeConverter : TypeConverter
{
	public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(Style);

	public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
		=> value is IMauiStyleWrapper wrapper ? wrapper.MauiStyle : base.ConvertTo(context, culture, value, destinationType);
}
