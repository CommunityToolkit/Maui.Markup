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
[assembly: GenerateMarkupExtensions(typeof(Picker))]
[assembly: GenerateMarkupExtensions(typeof(DatePicker))]
[assembly: GenerateMarkupExtensions(typeof(TimePicker))]