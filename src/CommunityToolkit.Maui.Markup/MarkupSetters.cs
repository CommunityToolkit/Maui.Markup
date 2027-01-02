using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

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
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.EmptyViewTemplate), ParameterName = "view",
	// MAUI's summary doesn't say what the template's bindings read
	Description = "Gets or sets the template that shows <see cref=\"global::Microsoft.Maui.Controls.ItemsView.EmptyView\"/>, which is also the binding context of what the template creates.")]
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
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.Keyboard),
	// MAUI's summary doesn't say what null does, or that a custom keyboard overrides two other properties
	Description = "Gets or sets which on-screen keyboard opens, such as <see cref=\"global::Microsoft.Maui.Keyboard.Email\"/>. A <see langword=\"null\"/> value, like the default value, means <see cref=\"global::Microsoft.Maui.Keyboard.Default\"/>. <see cref=\"global::Microsoft.Maui.Keyboard.Plain\"/> and a keyboard from <see cref=\"global::Microsoft.Maui.Keyboard.Create(global::Microsoft.Maui.KeyboardFlags)\"/> also decide spell check and text prediction: choose them with the keyboard's flags, not with <see cref=\"global::Microsoft.Maui.Controls.InputView.IsSpellCheckEnabled\"/> and <see cref=\"global::Microsoft.Maui.Controls.InputView.IsTextPredictionEnabled\"/>.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.CursorPosition),
	// MAUI's summary states a range, but not what happens to a value outside it, or when the text changes later
	Description = "Gets or sets the index in the text where the cursor is. .NET MAUI ignores a negative value, and on screen it lowers a value past the end of the text to the length of the text. When code or a binding changes the text later, the cursor can move to the end.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.SelectionLength),
	// MAUI's summary doesn't say what happens to a value out of range or when the text changes later, or that the order matters on screen
	Description = "Gets or sets how many characters are selected, starting at <see cref=\"global::Microsoft.Maui.Controls.InputView.CursorPosition\"/>. .NET MAUI ignores a negative value, and on screen it shortens a selection that goes past the end of the text. When code or a binding changes the text later, the selection can be cleared. On a control that is on screen, set <see cref=\"global::Microsoft.Maui.Controls.InputView.CursorPosition\"/> first.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.FontAttributes),
	// MAUI's summary says "this entry", but the property also covers Editor and SearchBar
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.FontFamily),
	// MAUI's summary says "this entry", but the property also covers Editor and SearchBar
	Description = "Gets or sets the font family of the text. A <see langword=\"null\"/> value means the platform's font.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.FontAutoScalingEnabled),
	// MAUI's summary says "this entry", but the property also covers Editor and SearchBar
	Description = "Gets or sets whether the size of the text follows the text size setting of the operating system. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.IsReadOnly),
	// MAUI's summary says "whether the user can edit", which is the opposite of what true means
	Description = "Gets or sets whether the text is read-only, so that the user can't edit it. The default value is <see langword=\"false\"/>.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.TextTransform),
	// MAUI's summary doesn't warn that the text itself can change
	Description = "Gets or sets whether the text is changed to uppercase or lowercase. In .NET MAUI 11 this can change the text itself: a view model with a two-way binding can get the changed text, also for a value that it only loaded. Casing ignores the app's language (a Turkish i becomes I, not İ).")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.MaxLength),
	// MAUI's summary only speaks of text that the user types
	Description = "Gets or sets the maximum number of characters in the text. Longer text that code or a binding sets can be cut as well, and a view model with a two-way binding can get the cut text.")]
[assembly: MarkupSetter(typeof(Entry), nameof(Entry.ReturnType),
	// MAUI's summary doesn't say what the default is, or that Next moves the focus
	Description = "Gets or sets the label or icon of the return key on the on-screen keyboard. With <see cref=\"global::Microsoft.Maui.ReturnType.Next\"/>, the return key also moves the focus to the next field. The default value is <see cref=\"global::Microsoft.Maui.ReturnType.Default\"/>.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.ReturnType),
	// MAUI's summary doesn't say that a search bar has another default than an entry
	Description = "Gets or sets the label or icon of the return key on the on-screen keyboard. The default value is <see cref=\"global::Microsoft.Maui.ReturnType.Search\"/>.")]
[assembly: MarkupSetter(typeof(Entry), nameof(Entry.ClearButtonVisibility),
	// MAUI's summary doesn't say what the choices or the default are
	Description = "Gets or sets when the button that clears the text is shown, either never (the default) or while the user edits.")]
[assembly: MarkupSetter(typeof(Editor), nameof(Editor.ReturnCommand),
	// MAUI's summary doesn't say that the return key never runs it
	Description = "Gets or sets the command that runs when the user finishes editing, which is when the editor loses focus. The return key adds a new line instead.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.SearchCommand),
	// MAUI's summary doesn't say that the command disables the search bar, or that the text isn't passed
	Description = "Gets or sets the command that runs when the user submits the search. The search bar is disabled while the command can't run, so with a <c>CanExecute</c> that needs text, the user can't type in an empty search bar. The search text isn't passed by itself: bind <see cref=\"global::Microsoft.Maui.Controls.SearchBar.SearchCommandParameter\"/> to it.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.SearchCommandParameter),
	// MAUI's summary doesn't say that a value set here doesn't follow the typed text
	Description = "Gets or sets the parameter that <see cref=\"global::Microsoft.Maui.Controls.SearchBar.SearchCommand\"/> gets. A value set here doesn't follow what the user types: to pass the search text, bind this property to <see cref=\"global::Microsoft.Maui.Controls.InputView.Text\"/>.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.CancelButtonColor),
	// MAUI's summary doesn't say what null does, or where it can't remove a color
	Description = "Gets or sets the color of the cancel button. The default value, <see langword=\"null\"/>, uses the platform's color. In .NET MAUI 11 on iOS and Mac Catalyst before version 26, null doesn't remove a color that is already shown.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.SearchIconColor),
	// MAUI's summary doesn't say what null does, or where it can't remove a color
	Description = "Gets or sets the color of the search icon. The default value, <see langword=\"null\"/>, uses the platform's color. In .NET MAUI 11 on iOS and Mac Catalyst, null doesn't remove a color that is already shown.")]
[assembly: MarkupSetter(typeof(StructuredItemsView), nameof(StructuredItemsView.HeaderTemplate),
	// MAUI's summary doesn't say what the template's bindings read
	Description = "Gets or sets the template that shows <see cref=\"global::Microsoft.Maui.Controls.StructuredItemsView.Header\"/>, which is also the binding context of what the template creates.")]
[assembly: MarkupSetter(typeof(StructuredItemsView), nameof(StructuredItemsView.FooterTemplate),
	// MAUI's summary doesn't say what the template's bindings read
	Description = "Gets or sets the template that shows <see cref=\"global::Microsoft.Maui.Controls.StructuredItemsView.Footer\"/>, which is also the binding context of what the template creates.")]
[assembly: MarkupSetter(typeof(GroupableItemsView), nameof(GroupableItemsView.GroupHeaderTemplate),
	// MAUI's summary doesn't say what the template's bindings read
	Description = "Gets or sets the template that shows the header of each group. The group is the binding context of what the template creates.")]
[assembly: MarkupSetter(typeof(GroupableItemsView), nameof(GroupableItemsView.GroupFooterTemplate),
	// MAUI's summary doesn't say what the template's bindings read
	Description = "Gets or sets the template that shows the footer of each group. The group is the binding context of what the template creates.")]
[assembly: MarkupSetter(typeof(SelectableItemsView), nameof(SelectableItemsView.SelectionMode),
	// MAUI's summary doesn't say why a tap does nothing
	Description = "Gets or sets whether the user can select no items, one item or several. With <see cref=\"global::Microsoft.Maui.Controls.SelectionMode.None\"/>, the default, a tap selects nothing, so <see cref=\"global::Microsoft.Maui.Controls.SelectableItemsView.SelectionChanged\"/> isn't raised.")]
[assembly: MarkupSetter(typeof(SelectableItemsView), nameof(SelectableItemsView.SelectionChangedCommand),
	// MAUI's summary doesn't say what the command receives
	Description = "Gets or sets the command to execute when the selection changes. It receives <see cref=\"global::Microsoft.Maui.Controls.SelectableItemsView.SelectionChangedCommandParameter\"/>, not the selected item, and it also runs when the selection is cleared.")]
[assembly: MarkupSetter(typeof(SelectableItemsView), nameof(SelectableItemsView.SelectedItems),
	// MAUI's summary doesn't say what happens to the list
	Description = "Gets or sets the list of currently selected items when <see cref=\"global::Microsoft.Maui.Controls.SelectableItemsView.SelectionMode\"/> is <see cref=\"global::Microsoft.Maui.Controls.SelectionMode.Multiple\"/>. The view adds the items that the user selects to this list, so an array throws an exception. It follows the changes that you make to an <see cref=\"global::System.Collections.ObjectModel.ObservableCollection{T}\"/> of <see langword=\"object\"/>.")]
[assembly: MarkupSetter(typeof(IndicatorView), nameof(IndicatorView.Count),
	// MAUI's summary doesn't say that another property replaces the value
	Description = "Gets or sets the total number of indicators to display. Setting <see cref=\"global::Microsoft.Maui.Controls.IndicatorView.ItemsSource\"/> replaces it with the number of items.")]
[assembly: MarkupSetter(typeof(IndicatorView), nameof(IndicatorView.IndicatorTemplate),
	// MAUI's summary doesn't say that the template can't choose its own background color
	Description = "Gets or sets the template that shows each indicator. .NET MAUI sets the background color of what the template creates to <see cref=\"global::Microsoft.Maui.Controls.IndicatorView.SelectedIndicatorColor\"/> or <see cref=\"global::Microsoft.Maui.Controls.IndicatorView.IndicatorColor\"/>. The template needs <see cref=\"global::Microsoft.Maui.Controls.IndicatorView.ItemsSource\"/>, which a linked carousel sets; with only <see cref=\"global::Microsoft.Maui.Controls.IndicatorView.Count\"/>, no indicator is shown.")]
[assembly: MarkupSetter(typeof(TemplatedView), nameof(TemplatedView.CascadeInputTransparent),
	// For both reasons of the ScrollView.CascadeInputTransparent row
	Description = "Gets or sets whether the content is also input transparent when this view is. In .NET MAUI 11, an input-transparent <see cref=\"global::Microsoft.Maui.Controls.TemplatedView\"/>, such as a <see cref=\"global::Microsoft.Maui.Controls.ContentView\"/>, also blocks input to its content, even with <see langword=\"false\"/>. To let input through a container and keep its children interactive, use a <see cref=\"global::Microsoft.Maui.Controls.Layout\"/> instead. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(TemplatedView), nameof(TemplatedView.ControlTemplate),
	// MAUI's summary doesn't say which templates get a binding context
	Description = "Gets or sets the template that draws the view. Only a <see cref=\"global::Microsoft.Maui.Controls.ContentView\"/> gives its binding context to what the template creates. For other views, bind it with <c>BindingBase.Create(static (MyView view) =&gt; view.Title, source: RelativeBindingSource.TemplatedParent)</c>. In a subclass, call <c>this.ControlTemplate(...)</c>.")]
