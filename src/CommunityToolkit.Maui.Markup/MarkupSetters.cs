using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.SourceGenerators;

// Each row is one MAUI property that the build turns into a public Markup method.
// The VisualElement, View and ItemsView rows keep the names released in 9.0.0.

[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.HeightRequest), MethodName = "Height", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.WidthRequest), MethodName = "Width", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.MinimumHeightRequest), MethodName = "MinHeight", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.MinimumWidthRequest), MethodName = "MinWidth", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.AnchorX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.AnchorY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Background), ReceiverName = "element", ParameterName = "backgroundBrush")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.BackgroundColor), ReceiverName = "element", ParameterName = "color")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Clip), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.FlowDirection), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.InputTransparent), ReceiverName = "element",
	// MAUI's summary says that true turns hit testing on
	Description = "Gets or sets whether touch and pointer input passes through this element to what is behind it.")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.IsEnabled), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.IsVisible), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Opacity), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Rotation), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.RotationX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.RotationY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.ScaleX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.ScaleY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.TranslationX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.TranslationY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.ZIndex), ReceiverName = "element")]

[assembly: MarkupSetter(typeof(View), nameof(View.Margin))]

[assembly: MarkupTextAlignment]

// EntryCell's methods shipped in 9.0.0, so they stay until the .NET 12 release
#pragma warning disable CS0618
[assembly: MarkupObsoletion(typeof(EntryCell), MarkupDiagnosticIds.EntryCellTextAlignment)]
#pragma warning restore CS0618

[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.EmptyView), ParameterName = "view")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.EmptyViewTemplate), ParameterName = "view")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.HorizontalScrollBarVisibility), ParameterName = "visibility")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.ItemsSource))]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.ItemsUpdatingScrollMode), ParameterName = "mode")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.ItemTemplate), ParameterName = "template")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.RemainingItemsThreshold), ParameterName = "threshold")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.RemainingItemsThresholdReachedCommand), ParameterName = "command")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.RemainingItemsThresholdReachedCommandParameter), ParameterName = "parameter")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.VerticalScrollBarVisibility), ParameterName = "visibility")]

// The generated parameter docs can't say that null removes the content, or how to call the method inside a subclass
[assembly: MarkupSetter(typeof(ContentView), nameof(ContentView.Content),
	Description = "Gets or sets the single view shown inside the content view, or <see langword=\"null\"/> to remove it. Also covers controls that derive from <see cref=\"global::Microsoft.Maui.Controls.ContentView\"/>, such as <see cref=\"global::Microsoft.Maui.Controls.RefreshView\"/>, <see cref=\"global::Microsoft.Maui.Controls.SwipeView\"/> and <see cref=\"global::Microsoft.Maui.Controls.SwipeItemView\"/>. In a subclass, call <c>this.Content(...)</c>.")]
[assembly: MarkupSetter(typeof(ContentPage), nameof(ContentPage.Content),
	Description = "Gets or sets the single view shown inside the page, or <see langword=\"null\"/> to remove it. In a subclass, call <c>this.Content(...)</c>.")]
[assembly: MarkupSetter(typeof(Border), nameof(Border.Content),
	Description = "Gets or sets the single view shown inside the border, or <see langword=\"null\"/> to remove it.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.Content),
	Description = "Gets or sets the single view that the scroll view scrolls, or <see langword=\"null\"/> to remove it.")]
[assembly: MarkupSetter(typeof(ContentPresenter), nameof(ContentPresenter.Content),
	Description = "Gets or sets the single view shown inside the content presenter, or <see langword=\"null\"/> to remove it.")]

// The types of the rows below are generated whole by the lines at the end of the file.
// A row here only replaces a MAUI summary that is missing or wrong.
[assembly: MarkupSetter(typeof(Layout), nameof(Layout.CascadeInputTransparent),
	// MAUI's summary misspells "transparency" and doesn't say what false does
	Description = "Gets or sets whether the children of this layout are also input transparent when the layout's <see cref=\"global::Microsoft.Maui.Controls.VisualElement.InputTransparent\"/> is <see langword=\"true\"/>. With <see langword=\"false\"/>, the children still receive input. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.CascadeInputTransparent),
	// The typeof(ScrollView) line skips it, because ScrollView hides its base class's property with new.
	// MAUI's summary doesn't say that the content can't be interactive while the scroll view is input transparent
	Description = "Gets or sets whether the content is also input transparent when the scroll view is. In .NET MAUI 11, an input-transparent scroll view also blocks input to its content, even with <see langword=\"false\"/>. To let input through a container and keep its children interactive, use a <see cref=\"global::Microsoft.Maui.Controls.Layout\"/> instead. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(StackBase), nameof(StackBase.Spacing),
	// MAUI has no summary for it
	Description = "Gets or sets the amount of space between child elements. The default value is 0.")]
