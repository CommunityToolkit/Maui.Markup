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
		("Size", 1 or 2) => ["WidthRequest", "HeightRequest"],
		("MinHeight", 1) => ["MinimumHeightRequest"],
		("MinWidth", 1) => ["MinimumWidthRequest"],
		("MinSize", 1 or 2) => ["MinimumWidthRequest", "MinimumHeightRequest"],
		("Anchor", 2) => ["AnchorX", "AnchorY"],
		("Scale", 1 or 2) => ["ScaleX", "ScaleY"],
		// A stack layout has a Spacing property; a Grid has one for rows and one for columns
		("Spacing", 1) => ["Spacing", "RowSpacing", "ColumnSpacing"],
		("Margins", 4) => ["Margin"],
		("Paddings", 4) => ["Padding"],
		("Text", 2) => ["Text", "TextColor"],
		("Placeholder", 2) => ["Placeholder", "PlaceholderColor"],
		("Font", 4) => ["FontFamily", "FontSize", "FontAttributes"],
		("Bold" or "Italic", 0) => ["FontAttributes"],
		("ScrollBarVisibility", 1) => ["HorizontalScrollBarVisibility", "VerticalScrollBarVisibility"],
		("Center" or "Fill", 0) => ["HorizontalOptions", "VerticalOptions"],
		("Start" or "CenterHorizontal" or "FillHorizontal" or "End" or "Left" or "Right", 0) => ["HorizontalOptions"],
		("Top" or "CenterVertical" or "FillVertical" or "Bottom", 0) => ["VerticalOptions"],
		("TextCenter", 0) => ["HorizontalTextAlignment", "VerticalTextAlignment"],
		("TextStart" or "TextCenterHorizontal" or "TextEnd" or "TextJustify" or "TextLeft" or "TextRight", 0) => ["HorizontalTextAlignment"],
		("TextTop" or "TextCenterVertical" or "TextBottom", 0) => ["VerticalTextAlignment"],
		_ => [method]
	};

	public static bool SetsCommand(string method, int valueCount) => valueCount is 2 && method.EndsWith("Command", StringComparison.Ordinal);

	/// <summary>The number of parameters without the view</summary>
	public static int GetValueCount(IMethodSymbol method) => method.ReducedFrom is null ? method.Parameters.Length - 1 : method.Parameters.Length;
}