[assembly: MarkupSetter(typeof(TemplatedPage), nameof(TemplatedPage.ControlTemplate),
	// MAUI's summary doesn't say that the template gets no binding context
	Description = "Gets or sets the template that draws the page. What the template creates gets no binding context. Bind it with <c>BindingBase.Create(static (MyPage page) =&gt; page.Title, source: RelativeBindingSource.TemplatedParent)</c>. In a subclass, call <c>this.ControlTemplate(...)</c>.")]
[assembly: MarkupSetter(typeof(ContentPresenter), nameof(ContentPresenter.CascadeInputTransparent),
	// For both reasons of the ScrollView.CascadeInputTransparent row
	Description = "Gets or sets whether the content is also input transparent when the content presenter is. In .NET MAUI 11, an input-transparent content presenter also blocks input to its content, even with <see langword=\"false\"/>. To let input through a container and keep its children interactive, use a <see cref=\"global::Microsoft.Maui.Controls.Layout\"/> instead. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(LinearItemsLayout), nameof(LinearItemsLayout.ItemSpacing),
	// MAUI's summary doesn't say what a negative value does
	Description = "Gets or sets the space between two items. .NET MAUI ignores a negative value.")]
[assembly: MarkupSetter(typeof(GridItemsLayout), nameof(GridItemsLayout.VerticalItemSpacing),
	// MAUI's summary doesn't say what a negative value does
	Description = "Gets or sets the space between two rows. .NET MAUI ignores a negative value.")]
[assembly: MarkupSetter(typeof(GridItemsLayout), nameof(GridItemsLayout.HorizontalItemSpacing),
	// MAUI's summary doesn't say what a negative value does
	Description = "Gets or sets the space between two columns. .NET MAUI ignores a negative value.")]
[assembly: MarkupSetter(typeof(GridItemsLayout), nameof(GridItemsLayout.Span),
	// MAUI's summary doesn't say what a value below 1 does
	Description = "Gets or sets the number of columns of a vertical grid, or of rows of a horizontal one. .NET MAUI ignores a value below 1.")]

[assembly: MarkupSetter(typeof(Image), nameof(Image.IsAnimationPlaying),
	// MAUI's docs say that the default value is true, and don't say that Windows ignores false for some images
	Description = "Gets or sets whether an animated image, such as a GIF, plays. The default value is <see langword=\"false\"/>: an animated image stands still until this is <see langword=\"true\"/>. In .NET MAUI 11 on Windows, a GIF that isn't one of the app's own image files, for example one from a URI or a stream, plays as soon as it loads.")]
[assembly: MarkupSetter(typeof(FontImageSource), nameof(FontImageSource.FontAutoScalingEnabled),
	// MAUI has no summary for it
	Description = "Gets or sets whether the size of the icon follows the text size setting of the operating system. The default value is <see langword=\"false\"/>. Windows ignores it.")]
[assembly: MarkupSetter(typeof(FontImageSource), nameof(FontImageSource.Color),
	// MAUI's summary doesn't say what null does, and a white icon on a white page is a common surprise
	Description = "Gets or sets the color of the icon. With <see langword=\"null\"/>, the default, the icon is white, unless the control tints it, as a tab bar does.")]
[assembly: MarkupSetter(typeof(UriImageSource), nameof(UriImageSource.Uri),
	// MAUI's summary doesn't say that a relative URI is ignored
	Description = "Gets or sets the address of the image, as an absolute URI. .NET MAUI ignores a relative URI and only logs a warning.")]
[assembly: MarkupSetter(typeof(UriImageSource), nameof(UriImageSource.CachingEnabled),
	// MAUI's summary doesn't say when to turn caching off, that Apple's own HTTP cache stays on, or that Windows has no cache
	Description = "Gets or sets whether .NET MAUI caches a downloaded image. The default value is <see langword=\"true\"/>. With <see langword=\"false\"/>, .NET MAUI doesn't keep the image: use that for an image that changes at the same address. iOS and Mac Catalyst can still show an earlier download, depending on the caching headers that the server sends. .NET MAUI 11 has no cache on Windows.")]
[assembly: MarkupSetter(typeof(UriImageSource), nameof(UriImageSource.CacheValidity),
	// MAUI's summary promises a lifetime that .NET MAUI 11 reads only for the icons of map pins
	Description = "Gets or sets how long a cached image stays valid. .NET MAUI 11 uses it only for the icons of map pins, and ignores it for other images. For an image that changes at the same address, see <see cref=\"global::Microsoft.Maui.Controls.UriImageSource.CachingEnabled\"/>.")]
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
[assembly: MarkupSetter(typeof(Span), nameof(Span.TextColor),
	Description = "Gets or sets the color of the span's text. The default value is <see langword=\"null\"/>, which uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.TextColor\"/>.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.TextDecorations),
	// The .NET MAUI limit in this text: dotnet/maui#42423
	Description = "Gets or sets whether the text is underlined, struck through, both (<c>TextDecorations.Underline | TextDecorations.Strikethrough</c>) or neither. A span that doesn't set it uses the label's <see cref=\"global::Microsoft.Maui.Controls.Label.TextDecorations\"/>. In .NET MAUI 11 on iOS and Mac Catalyst, it shows none instead.")]
[assembly: MarkupSetter(typeof(Span), nameof(Span.TextTransform),
	// MAUI's summary doesn't say how None and Default differ
	Description = "Gets or sets whether the text is shown in uppercase or lowercase. <see cref=\"global::Microsoft.Maui.TextTransform.Default\"/>, the default value, follows the label's <see cref=\"global::Microsoft.Maui.Controls.Label.TextTransform\"/>. <see cref=\"global::Microsoft.Maui.TextTransform.None\"/> shows the text as written.")]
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
[assembly: MarkupSetter(typeof(CheckBox), nameof(CheckBox.Command),
	// MAUI's summary doesn't say that the command also runs when code sets IsChecked
	Description = "Gets or sets the command that runs every time <see cref=\"global::Microsoft.Maui.Controls.CheckBox.IsChecked\"/> changes, also when code or a binding changes it. The check box is disabled while the command can't run.")]
[assembly: MarkupSetter(typeof(RadioButton), nameof(RadioButton.Content),
	// MAUI's summary doesn't say that Android can't show a view, or that iOS shows only strings and views
	Description = "Gets or sets the string or <see cref=\"global::Microsoft.Maui.Controls.View\"/> shown next to the radio button's circle. In .NET MAUI 11, Android shows a view as text unless the radio button has a <see cref=\"global::Microsoft.Maui.Controls.TemplatedView.ControlTemplate\"/>. iOS and Mac Catalyst show nothing for other types, such as a number or an enum value.")]
[assembly: MarkupSetter(typeof(RadioButton), nameof(RadioButton.BorderColor),
	// MAUI's summary doesn't say that no platform draws a border without a width
	Description = "Gets or sets the color of the border around the whole radio button, not of its circle. Set <see cref=\"global::Microsoft.Maui.Controls.RadioButton.BorderWidth\"/> too: without it, no border is drawn.")]
[assembly: MarkupSetter(typeof(RadioButton), nameof(RadioButton.BorderWidth),
	// MAUI's summary doesn't say that no platform draws a border without a color
	Description = "Gets or sets the width of the border around the whole radio button, in device-independent units. Set <see cref=\"global::Microsoft.Maui.Controls.RadioButton.BorderColor\"/> too: without it, no border is drawn. The default value, -1, means no border.")]
[assembly: MarkupSetter(typeof(RadioButton), nameof(RadioButton.FontAutoScalingEnabled),
	// MAUI's summary doesn't say that iOS and Mac Catalyst ignore it
	Description = "Gets or sets whether the size of the text follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>. In .NET MAUI 11, <see langword=\"false\"/> has no effect on iOS and Mac Catalyst.")]
[assembly: MarkupSetter(typeof(RadioButton), nameof(RadioButton.Value),
	// MAUI's summary only repeats the name
	Description = "Gets or sets the value that identifies this radio button in its group. When the button is checked, <c>RadioButtonGroup.SelectedValue</c> on the group's layout becomes this value.")]
[assembly: MarkupSetter(typeof(Slider), nameof(Slider.Minimum),
	// MAUI's summary only repeats the name
	Description = "Gets or sets the lowest value that the slider can select. The default value is 0.")]
[assembly: MarkupSetter(typeof(Slider), nameof(Slider.Maximum),
	// MAUI's summary only repeats the name
	Description = "Gets or sets the highest value that the slider can select. The default value is 1.")]
[assembly: MarkupSetter(typeof(Slider), nameof(Slider.Value),
	// MAUI's summary doesn't say that a value outside the bounds is moved
	Description = "Gets or sets the selected value, which always stays between <see cref=\"global::Microsoft.Maui.Controls.Slider.Minimum\"/> and <see cref=\"global::Microsoft.Maui.Controls.Slider.Maximum\"/>. In the default range, 0 to 1, 50 becomes 1. The default value is 0.")]
[assembly: MarkupSetter(typeof(Stepper), nameof(Stepper.Minimum),
	// MAUI's summary doesn't say that a minimum above the maximum is ignored
	Description = "Gets or sets the lowest value that the stepper can reach. The default value is 0. .NET MAUI ignores a value above <see cref=\"global::Microsoft.Maui.Controls.Stepper.Maximum\"/>, so use <see cref=\"global::CommunityToolkit.Maui.Markup.StepperExtensions.Range{TStepper}(TStepper, double, double)\"/> to set both bounds.")]
[assembly: MarkupSetter(typeof(Stepper), nameof(Stepper.Maximum),
	// MAUI's summary doesn't say that a maximum below the minimum is ignored
	Description = "Gets or sets the highest value that the stepper can reach. The default value is 100. .NET MAUI ignores a value below <see cref=\"global::Microsoft.Maui.Controls.Stepper.Minimum\"/>, so use <see cref=\"global::CommunityToolkit.Maui.Markup.StepperExtensions.Range{TStepper}(TStepper, double, double)\"/> to set both bounds.")]
[assembly: MarkupSetter(typeof(Stepper), nameof(Stepper.Value),
	// MAUI's summary doesn't say that a value outside the bounds is moved
	Description = "Gets or sets the selected value, which always stays between <see cref=\"global::Microsoft.Maui.Controls.Stepper.Minimum\"/> and <see cref=\"global::Microsoft.Maui.Controls.Stepper.Maximum\"/>. The default range is 0 to 100, and the default value is 0.")]
[assembly: MarkupSetter(typeof(ProgressBar), nameof(ProgressBar.Progress),
	// MAUI's summary only repeats the name
	Description = "Gets or sets how much of the bar is filled, from 0 (empty) to 1 (full). A value below 0 becomes 0, and a value above 1 becomes 1. The default value is 0.")]