[assembly: MarkupSetter(typeof(StackLayout), nameof(StackLayout.Orientation),
	// MAUI's summary drops the "in" of "the direction in which"
	Description = "Gets or sets the direction in which child elements are positioned. The default value is <see cref=\"global::Microsoft.Maui.Controls.StackOrientation.Vertical\"/>.")]
[assembly: MarkupSetter(typeof(FlexLayout), nameof(FlexLayout.JustifyContent),
	// MAUI's summary repeats "that"
	Description = "Gets or sets how child elements are justified along the main axis when there is extra space.")]
[assembly: MarkupSetter(typeof(FlexLayout), nameof(FlexLayout.Direction),
	// MAUI's summary only repeats the name
	Description = "Gets or sets whether child elements are placed in rows or columns, and whether their order is reversed. The default value is <see cref=\"global::Microsoft.Maui.Layouts.FlexDirection.Row\"/>.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.Orientation),
	// MAUI's summary only repeats the name
	Description = "Gets or sets the directions in which the content scrolls (vertically, horizontally, both or neither). The default value is <see cref=\"global::Microsoft.Maui.ScrollOrientation.Vertical\"/>.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.HorizontalScrollBarVisibility),
	// MAUI's summary only repeats the name
	Description = "Gets or sets when the horizontal scroll bar is visible (always, never, or as the platform decides, which is the default).")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.VerticalScrollBarVisibility),
	// MAUI's summary only repeats the name
	Description = "Gets or sets when the vertical scroll bar is visible (always, never, or as the platform decides, which is the default).")]

// Label and Span. MAUI has no summary for FontAutoScalingEnabled, and most of its other summaries here only repeat the name
[assembly: MarkupSetter(typeof(Label), nameof(Label.CharacterSpacing),
	Description = "Gets or sets the amount of space added between characters. The default value is 0.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.FontAttributes),
	// MAUI's summary says "gets" only
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.FontAutoScalingEnabled),
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>, so pass <see langword=\"false\"/> to turn scaling off.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.FontFamily),
	Description = "Gets or sets the font, by the name or alias that the app registered with <c>ConfigureFonts</c> or by the name of a system font. The default value is <see langword=\"null\"/>, the platform's default font.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.HorizontalTextAlignment),
	// MAUI's summary says that it aligns the Text property, but it also aligns spans
	Description = "Gets or sets the horizontal alignment of the text. The default value is <see cref=\"global::Microsoft.Maui.TextAlignment.Start\"/>.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.LineBreakMode),
	Description = "Gets or sets how text that doesn't fit on one line is wrapped or cut off. The default value is <see cref=\"global::Microsoft.Maui.LineBreakMode.WordWrap\"/>.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.LineHeight),
	// MAUI's summary doesn't say what the default is
	Description = "Gets or sets the multiplier of the default line height, such as 1.5. The default value is -1, which keeps the platform's line height. In .NET MAUI 11 on Android, a label with spans ignores it, so set the <see cref=\"global::Microsoft.Maui.Controls.Span.LineHeight\"/> of each span.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.MaxLines),
	// MAUI's summary doesn't say what the default is, or that some line break modes show one line
	Description = "Gets or sets the most lines that the label shows. The default value is -1, which means no limit, except that <see cref=\"global::Microsoft.Maui.LineBreakMode.TailTruncation\"/> then shows one line. In .NET MAUI 11 on Android, iOS and Mac Catalyst, <see cref=\"global::Microsoft.Maui.LineBreakMode.NoWrap\"/>, <see cref=\"global::Microsoft.Maui.LineBreakMode.HeadTruncation\"/> and <see cref=\"global::Microsoft.Maui.LineBreakMode.MiddleTruncation\"/> always show one line.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.TextDecorations),
	// The .NET MAUI limit in this text: dotnet/maui#42423
	Description = "Gets or sets whether the text is underlined, struck through, both (<c>TextDecorations.Underline | TextDecorations.Strikethrough</c>) or neither, which is the default. In .NET MAUI 11 on iOS and Mac Catalyst, a label with spans ignores it, so set the <see cref=\"global::Microsoft.Maui.Controls.Span.TextDecorations\"/> of each span.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.TextTransform),
	// MAUI's summary doesn't say how None and Default differ
	Description = "Gets or sets whether the text is shown in uppercase or lowercase. <see cref=\"global::Microsoft.Maui.TextTransform.Default\"/>, the default value, and <see cref=\"global::Microsoft.Maui.TextTransform.None\"/> both show a label's <see cref=\"global::Microsoft.Maui.Controls.Label.Text\"/> as written. They differ on a <see cref=\"global::Microsoft.Maui.Controls.Span\"/>.")]
