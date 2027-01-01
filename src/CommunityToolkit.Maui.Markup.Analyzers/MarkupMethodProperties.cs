using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Knows which properties of its receiver a Markup method sets.</summary>
static class MarkupMethodProperties
{
	const string requestSuffix = "Request";

	/// <returns>The properties, as original definitions, or none for a method that sets something else, such as an attached property.</returns>
	public static ImmutableArray<IPropertySymbol> FindSetProperties(IMethodSymbol method, INamedTypeSymbol receiverType, MarkupSymbols symbols)
	{
		var receiverParameterType = (method.ReducedFrom ?? method).OriginalDefinition.Parameters[0].Type;
		var constraintTypes = receiverParameterType is ITypeParameterSymbol typeParameter ? typeParameter.ConstraintTypes : [receiverParameterType];
		if (constraintTypes.FirstOrDefault(static type => type.TypeKind is TypeKind.Class) is not ITypeSymbol constraintClass)
		{
			return [];
		}

		// Route takes any Element, as .NET MAUI's Routing does, but it sets a property only on a Shell item
		if (method.Name is "Route" && symbols.FindControlsType("BaseShellItem") is INamedTypeSymbol shellItem && symbols.DerivesFrom(receiverType, shellItem))
		{
			constraintClass = shellItem;
		}

		var isForInterface = constraintTypes.Any(static type => type.TypeKind is TypeKind.Interface);
		var names = GetPropertyNames(method, symbols);

		// MinWidth sets MinimumWidthRequest on a VisualElement, but MinimumWidth on a Window. Size also sets Size on a FontImageSource
		return FindProperties(names) is { IsEmpty: false } properties ? properties
			: FindProperties([.. names.Select(GetNameOnWindow)]) is { IsEmpty: false } windowProperties ? windowProperties
			: FindProperties([method.Name]);

		ImmutableArray<IPropertySymbol> FindProperties(ImmutableArray<string> names)
			=> [.. names.Select(name => FindProperty(constraintClass, name) ?? (isForInterface ? FindLookedUpProperty(name) : null)).OfType<IPropertySymbol>()];

		// A method for an interface, such as ITextStyle, sets the property of MAUI's class, or else the one that the control registered
		IPropertySymbol? FindLookedUpProperty(string name) => FindProperty(FindMauiType(receiverType, symbols), name) ?? symbols.FindRegisteredProperty(receiverType, name);
	}

	/// <summary>Finds the public property with this name on a type or its base types.</summary>
	public static IPropertySymbol? FindProperty(ITypeSymbol? type, string name)
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			if (current.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault(static property => property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsOverride: false }) is IPropertySymbol property)
			{
				return property.OriginalDefinition;
			}
		}

		return null;
	}

	// Only the methods that aren't named after the one property they set. A test runs every Markup method and fails when one is missing here.
	static ImmutableArray<string> GetPropertyNames(IMethodSymbol method, MarkupSymbols symbols) => (method.Name, GetValueCount(method)) switch
	{
		(string name, 2) when name.EndsWith("Command", StringComparison.Ordinal) => [name, name + "Parameter"],
		_ when symbols.IsGeneratedForApp(method) => [method.Name],
		("Height", 1) => ["HeightRequest"],
		("Width", 1) => ["WidthRequest"],
		("Size", 1 or 2) => ["WidthRequest", "HeightRequest"],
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
		("ItemTemplateSelector", 1) => ["ItemTemplate"],
		("Underline" or "Strikethrough", 0) => ["TextDecorations"],
		("Uppercase" or "Lowercase", 0) => ["TextTransform"],
		("AddSpans", 1) => ["FormattedText"],
		("Hyperlink", 1) => ["TextDecorations", "GestureRecognizers"],
		_ => [method.Name]
	};

	static string GetNameOnWindow(string visualElementPropertyName)
		=> visualElementPropertyName.EndsWith(requestSuffix, StringComparison.Ordinal) ? visualElementPropertyName.Substring(0, visualElementPropertyName.Length - requestSuffix.Length) : visualElementPropertyName;

	static int GetValueCount(IMethodSymbol method) => method.ReducedFrom is null ? method.Parameters.Length - 1 : method.Parameters.Length;

	static INamedTypeSymbol? FindMauiType(INamedTypeSymbol type, MarkupSymbols symbols)
	{
		var current = type;
		while (current is not null && !symbols.IsControlsType(current))
		{
			current = current.BaseType;
		}

		return current;
	}
}