[assembly: MarkupSetter(typeof(ProgressBar), nameof(ProgressBar.ProgressColor),
	// MAUI's summary doesn't say that only the filled part gets the color
	Description = "Gets or sets the color of the filled part of the bar. The default value is <see langword=\"null\"/>, the platform's default color.")]
[assembly: MarkupSetter(typeof(ActivityIndicator), nameof(ActivityIndicator.IsRunning),
	// MAUI's summary doesn't say that an indicator that isn't running is hidden
	Description = "Gets or sets whether the indicator is shown and spins. The default value is <see langword=\"false\"/>, so a new indicator stays hidden until this is <see langword=\"true\"/>.")]

// Borders, shapes, brushes, shadows and GraphicsView
// The StrokeDashArray and Points rows are needed: their hand-written params methods also take a value that converts to the property's type, so the typeof lines would skip these setters.
// The other rows only replace a MAUI summary that is missing or wrong.
[assembly: MarkupSetter(typeof(Border), nameof(Border.Stroke),
	// MAUI's summary doesn't warn about a Color that is null
	Description = "Gets or sets the brush that paints the border's stroke. Don't pass a <see cref=\"global::Microsoft.Maui.Graphics.Color\"/> that is <see langword=\"null\"/>: the app crashes on Windows. For no stroke, pass <see cref=\"global::Microsoft.Maui.Graphics.Colors.Transparent\"/>.")]
[assembly: MarkupSetter(typeof(Border), nameof(Border.StrokeDashArray),
	// MAUI's summary doesn't say that the thickness multiplies the values, or that Android skips the last of an odd number of them
	Description = "Gets or sets the lengths of the dashes and gaps in the border's stroke, such as 4, 2, as multiples of <see cref=\"global::Microsoft.Maui.Controls.Border.StrokeThickness\"/>. Use an even number of lengths. An empty collection, the default, or <see langword=\"null\"/> draws a solid line.")]
[assembly: MarkupSetter(typeof(Border), nameof(Border.StrokeDashOffset),
	// MAUI's docs say device-independent units, but every platform multiplies the value by the thickness
	Description = "Gets or sets how far into the dash pattern the stroke starts, as a multiple of <see cref=\"global::Microsoft.Maui.Controls.Border.StrokeThickness\"/>. The default value is 0.")]
[assembly: MarkupSetter(typeof(BoxView), nameof(BoxView.Color),
	// MAUI's summary doesn't say that Fill wins
	Description = "Gets or sets the color that fills the box when <see cref=\"global::Microsoft.Maui.Controls.BoxView.Fill\"/> is <see langword=\"null\"/>.")]
[assembly: MarkupSetter(typeof(BoxView), nameof(BoxView.Fill),
	// MAUI's summary doesn't mention Color or warn about a Color that is null, and Markup has a Fill() that sets the layout options
	Description = "Gets or sets the brush that fills the box, such as a gradient. While it is <see langword=\"null\"/>, the default, <see cref=\"global::Microsoft.Maui.Controls.BoxView.Color\"/> is used. A <see cref=\"global::Microsoft.Maui.Graphics.Color\"/> that is <see langword=\"null\"/> paints the box white. To make the box fill its space in a layout, call <see cref=\"global::CommunityToolkit.Maui.Markup.ViewExtensions.Fill{TView}(TView)\"/>.")]
[assembly: MarkupSetter(typeof(BoxView), nameof(BoxView.CornerRadius),
	// MAUI's summary doesn't say that one number sets every corner
	Description = "Gets or sets the radius of the corners. One number, such as 12, rounds all of them. To give each corner its own radius, pass four numbers or a <see cref=\"global::Microsoft.Maui.CornerRadius\"/>.")]
[assembly: MarkupSetter(typeof(GraphicsView), nameof(GraphicsView.Drawable),
	// MAUI has no summary for it
	Description = "Gets or sets the object that draws the view's content, or <see langword=\"null\"/> to draw nothing. When what it draws changes, call <see cref=\"global::Microsoft.Maui.Controls.GraphicsView.Invalidate\"/>.")]
[assembly: MarkupSetter(typeof(Shape), nameof(Shape.Fill),
	AllowsNull = true,
	// MAUI's summary doesn't warn about a Color that is null, and Markup has a Fill() that sets the layout options
	Description = "Gets or sets the brush that paints the shape's interior. While it is <see langword=\"null\"/>, the default, the view's background paints it, if it has one. A <see cref=\"global::Microsoft.Maui.Graphics.Color\"/> that is <see langword=\"null\"/> paints it white: for no fill, pass <see cref=\"global::Microsoft.Maui.Graphics.Colors.Transparent\"/>. To make the shape fill its space in a layout, call <see cref=\"global::CommunityToolkit.Maui.Markup.ViewExtensions.Fill{TView}(TView)\"/>.")]
[assembly: MarkupSetter(typeof(Shape), nameof(Shape.Stroke),
	AllowsNull = true,
	// MAUI's summary doesn't warn about a Color that is null
	Description = "Gets or sets the brush that paints the shape's outline, or <see langword=\"null\"/>, the default, for no outline. A <see cref=\"global::Microsoft.Maui.Graphics.Color\"/> that is <see langword=\"null\"/> paints it black: pass <see cref=\"global::Microsoft.Maui.Graphics.Colors.Transparent\"/> instead.")]
[assembly: MarkupSetter(typeof(Shape), nameof(Shape.StrokeDashArray),
	// MAUI's summary doesn't say that the thickness multiplies the values, or what an odd number of them does on Android
	Description = "Gets or sets the lengths of the dashes and gaps in the shape's outline, such as 4, 2, as multiples of <see cref=\"global::Microsoft.Maui.Controls.Shapes.Shape.StrokeThickness\"/>. Use an even number of lengths: with only one, the app crashes on Android. An empty collection, the default, draws a solid line.")]
[assembly: MarkupSetter(typeof(Shape), nameof(Shape.StrokeDashOffset),
	// MAUI's summary doesn't say that the thickness multiplies the value
	Description = "Gets or sets how far into the dash pattern the outline starts, as a multiple of <see cref=\"global::Microsoft.Maui.Controls.Shapes.Shape.StrokeThickness\"/>. The default value is 0.")]
[assembly: MarkupSetter(typeof(Polygon), nameof(Polygon.Points))]
[assembly: MarkupSetter(typeof(Polyline), nameof(Polyline.Points))]
[assembly: MarkupSetter(typeof(Rectangle), nameof(Rectangle.RadiusX),
	// MAUI's summary promises an elliptical corner, but Rectangle.GetPath takes the larger of the two values
	Description = "Gets or sets the radius of the corners. In .NET MAUI 11, the corners are always circular, and the larger one of this value and <see cref=\"global::Microsoft.Maui.Controls.Shapes.Rectangle.RadiusY\"/> is used.")]
[assembly: MarkupSetter(typeof(Rectangle), nameof(Rectangle.RadiusY),
	// MAUI's summary promises an elliptical corner, but Rectangle.GetPath takes the larger of the two values
	Description = "Gets or sets the radius of the corners. In .NET MAUI 11, the corners are always circular, and the larger one of this value and <see cref=\"global::Microsoft.Maui.Controls.Shapes.Rectangle.RadiusX\"/> is used.")]
[assembly: MarkupSetter(typeof(RoundRectangle), nameof(RoundRectangle.CornerRadius),
	// MAUI's summary doesn't say that one number sets every corner
	Description = "Gets or sets the radius of the corners. One number, such as 12, rounds all of them. To give each corner its own radius, pass four numbers or a <see cref=\"global::Microsoft.Maui.CornerRadius\"/>.")]
[assembly: MarkupSetter(typeof(Shadow), nameof(Shadow.Brush),
	// MAUI has no summary for it
	Description = "Gets or sets the brush that colors the shadow. The default value is <see cref=\"global::Microsoft.Maui.Controls.Brush.Black\"/>. Don't pass a <see cref=\"global::Microsoft.Maui.Graphics.Color\"/> that is <see langword=\"null\"/>: the app crashes on Android. For no shadow, pass <see cref=\"global::Microsoft.Maui.Graphics.Colors.Transparent\"/>.")]
[assembly: MarkupSetter(typeof(Shadow), nameof(Shadow.Offset),
	// MAUI has no summary for it
	Description = "Gets or sets how far the shadow is moved to the right and down from the element, in device-independent units. The default value is (0, 0).")]
[assembly: MarkupSetter(typeof(Shadow), nameof(Shadow.Opacity),
	// MAUI has no summary for it
	Description = "Gets or sets how opaque the shadow is, from 0 (invisible) to 1, which is the default.")]
[assembly: MarkupSetter(typeof(Shadow), nameof(Shadow.Radius),
	// MAUI has no summary for it
	Description = "Gets or sets how far the shadow's edge is blurred, in device-independent units. The default value is 10.")]
[assembly: MarkupSetter(typeof(LinearGradientBrush), nameof(LinearGradientBrush.StartPoint),
	// MAUI's summary doesn't say that the point is relative
	Description = "Gets or sets where the gradient starts in the painted area, from (0, 0), the top left corner and the default, to (1, 1), the bottom right corner.")]
[assembly: MarkupSetter(typeof(LinearGradientBrush), nameof(LinearGradientBrush.EndPoint),
	// MAUI's summary doesn't say that the point is relative
	Description = "Gets or sets where the gradient ends in the painted area, from (0, 0), the top left corner, to (1, 1), the bottom right corner and the default.")]
[assembly: MarkupSetter(typeof(RadialGradientBrush), nameof(RadialGradientBrush.Center),
	// MAUI's summary doesn't say that the point is relative
	Description = "Gets or sets the center of the gradient in the painted area, from (0, 0), the top left corner, to (1, 1), the bottom right corner. The default value is (0.5, 0.5), the middle.")]
[assembly: MarkupSetter(typeof(RadialGradientBrush), nameof(RadialGradientBrush.Radius),
	// MAUI's summary doesn't say that the radius is relative, or that a background's gradient is a circle on Android and an ellipse on Windows
	Description = "Gets or sets the radius of the gradient, as a fraction of the size of the painted area. In an area that isn't square, the platform decides whether the gradient is a circle or an ellipse. The default value is 0.5.")]

