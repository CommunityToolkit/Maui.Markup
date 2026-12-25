using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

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

// .NET MAUI ignores Position when it's set before the layout has a parent
[assembly: MarkupSkip(typeof(FlexLayout), nameof(FlexLayout.Position))]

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
[assembly: GenerateMarkupExtensions(typeof(ScrollView))]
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