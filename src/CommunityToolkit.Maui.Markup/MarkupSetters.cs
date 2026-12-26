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

[assembly: MarkupSetter(typeof(WebView), nameof(WebView.Source),
	// MAUI's summary doesn't say what to pass, or that null doesn't always remove the page
	Description = "Gets or sets the page to show. Pass a web address (a <see langword=\"string\"/> or a <see cref=\"global::System.Uri\"/>) or the name of a file in the app's Resources/Raw folder (only a <see langword=\"string\"/>). For HTML text, call <see cref=\"SourceFromHtml{TWebView}(TWebView, string, string)\"/>. For HTML that changes, pass an <see cref=\"global::Microsoft.Maui.Controls.HtmlWebViewSource\"/> and bind its <c>Html</c>. To clear the page, call <c>SourceFromHtml(\"\")</c>: <see langword=\"null\"/> doesn't always remove it. For a <see langword=\"string\"/> variable that is <see langword=\"null\"/>, Windows shows an error page.")]
[assembly: MarkupSetter(typeof(WebView), nameof(WebView.UserAgent),
	// MAUI's summary leaves out what null does
	Description = "Gets or sets the user agent that the web view sends with each request. The default is the platform's own. .NET MAUI ignores <see langword=\"null\"/> and keeps the current value.")]
[assembly: MarkupSetter(typeof(WebView), nameof(WebView.Cookies),
	// MAUI's summary only says that this acts as a sync for cookies, and not what is lost on Android and Windows
	Description = "Gets or sets the cookies that the app shares with the web view. Add them before the page loads. With <see langword=\"null\"/>, the default, the web view uses only its own cookies. In .NET MAUI 11, while this is set, Android and Windows delete the cookies that the website sets, so a sign-in there doesn't last, and Windows sends the first request without the app's cookies.")]
[assembly: MarkupSetter(typeof(UrlWebViewSource), nameof(UrlWebViewSource.Url),
	// MAUI's summary doesn't say that a file of the app works too
	Description = "Gets or sets the web address of the page, or the name of a file in the app's Resources/Raw folder. Without an address, Windows shows an error page.")]
[assembly: MarkupSetter(typeof(HtmlWebViewSource), nameof(HtmlWebViewSource.Html),
	// MAUI's summary isn't written as the generator expects, and doesn't say what null does
	Description = "Gets or sets the HTML to show. An empty string clears the page; with <see langword=\"null\"/>, iOS and Mac Catalyst keep the old page.")]
[assembly: MarkupSetter(typeof(HtmlWebViewSource), nameof(HtmlWebViewSource.BaseUrl),
	// MAUI's summary doesn't say what the address is for, or what null does
	Description = "Gets or sets the address that relative links, images and scripts in the HTML start from, such as <c>https://example.com/</c>. End a folder's address with <c>/</c>, or its last part is dropped. With <see langword=\"null\"/>, the default, they start from the app's own files.")]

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
[assembly: GenerateMarkupExtensions(typeof(WebView))]
[assembly: GenerateMarkupExtensions(typeof(UrlWebViewSource))]
[assembly: GenerateMarkupExtensions(typeof(HtmlWebViewSource))]
// Generates nothing yet: both setters are written by hand, in HybridWebViewExtensions.cs. A property that .NET MAUI adds later gets its method from this line
[assembly: GenerateMarkupExtensions(typeof(HybridWebView))]