[assembly: MarkupSetter(typeof(Picker), nameof(Picker.Title),
	// MAUI's summary doesn't say what the title is for or where it shows
	Description = "Gets or sets the text that tells the user what to choose. Depending on the platform, it shows as a placeholder, a dialog title or a header.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.ItemsSource),
	// MAUI's summary speaks of a template, which a picker doesn't have
	Description = "Gets or sets the list of items to choose from. It takes an <see cref=\"global::System.Collections.IList\"/>, such as a list or an array, so call <c>ToList()</c> on any other sequence. A picker has no item template: <see cref=\"global::Microsoft.Maui.Controls.Picker.ItemDisplayBinding\"/> chooses the text of each item. While a list is set, <see cref=\"global::Microsoft.Maui.Controls.Picker.Items\"/> can't be changed.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.SelectedItem),
	// MAUI's summary doesn't say what null means, or that an item set before the list is loaded can be lost
	Description = "Gets or sets the selected item, or <see langword=\"null\"/> when nothing is selected. Set or bind it after the texts that <c>Items</c> adds. In .NET MAUI 11, an empty <see cref=\"global::Microsoft.Maui.Controls.Picker.ItemsSource\"/> can clear the selected item, and a two-way binding then writes <see langword=\"null\"/> to the view model: for a list that loads later, set the item after the list has loaded.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.FontAttributes),
	// MAUI's summary says "gets" only and speaks of searchbar text
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.FontAutoScalingEnabled),
	// MAUI's summary only repeats the name
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>, so pass <see langword=\"false\"/> to turn scaling off.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.IsOpen),
	// MAUI's summary doesn't say that setting it opens the list, or where it doesn't close it
	Description = "Gets or sets whether the list of items is open. Set it to <see langword=\"true\"/> to open the list. A list set to open before the page is shown opens when the page appears. In .NET MAUI 11, <see langword=\"false\"/> doesn't close the list on Mac Catalyst.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.FontAttributes),
	// MAUI's summary says "gets" only and doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.CharacterSpacing),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the character spacing for the date picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.FontAutoScalingEnabled),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>, so pass <see langword=\"false\"/> to turn scaling off. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.FontFamily),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the font family for the date picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.Format),
	// MAUI's summary doesn't say what kind of format it is, or where it's ignored
	Description = "Gets or sets how the date is shown, as a .NET date format string such as <c>yyyy-MM-dd</c>. The default value is <c>d</c>, the short date. To get the default, pass <c>\"d\"</c>, not <see langword=\"null\"/>: with <see langword=\"null\"/>, Android also shows the time. In .NET MAUI 11, Mac Catalyst ignores it, and Windows understands only simple patterns of day, month and year.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.Date),
	// MAUI's summary doesn't say what happens outside the range or to the time of day, or which dates a platform shows or stores differently
	Description = "Gets or sets the selected date, or <see langword=\"null\"/> for no date. A date outside <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MinimumDate\"/> to <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MaximumDate\"/> is moved to the nearest one, and the time of day is dropped. In .NET MAUI 11, Mac Catalyst shows today for <see langword=\"null\"/>, and when the page opens, Windows changes a date whose year is more than 100 years ago, even with an earlier <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MinimumDate\"/>.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.MinimumDate),
	// MAUI's summary doesn't say that a date after MaximumDate is ignored, or that it can move Date
	Description = "Gets or sets the earliest date that the user can select, or <see langword=\"null\"/> for no limit (Windows then allows 100 years before today). The default value is January 1, 1900. .NET MAUI ignores a date after <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MaximumDate\"/>. It moves an earlier <see cref=\"global::Microsoft.Maui.Controls.DatePicker.Date\"/> to the minimum, which stops a one-way binding, so set the minimum before binding the date. Use <see cref=\"global::CommunityToolkit.Maui.Markup.DatePickerExtensions.Range{TDatePicker}(TDatePicker, global::System.DateTime?, global::System.DateTime?)\"/> to set both.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.MaximumDate),
	// MAUI's summary doesn't say that a date before MinimumDate is ignored, or that it can move Date
	Description = "Gets or sets the latest date that the user can select, or <see langword=\"null\"/> for no limit (Windows then allows 100 years after today). The default value is December 31, 2100. .NET MAUI ignores a date before <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MinimumDate\"/>. It moves a later <see cref=\"global::Microsoft.Maui.Controls.DatePicker.Date\"/> to the maximum, which stops a one-way binding, so set the maximum before binding the date. Use <see cref=\"global::CommunityToolkit.Maui.Markup.DatePickerExtensions.Range{TDatePicker}(TDatePicker, global::System.DateTime?, global::System.DateTime?)\"/> to set both.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.IsOpen),
	// MAUI's summary doesn't say that setting it opens the calendar, or where it doesn't work
	Description = "Gets or sets whether the calendar is open. Set it to <see langword=\"true\"/> to open the calendar. A calendar set to open before the page is shown opens when the page appears. In .NET MAUI 11, setting it opens and closes nothing on Mac Catalyst.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.FontAttributes),
	// MAUI's summary leaves out that a text can be both, and that Mac Catalyst ignores it
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.CharacterSpacing),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the character spacing for the time picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.FontFamily),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the font family for the time picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.FontAutoScalingEnabled),
	// MAUI's summary only repeats the name and doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>, so pass <see langword=\"false\"/> to turn scaling off. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.Format),
	// MAUI's summary doesn't say what kind of format it is, or where it's ignored
	Description = "Gets or sets how the time is shown, as a .NET date and time format string such as <c>HH:mm</c> (not a <see cref=\"global::System.TimeSpan\"/> format). The default value is <c>t</c>, the short time. In .NET MAUI 11, Mac Catalyst ignores it, and Windows only takes from it whether the clock has 24 hours (an H) or 12.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.Time),
	// MAUI's summary doesn't say which times are ignored, or what Mac Catalyst shows for null
	Description = "Gets or sets the selected time of day, or <see langword=\"null\"/> for no time. .NET MAUI ignores a negative time and one of 24 hours or more. In .NET MAUI 11, Mac Catalyst shows midnight for <see langword=\"null\"/>.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.IsOpen),
	// MAUI's summary doesn't say that setting it opens the clock, or where it doesn't work
	Description = "Gets or sets whether the clock is open. Set it to <see langword=\"true\"/> to open the clock. A clock set to open before the page is shown opens when the page appears. In .NET MAUI 11, setting it opens nothing on Mac Catalyst, and on Windows it stays <see langword=\"true\"/> after the user closes the clock: set it to <see langword=\"false\"/> and then to <see langword=\"true\"/> to open the clock again.")]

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

// .NET MAUI creates the layout itself when IndicatorTemplate is set
[assembly: MarkupSkip(typeof(IndicatorView), nameof(IndicatorView.IndicatorLayout))]

// Setting null through it would make label.FormattedText(null) ambiguous with the shipped FormattedText(params ReadOnlySpan<Span>)
[assembly: MarkupSkip(typeof(Label), nameof(Label.FormattedText))]

// Obsolete in .NET MAUI. Strings, because nameof() of an obsolete property fails the build
[assembly: MarkupSkip(typeof(Layout), "IgnoreSafeArea")]
[assembly: MarkupSkip(typeof(ScrollView), "LayoutAreaOverride")]

// Geometries.Figure takes both
[assembly: MarkupSkip(typeof(PathFigure), nameof(PathFigure.StartPoint))]
[assembly: MarkupSkip(typeof(PathFigure), nameof(PathFigure.Segments))]

// .NET MAUI fills every figure of a path and never reads this, so the method would do nothing
[assembly: MarkupSkip(typeof(PathFigure), nameof(PathFigure.IsFilled))]

[assembly: GenerateMarkupExtensions(typeof(Layout))]
[assembly: GenerateMarkupExtensions(typeof(StackBase))]
[assembly: GenerateMarkupExtensions(typeof(StackLayout))]
[assembly: GenerateMarkupExtensions(typeof(FlexLayout))]
[assembly: GenerateMarkupExtensions(typeof(Grid))]
[assembly: GenerateMarkupExtensions(typeof(Label))]
[assembly: GenerateMarkupExtensions(typeof(ScrollView))]
[assembly: GenerateMarkupExtensions(typeof(Span))]
[assembly: GenerateMarkupExtensions(typeof(Button))]
[assembly: GenerateMarkupExtensions(typeof(ImageButton))]
[assembly: GenerateMarkupExtensions(typeof(Image))]
[assembly: GenerateMarkupExtensions(typeof(FontImageSource))]
[assembly: GenerateMarkupExtensions(typeof(UriImageSource))]
[assembly: GenerateMarkupExtensions(typeof(FileImageSource))]
[assembly: GenerateMarkupExtensions(typeof(Switch))]
[assembly: GenerateMarkupExtensions(typeof(CheckBox))]
[assembly: GenerateMarkupExtensions(typeof(RadioButton))]
[assembly: GenerateMarkupExtensions(typeof(Slider))]
[assembly: GenerateMarkupExtensions(typeof(Stepper))]
[assembly: GenerateMarkupExtensions(typeof(ProgressBar))]
[assembly: GenerateMarkupExtensions(typeof(ActivityIndicator))]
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
[assembly: GenerateMarkupExtensions(typeof(StructuredItemsView))]
[assembly: GenerateMarkupExtensions(typeof(SelectableItemsView))]
[assembly: GenerateMarkupExtensions(typeof(GroupableItemsView))]
[assembly: GenerateMarkupExtensions(typeof(ReorderableItemsView))]
[assembly: GenerateMarkupExtensions(typeof(CarouselView))]
[assembly: GenerateMarkupExtensions(typeof(IndicatorView))]
[assembly: GenerateMarkupExtensions(typeof(ItemsLayout))]
[assembly: GenerateMarkupExtensions(typeof(LinearItemsLayout))]
[assembly: GenerateMarkupExtensions(typeof(GridItemsLayout))]
[assembly: GenerateMarkupExtensions(typeof(TemplatedView))]
[assembly: GenerateMarkupExtensions(typeof(TemplatedPage))]
[assembly: GenerateMarkupExtensions(typeof(Border))]
[assembly: GenerateMarkupExtensions(typeof(BoxView))]
[assembly: GenerateMarkupExtensions(typeof(GraphicsView))]
[assembly: GenerateMarkupExtensions(typeof(Shape))]
[assembly: GenerateMarkupExtensions(typeof(Line))]
[assembly: GenerateMarkupExtensions(typeof(Path))]
[assembly: GenerateMarkupExtensions(typeof(Polygon))]
[assembly: GenerateMarkupExtensions(typeof(Polyline))]
[assembly: GenerateMarkupExtensions(typeof(Rectangle))]
[assembly: GenerateMarkupExtensions(typeof(RoundRectangle))]
[assembly: GenerateMarkupExtensions(typeof(CompositeTransform))]
[assembly: GenerateMarkupExtensions(typeof(Shadow))]
[assembly: GenerateMarkupExtensions(typeof(LinearGradientBrush))]
[assembly: GenerateMarkupExtensions(typeof(RadialGradientBrush))]
[assembly: GenerateMarkupExtensions(typeof(GradientStop))]
[assembly: GenerateMarkupExtensions(typeof(PathFigure))]
[assembly: GenerateMarkupExtensions(typeof(Picker))]
[assembly: GenerateMarkupExtensions(typeof(DatePicker))]
[assembly: GenerateMarkupExtensions(typeof(TimePicker))]

