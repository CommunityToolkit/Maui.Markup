using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>The names of the properties that a Markup method sets. The analyzers and the rebuild after a Hot Reload both need them</summary>
static class MarkupMethodPropertyNames
{
	// Only the methods that aren't named after the one property they set. A test runs every Markup method and fails when one is missing here.
	public static ImmutableArray<string> Get(string method, int valueCount) => (method, valueCount) switch
	{
		_ when SetsCommand(method, valueCount) => [method, method + "Parameter"],
		("Height", 1) => ["HeightRequest"],
		("Width", 1) => ["WidthRequest"],
		// A FontImageSource has a Size property
		("Size", 1 or 2) => ["WidthRequest", "HeightRequest", "Size"],
		("MinHeight", 1) => ["MinimumHeightRequest"],
		("MinWidth", 1) => ["MinimumWidthRequest"],
		("MinSize", 1 or 2) => ["MinimumWidthRequest", "MinimumHeightRequest"],
		("MaxHeight", 1) => ["MaximumHeightRequest"],
		("MaxWidth", 1) => ["MaximumWidthRequest"],
		("MaxSize", 1 or 2) => ["MaximumWidthRequest", "MaximumHeightRequest"],
		("Translation", 2) => ["TranslationX", "TranslationY"],
		("Anchor", 2) => ["AnchorX", "AnchorY"],
		// A Slider and a Stepper have Minimum and Maximum; a DatePicker has MinimumDate and MaximumDate
		("Range", 2) => ["Minimum", "Maximum", "MinimumDate", "MaximumDate"],
		("Scale", 1 or 2) => ["ScaleX", "ScaleY"],
		// A stack layout has a Spacing property; a Grid has one for rows and one for columns
		("Spacing", 1) => ["Spacing", "RowSpacing", "ColumnSpacing"],
		// Image and ImageButton have a Source property; on a Button or a menu item, Source sets another one
		("Source", 1) => ["Source", "ImageSource", "IconImageSource"],
		("Row", 2) => ["Row", "RowSpan"],
		("Column", 2) => ["Column", "ColumnSpan"],
		("BasisPercentage", 1) => ["Basis"],
		("ClearLayoutFlags", 0) => ["LayoutFlags"],
		("Margins", 4) => ["Margin"],
		("Paddings", 4) => ["Padding"],
		("SourceFromStream", 1) => ["Source"],
		("Text", 2) => ["Text", "TextColor"],
		("Placeholder", 2) => ["Placeholder", "PlaceholderColor"],
		("SourceFromHtml", 2) => ["Source"],
		("Font", 4) => ["FontFamily", "FontSize", "FontAttributes"],
		("Bold" or "Italic", 0) => ["FontAttributes"],
		("RoundRectangle", 1 or 4) => ["StrokeShape"],
		("ClipToEllipse", 0) or ("ClipToRoundRectangle", 1 or 4) => ["Clip"],
		("ScrollBarVisibility", 1) => ["HorizontalScrollBarVisibility", "VerticalScrollBarVisibility"],
		("Center" or "Fill", 0) => ["HorizontalOptions", "VerticalOptions"],
		("Start" or "CenterHorizontal" or "FillHorizontal" or "End" or "Left" or "Right", 0) => ["HorizontalOptions"],
		("Top" or "CenterVertical" or "FillVertical" or "Bottom", 0) => ["VerticalOptions"],
		("TextCenter", 0) => ["HorizontalTextAlignment", "VerticalTextAlignment"],
		("TextStart" or "TextCenterHorizontal" or "TextEnd" or "TextJustify" or "TextLeft" or "TextRight", 0) => ["HorizontalTextAlignment"],
		("TextTop" or "TextCenterVertical" or "TextBottom", 0) => ["VerticalTextAlignment"],
		("VerticalList" or "HorizontalList" or "VerticalGrid" or "HorizontalGrid", _) => ["ItemsLayout"],
		// BindableLayout has a property for the selector; a CollectionView takes it as its ItemTemplate
		("ItemTemplateSelector", 1) => ["ItemTemplate", "ItemTemplateSelector"],
		("Underline" or "Strikethrough", 0) => ["TextDecorations"],
		("Uppercase" or "Lowercase", 0) => ["TextTransform"],
		("AddSpans", 1) => ["FormattedText"],
		("Hyperlink", 1) => ["TextDecorations", "GestureRecognizers"],
		_ => [method]
	};

	public static bool SetsCommand(string method, int valueCount) => valueCount is 2 && method.EndsWith("Command", StringComparison.Ordinal);

	/// <summary>The number of parameters without the view</summary>
	public static int GetValueCount(IMethodSymbol method) => method.ReducedFrom is null ? method.Parameters.Length - 1 : method.Parameters.Length;
}