[assembly: MarkupSetter(typeof(Label), nameof(Label.VerticalTextAlignment),
	// MAUI's summary misspells "alignment"
	Description = "Gets or sets the vertical alignment of the text. The default value is <see cref=\"global::Microsoft.Maui.TextAlignment.Start\"/>.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.BackgroundColor),
	Description = "Gets or sets the color behind the span's text. The default value is <see langword=\"null\"/>, no color of its own.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.CharacterSpacing),
	Description = "Gets or sets the amount of space added between characters. A span that doesn't set it uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.CharacterSpacing\"/>.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.FontAttributes),
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither. A span that doesn't set it uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.FontAttributes\"/>.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.FontAutoScalingEnabled),
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. A span that doesn't set it uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.FontAutoScalingEnabled\"/>.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.FontFamily),
	Description = "Gets or sets the font, by the name or alias that the app registered with <c>ConfigureFonts</c> or by the name of a system font. A span that doesn't set it uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.FontFamily\"/>, but <see langword=\"null\"/> is the platform's default font.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.LineHeight),
	// MAUI's summary doesn't say what the default is
	Description = "Gets or sets the multiplier of the default line height, such as 1.5. In .NET MAUI 11, it has no effect on Windows. The default value is -1, which uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.LineHeight\"/> on iOS and Mac Catalyst, and the platform's line height on Android.")]
// The typeof(Span) line would skip it, because Style(Style<T>) already takes what it would take
[assembly: MarkupSetter(typeof(Span), nameof(Span.Style))]
[assembly: MarkupSetter(typeof(Span), nameof(Span.TextColor),
	Description = "Gets or sets the color of the span's text. The default value is <see langword=\"null\"/>, which uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.TextColor\"/>.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.TextDecorations),
	// The .NET MAUI limit in this text: dotnet/maui#42423
	Description = "Gets or sets whether the text is underlined, struck through, both (<c>TextDecorations.Underline | TextDecorations.Strikethrough</c>) or neither. A span that doesn't set it uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.TextDecorations\"/>. In .NET MAUI 11 on iOS and Mac Catalyst, it shows none instead.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.TextTransform),
	// MAUI's summary doesn't say how None and Default differ
	Description = "Gets or sets whether the text is shown in uppercase or lowercase. <see cref=\"global::Microsoft.Maui.TextTransform.Default\"/>, the default value, follows the label's <see cref=\"global::Microsoft.Maui.Controls.Label.TextTransform\"/>. <see cref=\"global::Microsoft.Maui.TextTransform.None\"/> shows the text as written.")]

// .NET MAUI ignores Position when it's set before the layout has a parent
[assembly: MarkupSkip(typeof(FlexLayout), nameof(FlexLayout.Position))]

// Setting null through it would make label.FormattedText(null) ambiguous with the shipped FormattedText(params ReadOnlySpan<Span>)
[assembly: MarkupSkip(typeof(Label), nameof(Label.FormattedText))]

// Obsolete in .NET MAUI. Strings, because nameof() of an obsolete property fails the build
[assembly: MarkupSkip(typeof(Layout), "IgnoreSafeArea")]
[assembly: MarkupSkip(typeof(ScrollView), "LayoutAreaOverride")]

[assembly: GenerateMarkupExtensions(typeof(Layout))]
[assembly: GenerateMarkupExtensions(typeof(StackBase))]
[assembly: GenerateMarkupExtensions(typeof(StackLayout))]
[assembly: GenerateMarkupExtensions(typeof(FlexLayout))]
[assembly: GenerateMarkupExtensions(typeof(Grid))]
[assembly: GenerateMarkupExtensions(typeof(Label))]
[assembly: GenerateMarkupExtensions(typeof(ScrollView))]
[assembly: GenerateMarkupExtensions(typeof(Span))]