// Only this property: a typeof(Application) line would also emit Resources and the obsolete MainPage
[assembly: MarkupSetter(typeof(Application), nameof(Application.UserAppTheme),
	Description = "Gets or sets the theme that the app uses instead of the device's. <see cref=\"global::Microsoft.Maui.ApplicationModel.AppTheme.Unspecified\"/>, the default, follows the device. In a subclass, call <c>this.UserAppTheme(...)</c>.")]

// Only the context actions of the obsolete ListView read it
[assembly: MarkupSkip(typeof(MenuItem), nameof(MenuItem.IsDestructive))]

// MAUI has no summary for them, or one that doesn't say where they work and what null does
[assembly: MarkupSetter(typeof(Window), nameof(Window.Title),
	Description = "Gets or sets the window's title. With <see langword=\"null\"/>, the default, the window uses the title of its <see cref=\"global::Microsoft.Maui.Controls.Shell\"/>, if it has one.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.FlowDirection),
	Description = "Gets or sets whether the window's pages read from left to right or from right to left. The default follows the device's language.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.TitleBar),
	Description = "Gets or sets the window's custom title bar, or <see langword=\"null\"/> for the system's own. It works on Windows and Mac Catalyst. .NET MAUI accepts only its <see cref=\"global::Microsoft.Maui.Controls.TitleBar\"/> control and ignores any other <see cref=\"global::Microsoft.Maui.ITitleBar\"/>.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.IsMinimizable),
	Description = "Gets or sets whether the user can minimize the window. It works on Windows only. The default is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.IsMaximizable),
	Description = "Gets or sets whether the user can maximize the window. It works on Windows only. The default is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.StatusBarTheme),
	Description = "Gets or sets the status bar's theme on Android and iOS. <see cref=\"global::Microsoft.Maui.StatusBarTheme.Light\"/> shows dark icons for a light background, and <see cref=\"global::Microsoft.Maui.StatusBarTheme.Dark\"/> shows light icons for a dark one. The default follows the app's theme.")]

// MAUI has no summary, and doesn't say that phones ignore them or that Mac Catalyst loses an early value
[assembly: MarkupSetter(typeof(Window), nameof(Window.X),
	Description = "Gets or sets the distance from the left edge of the main screen to the window, in device-independent units. It works on Windows and Mac Catalyst. On Mac Catalyst, set it when the window is created, for example in <c>OnCreated</c>: .NET MAUI loses a value that is set earlier.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.Y),
	Description = "Gets or sets the distance from the top edge of the main screen to the window, in device-independent units. It works on Windows and Mac Catalyst. On Mac Catalyst, set it when the window is created, for example in <c>OnCreated</c>: .NET MAUI loses a value that is set earlier.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.Width),
	Description = "Gets or sets the window's width, in device-independent units. It works on Windows and Mac Catalyst. On Mac Catalyst, set it when the window is created, for example in <c>OnCreated</c>: .NET MAUI loses a value that is set earlier.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.Height),
	Description = "Gets or sets the window's height, in device-independent units. It works on Windows and Mac Catalyst. On Mac Catalyst, set it when the window is created, for example in <c>OnCreated</c>: .NET MAUI loses a value that is set earlier.")]

// A row uses the property's name, so MethodName keeps the names that VisualElement's methods have
[assembly: MarkupSetter(typeof(Window), nameof(Window.MinimumWidth), MethodName = "MinWidth",
	Description = "Gets or sets the smallest width the user can give the window, in device-independent units. It works on Windows and Mac Catalyst.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.MinimumHeight), MethodName = "MinHeight",
	Description = "Gets or sets the smallest height the user can give the window, in device-independent units. It works on Windows and Mac Catalyst.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.MaximumWidth), MethodName = "MaxWidth",
	Description = "Gets or sets the largest width the user can give the window, in device-independent units. It works on Windows and Mac Catalyst.")]
[assembly: MarkupSetter(typeof(Window), nameof(Window.MaximumHeight), MethodName = "MaxHeight",
	Description = "Gets or sets the largest height the user can give the window, in device-independent units. It works on Windows and Mac Catalyst.")]

// MAUI's summaries are wrong about where LeadingContent sits, or full of line breaks
[assembly: MarkupSetter(typeof(TitleBar), nameof(TitleBar.LeadingContent),
	Description = "Gets or sets the view at the start of the title bar, before the icon, or <see langword=\"null\"/> for none. The user can't drag the window by it.")]
[assembly: MarkupSetter(typeof(TitleBar), nameof(TitleBar.Content),
	Description = "Gets or sets the view in the middle of the title bar, or <see langword=\"null\"/> for none. The user can't drag the window by it.")]
[assembly: MarkupSetter(typeof(TitleBar), nameof(TitleBar.TrailingContent),
	Description = "Gets or sets the view at the end of the title bar, or <see langword=\"null\"/> for none. The user can't drag the window by it.")]

// MAUI's summaries don't say which images work, or call IsEnabled internal
[assembly: MarkupSetter(typeof(MenuItem), nameof(MenuItem.IconImageSource),
	Description = "Gets or sets the item's icon, or <see langword=\"null\"/> for none. In a Mac Catalyst menu and in the overflow menu of an iOS toolbar, it must be a file or font image.")]
[assembly: MarkupSetter(typeof(MenuItem), nameof(MenuItem.IsEnabled),
	Description = "Gets or sets whether the user can choose the item. A <see cref=\"global::Microsoft.Maui.Controls.MenuItem.Command\"/> that can't execute also disables it. The default is <see langword=\"true\"/>.")]

// MAUI's summaries don't say what the values do on each platform
[assembly: MarkupSetter(typeof(ToolbarItem), nameof(ToolbarItem.Order),
	Description = "Gets or sets whether the item is on the toolbar (<see cref=\"global::Microsoft.Maui.Controls.ToolbarItemOrder.Primary\"/>, the default) or in its overflow menu (<see cref=\"global::Microsoft.Maui.Controls.ToolbarItemOrder.Secondary\"/>). On iOS and Mac Catalyst, an item in the overflow menu needs a <see cref=\"global::Microsoft.Maui.Controls.MenuItem.Text\"/>: without one, the app throws an exception. Set it before the page is shown.")]
[assembly: MarkupSetter(typeof(ToolbarItem), nameof(ToolbarItem.Priority),
	Description = "Gets or sets the item's place on the toolbar. A lower number comes first. Set it before the page is shown. The default is 0.")]
[assembly: MarkupSetter(typeof(ToolbarItem), nameof(ToolbarItem.BadgeText),
	Description = "Gets or sets the text of the item's badge. With <see langword=\"null\"/> there is no badge, and an empty text shows a dot. An item in the overflow menu shows no badge. Windows shows only numbers, and a dot for any other text. iOS and Mac Catalyst need version 26 or later.")]
[assembly: MarkupSetter(typeof(ToolbarItem), nameof(ToolbarItem.BadgeColor),
	Description = "Gets or sets the background color of the item's badge, or <see langword=\"null\"/> for the platform's own color. iOS and Mac Catalyst need version 26 or later.")]
[assembly: MarkupSetter(typeof(ToolbarItem), nameof(ToolbarItem.BadgeTextColor),
	Description = "Gets or sets the text color of the item's badge, or <see langword=\"null\"/> for the platform's own color. iOS and Mac Catalyst need version 26 or later.")]

// MAUI has no summary for them
[assembly: MarkupSetter(typeof(MenuBarItem), nameof(MenuBarItem.IsEnabled),
	Description = "Gets or sets whether the user can use the menu. The default is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(MenuBarItem), nameof(MenuBarItem.Priority),
	Description = "Gets or sets the menu's place in the menu bar. A lower number comes first. Set it before the menu bar is shown. The default is 0.")]

// MAUI's summaries don't say that the platforms name keys differently and drop each other's modifiers
[assembly: MarkupSetter(typeof(KeyboardAccelerator), nameof(KeyboardAccelerator.Key),
	Description = "Gets or sets the key of the shortcut, such as S, or <see langword=\"null\"/> for no shortcut. Special keys have a different name on each platform: F5 on Windows is UIKeyInputF5 on Mac Catalyst.")]
[assembly: MarkupSetter(typeof(KeyboardAccelerator), nameof(KeyboardAccelerator.Modifiers),
	Description = "Gets or sets the keys to hold down with <see cref=\"global::Microsoft.Maui.Controls.KeyboardAccelerator.Key\"/>, such as <see cref=\"global::Microsoft.Maui.KeyboardAcceleratorModifiers.Ctrl\"/>. Windows ignores <see cref=\"global::Microsoft.Maui.KeyboardAcceleratorModifiers.Cmd\"/> and Mac Catalyst ignores <see cref=\"global::Microsoft.Maui.KeyboardAcceleratorModifiers.Windows\"/>: there, the shortcut works without that key. The default is <see cref=\"global::Microsoft.Maui.KeyboardAcceleratorModifiers.None\"/>.")]

[assembly: GenerateMarkupExtensions(typeof(Window))]
[assembly: GenerateMarkupExtensions(typeof(TitleBar))]
[assembly: GenerateMarkupExtensions(typeof(MenuItem))]
[assembly: GenerateMarkupExtensions(typeof(ToolbarItem))]
[assembly: GenerateMarkupExtensions(typeof(MenuBarItem))]
[assembly: GenerateMarkupExtensions(typeof(KeyboardAccelerator))]
[assembly: GenerateMarkupExtensions(typeof(WebView))]
[assembly: GenerateMarkupExtensions(typeof(UrlWebViewSource))]
[assembly: GenerateMarkupExtensions(typeof(HtmlWebViewSource))]
// Generates nothing yet: both setters are written by hand, in HybridWebViewExtensions.cs. A property that .NET MAUI adds later gets its method from this line
[assembly: GenerateMarkupExtensions(typeof(HybridWebView))]
[assembly: GenerateMarkupExtensions(typeof(InputView))]
[assembly: GenerateMarkupExtensions(typeof(Entry))]
[assembly: GenerateMarkupExtensions(typeof(Editor))]
[assembly: GenerateMarkupExtensions(typeof(SearchBar))]

// The page types below are generated whole too. These rows only replace a MAUI summary that is missing or wrong.
[assembly: MarkupSetter(typeof(ContentPage), nameof(ContentPage.HideSoftInputOnTapped),
	// MAUI's summary says "anywhere" and doesn't say which platforms do it
	Description = "Gets or sets whether tapping outside a text field hides the keyboard. It has no effect on Windows.")]
[assembly: MarkupSetter(typeof(NavigationPage), nameof(NavigationPage.BarBackground),
	// MAUI's summary doesn't say which of the two bar backgrounds wins
	Description = "Gets or sets the brush that paints the navigation bar's background. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.NavigationPage.BarBackgroundColor\"/>.")]
[assembly: MarkupSetter(typeof(NavigationPage), nameof(NavigationPage.BarTextColor),
	// MAUI's summary says that it is the text, not its color
	Description = "Gets or sets the color of the title in the navigation bar. On iOS, Mac Catalyst and Android, the back button and other icons use it too when no icon color is set.")]
