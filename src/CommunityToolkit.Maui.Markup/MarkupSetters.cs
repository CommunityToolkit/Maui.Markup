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
[assembly: GenerateMarkupExtensions(typeof(Switch))]
[assembly: GenerateMarkupExtensions(typeof(CheckBox))]
[assembly: GenerateMarkupExtensions(typeof(RadioButton))]
[assembly: GenerateMarkupExtensions(typeof(Slider))]
[assembly: GenerateMarkupExtensions(typeof(Stepper))]
[assembly: GenerateMarkupExtensions(typeof(ProgressBar))]
[assembly: GenerateMarkupExtensions(typeof(ActivityIndicator))]