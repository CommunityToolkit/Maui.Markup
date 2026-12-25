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

// .NET MAUI ignores Position when it's set before the layout has a parent
[assembly: MarkupSkip(typeof(FlexLayout), nameof(FlexLayout.Position))]

// .NET MAUI creates the layout itself when IndicatorTemplate is set
[assembly: MarkupSkip(typeof(IndicatorView), nameof(IndicatorView.IndicatorLayout))]

// Obsolete in .NET MAUI. Strings, because nameof() of an obsolete property fails the build
[assembly: MarkupSkip(typeof(Layout), "IgnoreSafeArea")]
[assembly: MarkupSkip(typeof(ScrollView), "LayoutAreaOverride")]

[assembly: GenerateMarkupExtensions(typeof(Layout))]
[assembly: GenerateMarkupExtensions(typeof(StackBase))]
[assembly: GenerateMarkupExtensions(typeof(StackLayout))]
[assembly: GenerateMarkupExtensions(typeof(FlexLayout))]
[assembly: GenerateMarkupExtensions(typeof(Grid))]
[assembly: GenerateMarkupExtensions(typeof(ScrollView))]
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