[assembly: MarkupSetter(typeof(TabbedPage), nameof(TabbedPage.BarBackground),
	// MAUI's summary doesn't say which of the two bar backgrounds wins
	Description = "Gets or sets the brush that paints the tab bar's background. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.TabbedPage.BarBackgroundColor\"/>.")]
[assembly: MarkupSetter(typeof(TabbedPage), nameof(TabbedPage.BarBackgroundColor),
	// MAUI's summary doesn't say that iOS 26 can ignore it
	Description = "Gets or sets the background color of the tab bar. iOS 26 and Mac Catalyst 26 or later can ignore it.")]
[assembly: MarkupSetter(typeof(TabbedPage), nameof(TabbedPage.UnselectedTabColor),
	// MAUI's summary doesn't say that iOS 26 can ignore it
	Description = "Gets or sets the color of unselected tabs. iOS 26 and Mac Catalyst 26 or later can ignore it.")]
[assembly: MarkupSetter(typeof(FlyoutPage), nameof(FlyoutPage.IsPresented),
	// MAUI's summary doesn't say when it throws
	Description = "Gets or sets whether the flyout is open. <see langword=\"false\"/> throws <see cref=\"global::System.InvalidOperationException\"/> while the flyout and the detail page stand side by side, which <see cref=\"global::Microsoft.Maui.Controls.FlyoutPage.FlyoutLayoutBehavior\"/> can cause on any device but a phone. To keep a view model in sync when the user opens or closes the flyout, bind it with <see cref=\"global::Microsoft.Maui.Controls.BindingMode.TwoWay\"/>: the default is one-way.")]
[assembly: MarkupSetter(typeof(FlyoutPage), nameof(FlyoutPage.IsGestureEnabled),
	// MAUI's summary doesn't say that Windows ignores it
	Description = "Gets or sets whether a swipe opens the flyout. It has no effect on Windows.")]
[assembly: MarkupSetter(typeof(FlyoutPage), nameof(FlyoutPage.FlyoutLayoutBehavior),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout stands side by side with the detail page or opens over it. A phone always opens it over the detail page. The default value is <see cref=\"global::Microsoft.Maui.Controls.FlyoutLayoutBehavior.Default\"/>, which shows them side by side in landscape.")]
[assembly: MarkupSetter(typeof(MultiPage<Page>), nameof(MultiPage<Page>.ItemsSource),
	// MAUI has no summary for it
	Description = "Gets or sets the items to create one page each for. It replaces the pages added with <c>Children</c>. <see langword=\"null\"/> removes the pages and lets <c>Children</c> add pages again. Set <see cref=\"global::Microsoft.Maui.Controls.MultiPage{T}.ItemTemplate\"/> too, before the page is shown: without a template the pages are empty, and .NET MAUI 11.0.20 and earlier throw <see cref=\"global::System.InvalidCastException\"/> when they show one (dotnet/maui#42438, fixed for a later release).")]
[assembly: MarkupSetter(typeof(MultiPage<Page>), nameof(MultiPage<Page>.SelectedItem),
	// MAUI has no summary for it
	Description = "Gets or sets the item of <see cref=\"global::Microsoft.Maui.Controls.MultiPage{T}.ItemsSource\"/> whose page is shown. Without <c>ItemsSource</c>, use <see cref=\"global::Microsoft.Maui.Controls.MultiPage{T}.CurrentPage\"/> instead.")]
[assembly: MarkupSetter(typeof(MultiPage<Page>), nameof(MultiPage<Page>.CurrentPage),
	// MAUI has no summary for it
	Description = "Gets or sets the page that is shown. It has to be one of the pages in <c>Children</c>, not a page inside a tab's <c>NavigationPage</c>. Set it after adding the pages: adding a page makes .NET MAUI go back to the first one when the current page isn't a child yet.")]

// Obsolete in .NET MAUI. Strings, because nameof() of an obsolete property fails the build
[assembly: MarkupSkip(typeof(Page), "IsBusy")]
[assembly: MarkupSkip(typeof(Page), "ContainerArea")]

// The generator has no summary for an attached property
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.BackButtonTitleProperty), typeof(Page),
	Description = "Gets or sets the text of the back button. On iOS and Mac Catalyst, set it on the page that the button goes back to, and the button shows it. On Android, set it on the page that shows the button: a screen reader reads it, unless the back button accessibility label is set, but it isn't shown. Windows ignores it. <see langword=\"null\"/> keeps the default text.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.BackButtonAccessibilityLabelProperty), typeof(Page),
	Description = "Gets or sets the text that a screen reader reads for the back button. Set it on the page that shows the button. On iOS and Mac Catalyst, .NET MAUI 11.0.20 and earlier use the text of the page that the button goes back to instead (dotnet/maui#41703, fixed for a later release). <see langword=\"null\"/> keeps the default text.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.HasNavigationBarProperty), typeof(Page),
	Description = "Gets or sets whether the navigation bar shows while this page is the current page of a <c>NavigationPage</c>. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.HasBackButtonProperty), typeof(Page),
	Description = "Gets or sets whether the back button shows while this page is the current page of a <c>NavigationPage</c>. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.TitleIconImageSourceProperty), typeof(Page),
	Description = "Gets or sets the icon in the navigation bar while this page is the current page of a <c>NavigationPage</c>. On Android and Windows, it shows beside the title. On iOS and Mac Catalyst, it replaces the title. <see langword=\"null\"/> removes it.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.IconColorProperty), typeof(Page),
	// iOS and Mac Catalyst read only the page's value (NavigationViewHandlerToolbarHelper in .NET MAUI)
	Description = "Gets or sets the color of the back button and other icons in the navigation bar while this page is current. With <see langword=\"null\"/>, iOS, Mac Catalyst and Android use the <c>NavigationPage</c>'s <c>BarTextColor</c> when it is set, and otherwise the default color. Windows uses the default color. On Android and Windows, you can also set it on the <c>NavigationPage</c>, and the page's value wins.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.TitleViewProperty), typeof(Page),
	Description = "Gets or sets the view that replaces the title while this page is the current page of a <c>NavigationPage</c>. <see langword=\"null\"/> brings the title back.")]
[assembly: MarkupAttached(typeof(TabbedPage), nameof(TabbedPage.BadgeTextProperty), typeof(Page),
	Description = "Gets or sets the text of the badge on this page's tab. <c>\"\"</c> shows a dot and <see langword=\"null\"/> removes the badge. Windows shows a dot for text that isn't a number. It works only on a direct child of a <c>TabbedPage</c>.")]
[assembly: MarkupAttached(typeof(TabbedPage), nameof(TabbedPage.BadgeColorProperty), typeof(Page),
	Description = "Gets or sets the background color of the badge on this page's tab. <see langword=\"null\"/> keeps the platform's color. iOS 18 and Mac Catalyst 18 or later can ignore it.")]
[assembly: MarkupAttached(typeof(TabbedPage), nameof(TabbedPage.BadgeTextColorProperty), typeof(Page),
	Description = "Gets or sets the text color of the badge on this page's tab. <see langword=\"null\"/> keeps the platform's color. iOS 18 and Mac Catalyst 18 or later can ignore it.")]

[assembly: GenerateMarkupExtensions(typeof(Page))]
[assembly: GenerateMarkupExtensions(typeof(ContentPage))]
[assembly: GenerateMarkupExtensions(typeof(NavigationPage))]
// MultiPage<Page>, because a method can't take MultiPage<T>, and TabbedPage derives from MultiPage<Page>
[assembly: GenerateMarkupExtensions(typeof(MultiPage<Page>))]
[assembly: GenerateMarkupExtensions(typeof(TabbedPage))]
[assembly: GenerateMarkupExtensions(typeof(FlyoutPage))]

// Shell, its items, BackButtonBehavior and SearchHandler are generated whole too. These rows only replace a MAUI summary that is missing, wrong or unclear.
[assembly: GenerateMarkupExtensions(typeof(Shell))]
[assembly: GenerateMarkupExtensions(typeof(BaseShellItem))]
[assembly: GenerateMarkupExtensions(typeof(ShellGroupItem))]
[assembly: GenerateMarkupExtensions(typeof(ShellItem))]
[assembly: GenerateMarkupExtensions(typeof(ShellSection))]
[assembly: GenerateMarkupExtensions(typeof(ShellContent))]
[assembly: GenerateMarkupExtensions(typeof(ShellContentQueryParameter))]
[assembly: GenerateMarkupExtensions(typeof(BackButtonBehavior))]
[assembly: GenerateMarkupExtensions(typeof(SearchHandler))]

// Obsolete in .NET MAUI
[assembly: MarkupSkip(typeof(SearchHandler), "DisplayMemberName")]

// Hand-written in BaseShellItemExtensions, so that null throws at the call
[assembly: MarkupSkip(typeof(BaseShellItem), nameof(BaseShellItem.Route))]

