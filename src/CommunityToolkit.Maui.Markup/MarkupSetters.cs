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
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.Keyboard),
	// MAUI's summary doesn't say what null does, or that a custom keyboard overrides two other properties
	Description = "Gets or sets which on-screen keyboard opens, such as <see cref=\"global::Microsoft.Maui.Keyboard.Email\"/>. A <see langword=\"null\"/> value, like the default value, means <see cref=\"global::Microsoft.Maui.Keyboard.Default\"/>. <see cref=\"global::Microsoft.Maui.Keyboard.Plain\"/> and a keyboard from <see cref=\"global::Microsoft.Maui.Keyboard.Create(global::Microsoft.Maui.KeyboardFlags)\"/> also decide spell check and text prediction: choose them with the keyboard's flags, not with <see cref=\"global::Microsoft.Maui.Controls.InputView.IsSpellCheckEnabled\"/> and <see cref=\"global::Microsoft.Maui.Controls.InputView.IsTextPredictionEnabled\"/>.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.CursorPosition),
	// MAUI's summary states a range, but the property only rejects negative values
	Description = "Gets or sets the index in the text where the cursor is. .NET MAUI ignores a negative value.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.SelectionLength),
	// MAUI's summary doesn't say what a negative value does
	Description = "Gets or sets how many characters are selected, starting at <see cref=\"global::Microsoft.Maui.Controls.InputView.CursorPosition\"/>. .NET MAUI ignores a negative value.")]
[assembly: MarkupSetter(typeof(InputView), nameof(InputView.FontAttributes),
	// MAUI's summary says "this entry", but the property also covers Editor and SearchBar
	Description = "Gets or sets whether the text is bold, italic, both or neither.")]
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
	Description = "Gets or sets the maximum number of characters in the text. Longer text that code or a binding sets is cut as well (in .NET MAUI 11, not always in a search bar on Windows), and a view model with a two-way binding can get the cut text.")]
[assembly: MarkupSetter(typeof(Entry), nameof(Entry.ReturnType),
	// MAUI's summary doesn't say what the default is
	Description = "Gets or sets the label or icon of the return key on the on-screen keyboard. The default value is <see cref=\"global::Microsoft.Maui.ReturnType.Default\"/>.")]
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
	Description = "Gets or sets the command that runs when the user submits the search. The search bar is disabled while the command can't run. The search text isn't passed by itself: bind <see cref=\"global::Microsoft.Maui.Controls.SearchBar.SearchCommandParameter\"/> to it.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.SearchCommandParameter),
	// MAUI's summary doesn't say that a value set here doesn't follow the typed text
	Description = "Gets or sets the parameter that <see cref=\"global::Microsoft.Maui.Controls.SearchBar.SearchCommand\"/> gets. A value set here doesn't follow what the user types: to pass the search text, bind this property to <see cref=\"global::Microsoft.Maui.Controls.InputView.Text\"/>.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.CancelButtonColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the color of the cancel button. A <see langword=\"null\"/> value, which is the default, uses the platform's color.")]
[assembly: MarkupSetter(typeof(SearchBar), nameof(SearchBar.SearchIconColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the color of the search icon. A <see langword=\"null\"/> value, which is the default, uses the platform's color.")]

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
[assembly: GenerateMarkupExtensions(typeof(InputView))]
[assembly: GenerateMarkupExtensions(typeof(Entry))]
[assembly: GenerateMarkupExtensions(typeof(Editor))]
[assembly: GenerateMarkupExtensions(typeof(SearchBar))]