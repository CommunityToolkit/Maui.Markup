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