[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBehavior),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout opens over the page, always shows beside it or is disabled. Without a value, it works in a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> and is disabled in a <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutIsPresented),
	// MAUI's summary says "visible status"
	Description = "Gets or sets whether the flyout is open. .NET MAUI updates it when the user opens or closes the flyout.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutWidth),
	// MAUI's summary doesn't explain the default value
	Description = "Gets or sets the width of the flyout. The default value, -1, keeps the platform's width.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeight),
	// MAUI's summary doesn't explain the default value
	Description = "Gets or sets the height of the flyout. The default value, -1, is the full height.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackdrop),
	// MAUI's summary doesn't say what the backdrop is
	Description = "Gets or sets the brush that covers the page while the flyout is open. <see langword=\"null\"/> keeps the default.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackground),
	// MAUI's summary says that it is a color, and not which of the two backgrounds wins
	Description = "Gets or sets the brush that paints the flyout's background. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutBackgroundColor\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackgroundColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the background color of the flyout. <see langword=\"null\"/> keeps the platform's color.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackgroundImage),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the image behind the content of the flyout, or <see langword=\"null\"/> to remove it.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackgroundImageAspect),
	// MAUI's summary calls it an aspect ratio
	Description = "Gets or sets how the flyout's background image fills the flyout. The default value is <see cref=\"global::Microsoft.Maui.Aspect.AspectFit\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeaderBehavior),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout's header stays in place, scrolls away or shrinks when the user scrolls the flyout.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutVerticalScrollMode),
	// MAUI's summary doesn't start with "Gets or sets" and doesn't name the default
	Description = "Gets or sets whether the list of items in the flyout scrolls. The default value is <see cref=\"global::Microsoft.Maui.Controls.ScrollMode.Auto\"/>, which scrolls when the items don't fit.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutIcon),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the icon of the button that opens the flyout. <see langword=\"null\"/> keeps the default icon.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeader),
	// MAUI's type is object, but it shows only a View
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.View\"/> at the top of the flyout, or <see langword=\"null\"/> to remove it. A value that isn't a <see cref=\"global::Microsoft.Maui.Controls.View\"/> shows nothing. <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutHeaderTemplate\"/> wins when it is set.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutFooter),
	// MAUI's type is object, but it shows only a View
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.View\"/> at the bottom of the flyout, or <see langword=\"null\"/> to remove it. A value that isn't a <see cref=\"global::Microsoft.Maui.Controls.View\"/> shows nothing. <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutFooterTemplate\"/> wins when it is set.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutContent),
	// MAUI has no summary for it
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.View\"/> that replaces the list of items in the flyout. <see langword=\"null\"/> brings the list back. A value that isn't a <see cref=\"global::Microsoft.Maui.Controls.View\"/> is ignored. <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutContentTemplate\"/> wins when it is set.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeaderTemplate), ParameterName = "template",
	// MAUI's summary doesn't say which of the two wins
	Description = "Gets or sets the template that creates the flyout's header. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutHeader\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutFooterTemplate), ParameterName = "template",
	// MAUI's summary doesn't say which of the two wins
	Description = "Gets or sets the template that creates the flyout's footer. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutFooter\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutContentTemplate), ParameterName = "template",
	// MAUI has no summary for it
	Description = "Gets or sets the template that creates the view that replaces the list of items in the flyout. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutContent\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.ItemTemplate), ParameterName = "template",
	// MAUI's summary says "the Items", but the template makes the rows of the flyout
	Description = "Gets or sets the template of the rows that the flyout shows for flyout items, tabs and contents. Each row's binding context is a <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem\"/>. An item's own template wins. <see langword=\"null\"/> keeps the default look.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.MenuItemTemplate), ParameterName = "template",
	// MAUI's summary doesn't say where the menu items show, or that MAUI wraps a menu item of the Shell in an internal ShellItem
	Description = "Gets or sets the template of the rows that the flyout shows for menu items. For a menu item in <see cref=\"global::Microsoft.Maui.Controls.Shell.Items\"/>, the row's binding context is a <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem\"/>: bind to its <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.Title\"/>, not to <see cref=\"global::Microsoft.Maui.Controls.MenuItem.Text\"/>. A menu item's own template wins. <see langword=\"null\"/> keeps the default look.")]

// .NET MAUI's own methods take every BindableObject. ShellSetting in the Analyzers project lists the objects that it reads each value from: MCTM019 and MCTM020 report the others.
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.BackButtonBehaviorProperty), typeof(BindableObject),
	// A page without a value uses the Shell's, and .NET MAUI reads no other type (Shell.GetEffectiveBackButtonBehavior)
	Description = "Gets or sets how the back button looks and what it does while a page is current. Set it on the page, or on the Shell for every page that has none. .NET MAUI ignores it on other objects.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.PresentationModeProperty), typeof(BindableObject),
	// MAUI's parameter text talks about the visibility of the tabs
	Description = "Gets or sets whether Shell pushes a page or shows it as a modal page, and whether that is animated. Set it on the page before Shell navigates to it: .NET MAUI ignores it on the Shell and its items. The default value is <see cref=\"global::Microsoft.Maui.Controls.PresentationMode.Animated\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutBehaviorProperty), typeof(BindableObject),
	// MAUI's summary doesn't say what the values choose between, or whose value wins
	Description = "Gets or sets whether the flyout opens over the page, always shows beside it or is disabled. The page's value wins, then its tab's, its flyout item's and the Shell's. Without any, the flyout works in a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> and is disabled in a <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.NavBarIsVisibleProperty), typeof(BindableObject),
	// iOS reads only the page's value, which .NET MAUI copies from the Shell until the Shell is shown
	Description = "Gets or sets whether the navigation bar shows while this page is current. Set it on the page, or on the Shell before it is shown. Without a value, Android and Windows hide a bar that has nothing to show.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.NavBarVisibilityAnimationEnabledProperty), typeof(BindableObject),
	// Only .NET MAUI's iOS code reads it
	Description = "Gets or sets whether the navigation bar slides in and out when it shows or hides, on iOS and Mac Catalyst. Android and Windows ignore it. Set it on the page, or on the Shell before it is shown. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.NavBarHasShadowProperty), typeof(BindableObject),
	// Windows has no code that reads it, and Android's code gives a Material 3 bar no shadow
	Description = "Gets or sets whether the navigation bar has a shadow while this page is current. Set it on the page, or on the Shell before it is shown. Android has the shadow by default, and none with Material 3. Windows ignores it.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.SearchHandlerProperty), typeof(BindableObject),
	// iOS and Android read only the current page's value. Windows also asks the items around it, but not the Shell
	Description = "Gets or sets the search box in the navigation bar while a page is current. Set it on the page. .NET MAUI ignores it on the Shell, and on a Shell item it works only on Windows. <see langword=\"null\"/> removes the search box. On Windows, a change while the page shows takes effect only at the next navigation.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutItemIsVisibleProperty), typeof(BindableObject),
	Description = "Gets or sets whether the flyout lists this item, such as a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or a <see cref=\"global::Microsoft.Maui.Controls.MenuItem\"/>. .NET MAUI ignores it on a page and on the Shell. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarIsVisibleProperty), typeof(BindableObject),
	// .NET MAUI copies the value of a Shell or an item to its contents, and a content's value wins over its page's
	Description = "Gets or sets whether the tab bar shows while this page or item is current. Without a value, it shows when there is more than one tab. A value set on a Shell, <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> or <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> before the Shell is shown wins over the pages' values.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TitleViewProperty), typeof(BindableObject),
	Description = "Gets or sets the view that replaces the title in the navigation bar while this page or item is current. <see langword=\"null\"/> on a page brings the title back, also when the Shell has a title view.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.MenuItemTemplateProperty), typeof(BindableObject), ParameterName = "template",
	// A ShellContent's template is read before the menu item's own (Shell.GetBindableObjectWithFlyoutItemTemplate)
	Description = "Gets or sets the template of a menu item's row in the flyout. Set it on the <see cref=\"global::Microsoft.Maui.Controls.MenuItem\"/>, or on a <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> for all of its menu items, where it wins over their own. It wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.MenuItemTemplate\"/>. For a menu item in <see cref=\"global::Microsoft.Maui.Controls.Shell.Items\"/>, the row's binding context is a <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem\"/>: bind to its <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.Title\"/>, not to <see cref=\"global::Microsoft.Maui.Controls.MenuItem.Text\"/>. With <see langword=\"null\"/>, the row has the default look.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.ItemTemplateProperty), typeof(BindableObject), ParameterName = "template",
	// MAUI's summary doesn't say that the template makes a row of the flyout
	Description = "Gets or sets the template of an item's row in the flyout. .NET MAUI ignores it on a page and on a <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/>, which has no row. It wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.ItemTemplate\"/>. With <see langword=\"null\"/>, the row has the default look.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.BackgroundColorProperty), typeof(BindableObject),
	// Shell hides VisualElement.BackgroundColorProperty with its own, so the two methods set different things on a Shell
	Description = "Gets or sets the background color of the navigation bar. On a tab, a flyout item or the Shell, it also colors a tab bar that has no color of its own, except on iOS 26 and Mac Catalyst. On a Shell, <c>BackgroundColor(...)</c> sets the page background instead, not the bar. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.BackgroundProperty), typeof(BindableObject),
	// Shell hides VisualElement.BackgroundProperty with its own, so the two methods set different things on a Shell
	Description = "Gets or sets the brush that paints the background of the navigation bar. It wins over <c>ShellBackgroundColor(...)</c>. On a tab, a flyout item or the Shell, it also paints a tab bar that has no color of its own, except on Windows. On a Shell, <c>Background(...)</c> sets the page background instead, not the bar. <see langword=\"null\"/> uses the brush of the tab, the flyout item or the Shell that it is in.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.ForegroundColorProperty), typeof(BindableObject),
	// MAUI's text doesn't name the selected tab
	Description = "Gets or sets the color of the back button and the icons in the navigation bar. On a tab, a flyout item or the Shell, it also colors the selected tab's icon when <c>ShellTabBarForegroundColor(...)</c> isn't set, and its title when no title color is set either. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color. On iOS 26 and Mac Catalyst 26, the toolbar items and the flyout button take it only from the page or the Shell. On every iOS and Mac Catalyst version, a back button with an <c>IconOverride</c> does too. On Windows, the back button is in the window's title bar, which doesn't get the navigation bar's color, so a light color can be unreadable there.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TitleColorProperty), typeof(BindableObject),
	// MAUI's summary says that it is the tab bar's title
	Description = "Gets or sets the color of the title in the navigation bar. On a tab, a flyout item or the Shell, it also colors the selected tab's title when <c>ShellTabBarTitleColor(...)</c> isn't set, and its icon when no foreground color is set either. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.DisabledColorProperty), typeof(BindableObject),
	// MAUI uses it only as the fallback for TabBarDisabledColor (ShellAppearance.EffectiveTabBarDisabledColor)
	Description = "Gets or sets the color of the disabled tabs in the tab bar when <c>ShellTabBarDisabledColor(...)</c> isn't set. Nothing else uses it. Set it on a tab, a flyout item or the Shell: a value on a page has no effect. On iOS and Mac Catalyst, it doesn't color the icons.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.UnselectedColorProperty), typeof(BindableObject),
	// MAUI's summary says that it is only the tab bar's
	Description = "Gets or sets the color of the unselected tabs at the top of the page. On a tab, a flyout item or the Shell, it also colors the unselected tabs in the tab bar when <c>ShellTabBarUnselectedColor(...)</c> isn't set, except on iOS 26 and Mac Catalyst. On Windows, a value on a page has no effect. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarBackgroundColorProperty), typeof(BindableObject),
	// The tab bar never reads a page (Shell.WalkToPage goes from the flyout item to the tab only)
	Description = "Gets or sets the background color of the tab bar. Without it, the tab bar has the background of the navigation bar. Set it on a tab, a flyout item or the Shell: a value on a page has no effect. iOS 26 and Mac Catalyst ignore it.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarForegroundColorProperty), typeof(BindableObject),
	// MAUI's summary doesn't say that only the selected tab uses it
	Description = "Gets or sets the color of the selected tab's icon in the tab bar, and of its title when neither <c>ShellTabBarTitleColor(...)</c> nor <c>ShellTitleColor(...)</c> is set. Set it on a tab, a flyout item or the Shell: a value on a page has no effect.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarTitleColorProperty), typeof(BindableObject),
	// MAUI's summary doesn't say that only the selected tab uses it
	Description = "Gets or sets the color of the selected tab's title in the tab bar, and of its icon when neither <c>ShellTabBarForegroundColor(...)</c> nor <c>ShellForegroundColor(...)</c> is set. Set it on a tab, a flyout item or the Shell: a value on a page has no effect.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarUnselectedColorProperty), typeof(BindableObject),
	Description = "Gets or sets the color of the unselected tabs in the tab bar. Set it on a tab, a flyout item or the Shell: a value on a page has no effect. On iOS 26, it colors only a disabled tab's icon. Mac Catalyst ignores it.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarDisabledColorProperty), typeof(BindableObject),
	Description = "Gets or sets the color of the disabled tabs in the tab bar. Set it on a tab, a flyout item or the Shell: a value on a page has no effect. On Mac Catalyst and on iOS before 26, the icon takes it only from the Shell. On iOS 26, it colors only the title.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutBackdropProperty), typeof(BindableObject),
	// The flyout reads only the current flyout item and the Shell (Shell.WalkToPage), and Windows only the Shell
	Description = "Gets or sets the brush that covers the page while the flyout is open. Set it on the Shell. A <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> can have its own while it is current, but Windows ignores that one.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutWidthProperty), typeof(BindableObject),
	// The flyout reads only the current flyout item and the Shell (Shell.WalkToPage), and Android and Windows only the Shell
	Description = "Gets or sets the width of the flyout. Set it on the Shell. A <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> can have its own while it is current, but Android and Windows ignore that one. The default value, -1, keeps the platform's width.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutHeightProperty), typeof(BindableObject),
	// The flyout reads only the current flyout item and the Shell (Shell.WalkToPage), and Android only the Shell
	Description = "Gets or sets the height of the flyout. Set it on the Shell. A <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> can have its own while it is current, but Android ignores that one. The default value, -1, keeps the platform's height.")]

