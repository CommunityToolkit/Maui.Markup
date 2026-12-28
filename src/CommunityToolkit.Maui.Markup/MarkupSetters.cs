using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.SourceGenerators;

// Each row is one MAUI property that the build turns into a public Markup method.
// A Color or Brush property also gets a (light, dark) method, and so does each one that the hand-written TextColor(color) and PlaceholderColor(color) set.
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

[assembly: MarkupSetter(typeof(Button), nameof(Button.FontFamily),
	// MAUI's summary says "entry"
	Description = "Gets or sets the font family of the button's text.")]
[assembly: MarkupSetter(typeof(Button), nameof(Button.FontAutoScalingEnabled),
	// MAUI's summary says "entry"
	Description = "Gets or sets whether the font of the button's text scales with the text size setting of the operating system. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(Button), nameof(Button.BorderColor),
	// MAUI's summary doesn't say that iOS and Mac Catalyst draw no border without a width
	Description = "Gets or sets the color of the border. Set <see cref=\"global::Microsoft.Maui.Controls.Button.BorderWidth\"/> too: without it, iOS and Mac Catalyst draw no border.")]
[assembly: MarkupSetter(typeof(Button), nameof(Button.BorderWidth),
	// MAUI's summary doesn't say what the default does, or that Android draws no border without a color
	Description = "Gets or sets the width of the border, in device-independent units. Set <see cref=\"global::Microsoft.Maui.Controls.Button.BorderColor\"/> too: without it, Android draws no border. The default value, -1, keeps the platform's default border.")]
[assembly: MarkupSetter(typeof(Button), nameof(Button.ImageSource),
	// MAUI's summary says "bitmap", but a font icon works too
	Description = "Gets or sets the image shown next to the button's text, such as an image file or a font icon, or <see langword=\"null\"/> for no image.")]
[assembly: MarkupSetter(typeof(ImageButton), nameof(ImageButton.BorderColor),
	// MAUI's summary doesn't say that iOS and Mac Catalyst draw no border without a width
	Description = "Gets or sets the color of the border. Set <see cref=\"global::Microsoft.Maui.Controls.ImageButton.BorderWidth\"/> too: without it, iOS and Mac Catalyst draw no border.")]
[assembly: MarkupSetter(typeof(ImageButton), nameof(ImageButton.BorderWidth),
	// MAUI's summary doesn't say what the default does, or that Android draws no border without a color
	Description = "Gets or sets the width of the border, in device-independent units. Set <see cref=\"global::Microsoft.Maui.Controls.ImageButton.BorderColor\"/> too: without it, Android draws no border. The default value, -1, keeps the platform's default border.")]

// .NET MAUI ignores Position when it's set before the layout has a parent
[assembly: MarkupSkip(typeof(FlexLayout), nameof(FlexLayout.Position))]

// Obsolete in .NET MAUI. Strings, because nameof() of an obsolete property fails the build
[assembly: MarkupSkip(typeof(Layout), "IgnoreSafeArea")]
[assembly: MarkupSkip(typeof(ScrollView), "LayoutAreaOverride")]

[assembly: GenerateMarkupExtensions(typeof(Layout))]
[assembly: GenerateMarkupExtensions(typeof(StackBase))]
[assembly: GenerateMarkupExtensions(typeof(StackLayout))]
[assembly: GenerateMarkupExtensions(typeof(FlexLayout))]
[assembly: GenerateMarkupExtensions(typeof(Grid))]
[assembly: GenerateMarkupExtensions(typeof(ScrollView))]
[assembly: GenerateMarkupExtensions(typeof(Button))]
[assembly: GenerateMarkupExtensions(typeof(ImageButton))]
// The types below are generated whole too. These rows only replace a MAUI summary that is missing or wrong.
[assembly: MarkupSetter(typeof(BindableObject), nameof(BindableObject.BindingContext),
	// MAUI's summary says that the object's properties are the targets of the bindings
	Description = "Gets or sets the object that this element's bindings read from. Child elements inherit it. To keep an element from inheriting its parent's, set <see langword=\"null\"/> before adding the element to the parent.")]
[assembly: MarkupSetter(typeof(Element), nameof(Element.StyleId),
	// MAUI's summary doesn't say what reads it
	Description = "Gets or sets a value that identifies this element, which a CSS <c>#id</c> selector matches.")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Resources),
	// MAUI's summary doesn't say who sees the dictionary or what null does
	Description = "Gets or sets the resource dictionary in which this element and its children look keys up. It replaces the current dictionary, and <see langword=\"null\"/> removes it.")]
[assembly: MarkupSetter(typeof(View), nameof(View.VerticalOptions),
	// MAUI's summary says "arrange" for "arranged"
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.LayoutOptions\"/> that define how the element gets arranged vertically in a layout cycle.")]

// .NET MAUI sets these itself
[assembly: MarkupSkip(typeof(Element), nameof(Element.Parent))]
[assembly: MarkupSkip(typeof(Element), nameof(Element.Handler))]

// The layout's output, not its input
[assembly: MarkupSkip(typeof(VisualElement), nameof(VisualElement.Frame))]

// .NET MAUI's handlers ignore it, so the method would do nothing
[assembly: MarkupSkip(typeof(VisualElement), nameof(VisualElement.Visual))]

[assembly: MarkupAttached(typeof(HandlerProperties), nameof(HandlerProperties.DisconnectPolicyProperty), typeof(VisualElement),
	Description = "Gets or sets whether the handlers of this element and of the elements inside it disconnect automatically. With <c>Manual</c>, call <c>DisconnectHandler()</c> on each of these handlers yourself.")]

[assembly: GenerateMarkupExtensions(typeof(BindableObject))]
[assembly: GenerateMarkupExtensions(typeof(Element))]
[assembly: GenerateMarkupExtensions(typeof(VisualElement))]
[assembly: GenerateMarkupExtensions(typeof(View))]