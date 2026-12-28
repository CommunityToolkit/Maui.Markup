using CommunityToolkit.Maui.Markup.SourceGenerators;

namespace CommunityToolkit.Maui.Markup;

static class BindablePropertyHelpers
{
	public static BindableProperty GetPaddingProperty(BindableObject bindable) => bindable switch
	{
		Border => Border.PaddingProperty,
		Button => Button.PaddingProperty,
		ContentPresenter => ContentPresenter.PaddingProperty,
		ImageButton => ImageButton.PaddingProperty,
		Label => Label.PaddingProperty,
		ScrollView => ScrollView.PaddingProperty,
		Layout => Layout.PaddingProperty,
		Page => Page.PaddingProperty,
		TemplatedView => TemplatedView.PaddingProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.Padding) ?? throw CreateUnsupportedException(bindable, "Padding")
	};

	public static BindableProperty GetFontFamilyProperty(BindableObject bindable) => bindable switch
	{
		Button => Button.FontFamilyProperty,
		DatePicker => DatePicker.FontFamilyProperty,
		SearchBar => SearchBar.FontFamilyProperty,
		InputView => InputView.FontFamilyProperty,
		Label => Label.FontFamilyProperty,
		Picker => Picker.FontFamilyProperty,
		RadioButton => RadioButton.FontFamilyProperty,
		SearchHandler => SearchHandler.FontFamilyProperty,
		Span => Span.FontFamilyProperty,
		TimePicker => TimePicker.FontFamilyProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.FontFamily) ?? throw CreateUnsupportedException(bindable, "FontFamily")
	};

	public static BindableProperty GetFontSizeProperty(BindableObject bindable) => bindable switch
	{
		Button => Button.FontSizeProperty,
		DatePicker => DatePicker.FontSizeProperty,
		SearchBar => SearchBar.FontSizeProperty,
		InputView => InputView.FontSizeProperty,
		Label => Label.FontSizeProperty,
		Picker => Picker.FontSizeProperty,
		RadioButton => RadioButton.FontSizeProperty,
		SearchHandler => SearchHandler.FontSizeProperty,
		Span => Span.FontSizeProperty,
		TimePicker => TimePicker.FontSizeProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.FontSize) ?? throw CreateUnsupportedException(bindable, "FontSize")
	};

	public static BindableProperty GetFontAttributesProperty(BindableObject bindable) => bindable switch
	{
		Button => Button.FontAttributesProperty,
		DatePicker => DatePicker.FontAttributesProperty,
		SearchBar => SearchBar.FontAttributesProperty,
		InputView => InputView.FontAttributesProperty,
		Label => Label.FontAttributesProperty,
		Picker => Picker.FontAttributesProperty,
		RadioButton => RadioButton.FontAttributesProperty,
		SearchHandler => SearchHandler.FontAttributesProperty,
		Span => Span.FontAttributesProperty,
		TimePicker => TimePicker.FontAttributesProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.FontAttributes) ?? throw CreateUnsupportedException(bindable, "FontAttributes")
	};

	public static BindableProperty GetTextProperty(BindableObject bindable) => bindable switch
	{
		Button => Button.TextProperty,
		InputView => InputView.TextProperty,
		Label => Label.TextProperty,
		MenuItem => MenuItem.TextProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.Text) ?? throw CreateUnsupportedException(bindable, "Text")
	};

	public static BindableProperty GetTextColorProperty(BindableObject bindable) => bindable switch
	{
		Button => Button.TextColorProperty,
		DatePicker => DatePicker.TextColorProperty,
		SearchBar => SearchBar.TextColorProperty,
		InputView => InputView.TextColorProperty,
		Label => Label.TextColorProperty,
		Picker => Picker.TextColorProperty,
		RadioButton => RadioButton.TextColorProperty,
		SearchHandler => SearchHandler.TextColorProperty,
		Span => Span.TextColorProperty,
		SwipeItem => SwipeItem.TextColorProperty,
		TimePicker => TimePicker.TextColorProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.TextColor) ?? throw CreateUnsupportedException(bindable, "TextColor")
	};

	public static BindableProperty GetImageSourceProperty(BindableObject bindable) => bindable switch
	{
		// Button has no public Source property, so a class that derives from it can register its own
		Button => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.Source) ?? Button.ImageSourceProperty,
		Image => Image.SourceProperty,
		ImageButton => ImageButton.SourceProperty,
		// MenuItem has no public Source property, so a class that derives from it can register its own
		MenuItem => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.Source) ?? MenuItem.IconImageSourceProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.Source) ?? throw CreateUnsupportedException(bindable, "Source")
	};

	public static BindableProperty GetImageAspectProperty(BindableObject bindable) => bindable switch
	{
		Image => Image.AspectProperty,
		ImageButton => ImageButton.AspectProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.Aspect) ?? throw CreateUnsupportedException(bindable, "Aspect")
	};

	public static BindableProperty GetImageIsOpaqueProperty(BindableObject bindable) => bindable switch
	{
		Image => Image.IsOpaqueProperty,
		ImageButton => ImageButton.IsOpaqueProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.IsOpaque) ?? throw CreateUnsupportedException(bindable, "IsOpaque")
	};

	public static BindableProperty GetPlaceholderProperty(BindableObject bindable) => bindable switch
	{
		SearchBar => SearchBar.PlaceholderProperty,
		InputView => InputView.PlaceholderProperty,
		SearchHandler => SearchHandler.PlaceholderProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.Placeholder) ?? throw CreateUnsupportedException(bindable, "Placeholder")
	};

	public static BindableProperty GetPlaceholderColorProperty(BindableObject bindable) => bindable switch
	{
		SearchBar => SearchBar.PlaceholderColorProperty,
		InputView => InputView.PlaceholderColorProperty,
		SearchHandler => SearchHandler.PlaceholderColorProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.PlaceholderColor) ?? throw CreateUnsupportedException(bindable, "PlaceholderColor")
	};

	public static BindableProperty GetSafeAreaEdgesProperty(BindableObject bindable) => bindable switch
	{
		Border => Border.SafeAreaEdgesProperty,
		ContentPage => ContentPage.SafeAreaEdgesProperty,
		ContentView => ContentView.SafeAreaEdgesProperty,
		Layout => Layout.SafeAreaEdgesProperty,
		ScrollView => ScrollView.SafeAreaEdgesProperty,
		_ => MarkupPropertyRegistry.Find(bindable, RegisteredPropertyNames.SafeAreaEdges) ?? throw CreateUnsupportedException(bindable, "SafeAreaEdges")
	};

	static NotSupportedException CreateUnsupportedException(BindableObject bindable, string propertyName)
	{
		var controlType = bindable.GetType();
		var message = $"Markup's setters don't know the {propertyName} property of {controlType}.";

		// An app can't opt in MAUI's own controls
		if (controlType.Assembly == typeof(BindableObject).Assembly)
		{
			return new(message);
		}

		// typeof() can't be written with the runtime name of a generic type
		var typeName = controlType.IsGenericType ? "..." : controlType.FullName?.Replace('+', '.');

		return new($"{message} If the control declares a public {propertyName}Property, add [assembly: GenerateMarkupExtensions(typeof({typeName}))] to the project that calls this method, and restart the app.");
	}
}