[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.Icon),
	// .NET MAUI copies the first icon to FlyoutIcon only
	Description = "Gets or sets the icon of this item's tab. The flyout shows it too, unless <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.FlyoutIcon\"/> is set. When you change it later, set <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.FlyoutIcon\"/> too: the flyout keeps the first icon.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.FlyoutIcon),
	// MAUI's summary doesn't say what the flyout shows without it
	Description = "Gets or sets the icon of this item in the flyout. Without it, the flyout shows <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.Icon\"/>.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.IsEnabled),
	// The tab bar reads the tab, and Windows a ShellContent without one. The flyout asks the top item (Shell.OnFlyoutItemSelectedAsync)
	Description = "Gets or sets whether the user can select this item. Set it on a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/> to disable a tab, or on a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> to disable it in the flyout. A <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> doesn't disable its tab, except on Windows when it isn't inside a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/>. <c>GoToAsync</c> still opens a disabled item.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.IsVisible),
	// MAUI's summary doesn't say what hiding does to navigation
	Description = "Gets or sets whether this item shows in the tab bar and the flyout. <c>GoToAsync</c> can't open a hidden item.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.FlyoutItemIsVisible),
	// MAUI's summary doesn't say what hiding does to navigation
	Description = "Gets or sets whether this item shows in the flyout. <c>GoToAsync</c> can still open it.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.BadgeText),
	// MAUI's summary doesn't say what an empty text shows, or which items show a badge
	Description = "Gets or sets the text of the badge on this item's tab. <c>\"\"</c> shows a dot and <see langword=\"null\"/> removes the badge. Windows shows a dot for text that isn't a number. It works on a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/>, and on a <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> that isn't inside a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/>. On Windows, a later change on a <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> shows only after the user switches tabs. For a badge that changes, put the <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> in a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/> and set the badge on the <see cref=\"global::Microsoft.Maui.Controls.Tab\"/>. The flyout shows no badges.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.BadgeColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the background color of the badge on this item's tab. <see langword=\"null\"/> keeps the platform's color. iOS 26 and Mac Catalyst ignore it. On Windows, a later change on a <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> shows only after the user switches tabs. A change on a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/> shows at once.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.BadgeTextColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the text color of the badge on this item's tab. Without it, the badge has the platform's color. iOS 26 and Mac Catalyst ignore it. On Windows, a later change on a <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> shows only after the user switches tabs. A change on a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/> shows at once.")]

[assembly: MarkupSetter(typeof(ShellGroupItem), nameof(ShellGroupItem.FlyoutDisplayOptions),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout shows one entry for this item, or one entry for each item inside it. A <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/>, and a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/> that isn't inside a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/>, have no entry of their own.")]

[assembly: MarkupSetter(typeof(ShellContent), nameof(ShellContent.ContentTemplate), ParameterName = "template",
	// MAUI's summary doesn't say when the page is created, or that Content is the other way
	Description = "Gets or sets the template that creates the page when it is shown first. Set either <c>ContentTemplate</c> or <c>Content</c>, not both.")]
[assembly: MarkupSetter(typeof(ShellContent), nameof(ShellContent.QueryString),
	// MAUI's summary doesn't say who gets the query or that values need encoding
	Description = "Gets or sets the query, for example <c>\"id=5&amp;name=Ann%20Lee\"</c>, that the page or its view model gets each time the content is selected. Encode the values with <see cref=\"global::System.Uri.EscapeDataString(string)\"/>.")]

[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.IsVisible),
	// MAUI's summary says "a value indicating whether"
	Description = "Gets or sets whether the back button in the navigation bar shows. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.Command),
	// MAUI's summary doesn't say that the page stays open, and Android's system back button isn't the button in the bar
	Description = "Gets or sets the command that runs when the user taps the back button in the navigation bar. .NET MAUI then doesn't go back itself. Android's system back button and back gesture don't run it.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.IconOverride),
	// MAUI's summary doesn't say what null does, or that Windows ignores it
	Description = "Gets or sets the icon to show instead of the back arrow. <see langword=\"null\"/> brings the arrow back. No effect on Windows.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.IsEnabled),
	// MAUI's summary doesn't mention the command
	Description = "Gets or sets whether the back button in the navigation bar works. With a <see cref=\"global::Microsoft.Maui.Controls.BackButtonBehavior.Command\"/>, its <c>CanExecute</c> must allow it too. Android's system back button still goes back.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.TextOverride),
	// MAUI's summary doesn't say that the text replaces the arrow on Android, or that Windows ignores it
	Description = "Gets or sets the text of the back button. On iOS, it stands next to the arrow when the title leaves room. On Android, it replaces the arrow, and only about four characters fit. <see langword=\"null\"/> brings the default back. No effect on Windows.")]

[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.AutomationId),
	// MAUI has no summary
	Description = "Gets or sets the id with which UI tests find the search box. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.CancelButtonColor),
	// Only iOS has a cancel button
	Description = "Gets or sets the color of the button that clears the search box, and of the Cancel button on iOS, except on iOS 26. <see langword=\"null\"/> keeps the platform's color.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearIcon),
	// MAUI's summary doesn't say that Windows ignores it
	Description = "Gets or sets the icon of the button that clears the search box. <see langword=\"null\"/> keeps the platform's icon. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearIconHelpText),
	// Only Android passes it to the screen reader, through the icon, and .NET MAUI copies it to the icon only when it's set after the icon
	Description = "Gets or sets the hint that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearIcon\"/>. Set it after the icon. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearIconName),
	// The same as ClearIconHelpText
	Description = "Gets or sets the name that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearIcon\"/>. Set it after the icon. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderCommand),
	// MAUI's summary doesn't say what the button is, or that the command shows and hides it
	Description = "Gets or sets the command that runs when the user taps the extra button in the empty search box. Its <c>CanExecute</c> shows and hides the button, through <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderEnabled\"/>. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderCommandParameter),
	// When it's set after the command, .NET MAUI asks CanExecute with CommandParameter instead
	Description = "Gets or sets the parameter for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderCommand\"/>. Set it before the command, or both in one call.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderEnabled),
	// MAUI's summary doesn't say what the button is, or that the command overwrites the value
	Description = "Gets or sets whether the empty search box shows an extra button, for example to scan a code. The default value is <see langword=\"false\"/>. <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderCommand\"/> overwrites it. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderHelpText),
	// Only Android passes it to the screen reader, through the icon
	Description = "Gets or sets the hint that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderIcon),
	// MAUI's summary doesn't say what the button is, or what null does
	Description = "Gets or sets the icon of the extra button in the empty search box. Without an icon, iOS shows a bookmark and Android shows no button. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderName),
	// The same as ClearPlaceholderHelpText
	Description = "Gets or sets the name that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.Command),
	// MAUI's summary doesn't say that a picked result runs it too, what it gets, or that CanExecute turns the search box off
	Description = "Gets or sets the command that runs when the user confirms the search or picks a result. It gets <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.CommandParameter\"/>, not the query. Its <c>CanExecute</c> turns the search box on and off: if it refuses an empty query that it gets as the parameter, the user can't type.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.CommandParameter),
	// Developers expect the query here
	Description = "Gets or sets the parameter for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.Command\"/>. It isn't the query: bind it to <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.Query\"/> for that. On Android, the query is already empty when the command runs for a picked result.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.FontAutoScalingEnabled),
	// MAUI has no summary
	Description = "Gets or sets whether the text follows the text size of the system's settings. The default value is <see langword=\"true\"/>. No effect on Android, where the text always does.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.IsSearchEnabled),
	// MAUI's summary doesn't say that the command overwrites the value
	Description = "Gets or sets whether the user can type in the search box. The default value is <see langword=\"true\"/>. The <c>CanExecute</c> of <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.Command\"/> overwrites it.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ItemsSource),
	// MAUI's summary doesn't say what else the results need
	Description = "Gets or sets the search results. They show while <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ShowsResults\"/> is <see langword=\"true\"/>. A binding needs <see cref=\"global::Microsoft.Maui.Controls.BindingMode.OneWay\"/> to show new results: the default is <see cref=\"global::Microsoft.Maui.Controls.BindingMode.OneTime\"/>. To open the result that the user picks, override <c>OnItemSelected</c> in a subclass.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ItemTemplate), ParameterName = "template")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.Keyboard),
	// MAUI's summary doesn't say what null does, or that Windows ignores it
	Description = "Gets or sets the on-screen keyboard for the search box. <see langword=\"null\"/> brings back the default one. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.Query),
	// MAUI's summary doesn't say who changes it
	Description = "Gets or sets the text in the search box. .NET MAUI updates it while the user types.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.QueryIcon),
	// MAUI's summary says "the icon displayed for the search query"
	Description = "Gets or sets the icon of the search box, which is a magnifier by default. Windows shows only an image file.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.QueryIconHelpText),
	// Only Android passes it to the screen reader, through the icon
	Description = "Gets or sets the hint that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.QueryIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.QueryIconName),
	// The same as QueryIconHelpText
	Description = "Gets or sets the name that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.QueryIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.SearchBoxVisibility),
	// MAUI's summary doesn't say what the values do
	Description = "Gets or sets whether the search box always shows (the default), collapses or is hidden. On iOS and Mac Catalyst, a collapsed one shows at first and hides when the user scrolls down the page. On Android, it is a search button. Windows never collapses it, and a change while the page shows takes effect there only when the user comes back to the page.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ShowsResults),
	// MAUI's summary doesn't say where the results come from, or that they're off by default
	Description = "Gets or sets whether <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ItemsSource\"/> shows as a list of results under the search box. The default value is <see langword=\"false\"/>.")]