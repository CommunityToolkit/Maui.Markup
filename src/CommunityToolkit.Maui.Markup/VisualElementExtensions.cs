namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension methods that apply to all implementations inheriting from a <see cref="VisualElement"/>.
/// These methods provide helpful ways of fluently setting properties.
/// </summary>
public static partial class VisualElementExtensions
{
	/// <summary>
	/// Sets the <see cref="Element"/>s AutomationId property for the supplied <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TElement">The type of element being updated.</typeparam>
	/// <param name="element">This element to apply the <paramref name="automationId"/> to.</param>
	/// <param name="automationId">The value that the automation framework can use to find and interact with. <see langword="null"/> on a new element leaves the id unset.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with the AutomationId property set
	/// to the supplied <paramref name="automationId"/>.
	/// </returns>
	/// <exception cref="InvalidOperationException">The <paramref name="element"/> already has an AutomationId: .NET MAUI lets it be set only once.</exception>
	/// <remarks>On Android, .NET MAUI also makes the AutomationId of a <see cref="ToolbarItem"/> its content description, which a screen reader reads instead of the text. So give a toolbar item an id that reads well.</remarks>
	public static TElement AutomationId<TElement>(
		this TElement element,
		string? automationId)
		where TElement : Element
	{
		element.AutomationId = automationId;
		return element;
	}

	/// <summary>
	/// Sets the <see cref="VisualElement.WidthRequest"/> property to the supplied <paramref name="widthRequest"/>
	/// and the <see cref="VisualElement.HeightRequest"/> property to the supplied <paramref name="heightRequest"/>
	/// on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="widthRequest"/> and <paramref name="heightRequest"/> to.</param>
	/// <param name="widthRequest">The width to apply to this <paramref name="element"/>.</param>
	/// <param name="heightRequest">The height to apply to this <paramref name="element"/>.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with the <see cref="VisualElement.WidthRequest"/> property set to the supplied
	/// <paramref name="widthRequest"/> and the <see cref="VisualElement.HeightRequest"/> property set to the supplied
	/// <paramref name="heightRequest"/>.
	/// </returns>
	public static TVisualElement Size<TVisualElement>(this TVisualElement element, double widthRequest, double heightRequest) where TVisualElement : VisualElement
		=> element.Width(widthRequest).Height(heightRequest);

	/// <summary>
	/// Sets both the <see cref="VisualElement.WidthRequest"/> and <see cref="VisualElement.HeightRequest"/> to
	/// the same supplied <paramref name="sizeRequest"/> on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="sizeRequest"/> to.</param>
	/// <param name="sizeRequest">The size to apply to both the <see cref="VisualElement.WidthRequest"/> and
	/// <see cref="VisualElement.HeightRequest"/> properties.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with both the <see cref="VisualElement.WidthRequest"/> and
	/// <see cref="VisualElement.HeightRequest"/> set to the same supplied <paramref name="sizeRequest"/>.
	/// </returns>
	public static TVisualElement Size<TVisualElement>(this TVisualElement element, double sizeRequest) where TVisualElement : VisualElement
		=> element.Width(sizeRequest).Height(sizeRequest);

	/// <summary>
	/// Sets the <see cref="VisualElement.MinimumWidthRequest"/> property to the supplied <paramref name="minimumWidthRequest"/>
	/// and the <see cref="VisualElement.MinimumHeightRequest"/> property to the supplied <paramref name="minimumHeightRequest"/>
	/// on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="minimumWidthRequest"/> and <paramref name="minimumHeightRequest"/> to.</param>
	/// <param name="minimumWidthRequest">The minimum width to apply to this <paramref name="element"/>.</param>
	/// <param name="minimumHeightRequest">The minimum height to apply to this <paramref name="element"/>.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with the <see cref="VisualElement.MinimumWidthRequest"/> property set to the supplied
	/// <paramref name="minimumWidthRequest"/> and the <see cref="VisualElement.MinimumHeightRequest"/> property set to the supplied
	/// <paramref name="minimumHeightRequest"/>.
	/// </returns>
	public static TVisualElement MinSize<TVisualElement>(this TVisualElement element, double minimumWidthRequest, double minimumHeightRequest) where TVisualElement : VisualElement
		=> element.MinWidth(minimumWidthRequest).MinHeight(minimumHeightRequest);

	/// <summary>
	/// Sets both the <see cref="VisualElement.MinimumWidthRequest"/> and <see cref="VisualElement.MinimumHeightRequest"/> to
	/// the same supplied <paramref name="minimumSizeRequest"/> on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="minimumSizeRequest"/> to.</param>
	/// <param name="minimumSizeRequest">The minimum size to apply to both the <see cref="VisualElement.MinimumWidthRequest"/> and
	/// <see cref="VisualElement.MinimumHeightRequest"/> properties.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with both the <see cref="VisualElement.MinimumWidthRequest"/> and
	/// <see cref="VisualElement.MinimumHeightRequest"/> set to the same supplied <paramref name="minimumSizeRequest"/>.
	/// </returns>
	public static TVisualElement MinSize<TVisualElement>(this TVisualElement element, double minimumSizeRequest) where TVisualElement : VisualElement
		=> element.MinWidth(minimumSizeRequest).MinHeight(minimumSizeRequest);

	/// <summary>Sets <see cref="VisualElement.MaximumWidthRequest"/> and <see cref="VisualElement.MaximumHeightRequest"/>.</summary>
	/// <typeparam name="TVisualElement">The type of the <paramref name="visualElement"/>.</typeparam>
	/// <param name="visualElement">The <see cref="VisualElement"/> to change.</param>
	/// <param name="maximumWidthRequest">The value for <see cref="VisualElement.MaximumWidthRequest"/>.</param>
	/// <param name="maximumHeightRequest">The value for <see cref="VisualElement.MaximumHeightRequest"/>.</param>
	/// <returns>The same <paramref name="visualElement"/>, so calls chain.</returns>
	public static TVisualElement MaxSize<TVisualElement>(this TVisualElement visualElement, double maximumWidthRequest, double maximumHeightRequest) where TVisualElement : VisualElement
		=> visualElement.MaxWidth(maximumWidthRequest).MaxHeight(maximumHeightRequest);

	/// <summary>Sets <see cref="VisualElement.MaximumWidthRequest"/> and <see cref="VisualElement.MaximumHeightRequest"/> to the same value.</summary>
	/// <typeparam name="TVisualElement">The type of the <paramref name="visualElement"/>.</typeparam>
	/// <param name="visualElement">The <see cref="VisualElement"/> to change.</param>
	/// <param name="maximumSizeRequest">The value for both properties.</param>
	/// <returns>The same <paramref name="visualElement"/>, so calls chain.</returns>
	public static TVisualElement MaxSize<TVisualElement>(this TVisualElement visualElement, double maximumSizeRequest) where TVisualElement : VisualElement
		=> visualElement.MaxWidth(maximumSizeRequest).MaxHeight(maximumSizeRequest);

	/// <summary>Sets <see cref="VisualElement.TranslationX"/> and <see cref="VisualElement.TranslationY"/>.</summary>
	/// <typeparam name="TVisualElement">The type of the <paramref name="visualElement"/>.</typeparam>
	/// <param name="visualElement">The <see cref="VisualElement"/> to change.</param>
	/// <param name="translationX">The value for <see cref="VisualElement.TranslationX"/>.</param>
	/// <param name="translationY">The value for <see cref="VisualElement.TranslationY"/>.</param>
	/// <returns>The same <paramref name="visualElement"/>, so calls chain.</returns>
	public static TVisualElement Translation<TVisualElement>(this TVisualElement visualElement, double translationX, double translationY) where TVisualElement : VisualElement
		=> visualElement.TranslationX(translationX).TranslationY(translationY);

	/// <summary>Sets <see cref="VisualElement.Shadow"/>. <see langword="null"/> removes the shadow.</summary>
	/// <typeparam name="TVisualElement">The type of the <paramref name="visualElement"/>.</typeparam>
	/// <param name="visualElement">The <see cref="VisualElement"/> to change.</param>
	/// <param name="shadow">The value for <see cref="VisualElement.Shadow"/>.</param>
	/// <returns>The same <paramref name="visualElement"/>, so calls chain.</returns>
	public static TVisualElement Shadow<TVisualElement>(this TVisualElement visualElement, Shadow? shadow) where TVisualElement : VisualElement
	{
		// .NET MAUI annotates the property as non-null, although null is its default value
		visualElement.SetValue(VisualElement.ShadowProperty, shadow);
		return visualElement;
	}

	/// <summary>
	/// Sets <see cref="VisualElement.Shadow"/> to a new <see cref="Microsoft.Maui.Controls.Shadow"/> built from the arguments.
	/// A <paramref name="brush"/> or color that is <see langword="null"/> removes the shadow.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of the <paramref name="visualElement"/>.</typeparam>
	/// <param name="visualElement">The <see cref="VisualElement"/> to change.</param>
	/// <param name="brush">The brush, or the color, of the shadow.</param>
	/// <param name="offsetX">How far the shadow is moved to the right.</param>
	/// <param name="offsetY">How far the shadow is moved down.</param>
	/// <param name="radius">How blurred the shadow is.</param>
	/// <param name="opacity">The opacity of the shadow, from 0 to 1.</param>
	/// <returns>The same <paramref name="visualElement"/>, so calls chain.</returns>
	public static TVisualElement Shadow<TVisualElement>(this TVisualElement visualElement, Brush? brush, double offsetX = 0, double offsetY = 0, double radius = 10, double opacity = 1) where TVisualElement : VisualElement
		// .NET MAUI converts a null Color to Brush.Default, and a shadow with that brush crashes the app on Android
		=> visualElement.Shadow(brush is null || ReferenceEquals(brush, Brush.Default) ? null : new global::Microsoft.Maui.Controls.Shadow
		{
			Brush = brush,
			Offset = new Point(offsetX, offsetY),
			Radius = (float)radius,
			Opacity = (float)opacity
		});

	/// <summary>
	/// Sets the supplied <paramref name="style"/> on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="style"/> to.</param>
	/// <param name="style">The <see cref="Markup.Style{T}"/> to apply. <see langword="null"/> removes the style.</param>
	/// <returns>The supplied <paramref name="element"/> with the supplied <paramref name="style"/> applied.</returns>
	public static TVisualElement Style<TVisualElement>(this TVisualElement element, Style<TVisualElement>? style) where TVisualElement : VisualElement
		=> element.Style(style?.MauiStyle);

	/// <summary>
	/// Sets the supplied <paramref name="style"/> on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="style"/> to.</param>
	/// <param name="style">The <see cref="Microsoft.Maui.Controls.Style"/> to apply. <see langword="null"/> removes the style.</param>
	/// <returns>The supplied <paramref name="element"/> with the supplied <paramref name="style"/> applied.</returns>
	public static TVisualElement Style<TVisualElement>(this TVisualElement element, Style? style) where TVisualElement : VisualElement
	{
		element.Style = style;
		return element;
	}

	/// <summary>
	/// Adds the supplied <paramref name="behaviors"/> to the Behaviors collection on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to add the <paramref name="behaviors"/> to.</param>
	/// <param name="behaviors">The <see cref="Behavior"/>s to add.</param>
	/// <returns>The supplied <paramref name="element"/> with the supplied <paramref name="behaviors"/> added.</returns>
	public static TVisualElement Behaviors<TVisualElement>(this TVisualElement element, params ReadOnlySpan<Behavior> behaviors) where TVisualElement : VisualElement
	{
		foreach (var behavior in behaviors)
		{
			element.Behaviors.Add(behavior);
		}
		return element;
	}

	/// <summary>
	/// Adds <paramref name="behaviors"/> to the Behaviors collection of <paramref name="visualElement"/> and, when
	/// <paramref name="inheritBindingContext"/> is <see langword="true"/>, gives each behavior the element's <see cref="BindableObject.BindingContext"/>,
	/// so that the bindings on a behavior read from the same object as the element's, also after it changes.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of the <paramref name="visualElement"/>.</typeparam>
	/// <param name="visualElement">The <see cref="VisualElement"/> to add the behaviors to.</param>
	/// <param name="inheritBindingContext">Whether each behavior gets the element's binding context, unless it has one of its own. Without it, .NET MAUI gives a behavior none.
	/// Use a new behavior for each element: a shared one takes the context of the element that changed last.</param>
	/// <param name="behaviors">The <see cref="Behavior"/>s to add. To add one only sometimes, pass a list: <c>isNumeric ? [new NumericValidationBehavior()] : []</c>.</param>
	/// <returns>The same <paramref name="visualElement"/>, so calls chain.</returns>
	public static TVisualElement Behaviors<TVisualElement>(this TVisualElement visualElement, bool inheritBindingContext, params ReadOnlySpan<Behavior> behaviors) where TVisualElement : VisualElement
	{
		foreach (var behavior in behaviors)
		{
			// Set before it's added, so that OnAttachedTo already sees the context
			if (inheritBindingContext)
			{
				FollowBindingContext(behavior, visualElement);
			}

			visualElement.Behaviors.Add(behavior);
		}

		return visualElement;
	}

	// Not a binding: one with the element as its source would keep the element alive as long as the behavior.
	// Not the BindingContext property: that would replace the behavior's own context, and typed bindings would throw when a page gets its host's context before its own.
	static void FollowBindingContext(Behavior behavior, VisualElement visualElement)
	{
		BindableObject.SetInheritedBindingContext(behavior, visualElement.BindingContext);
		visualElement.BindingContextChanged += (sender, _) => BindableObject.SetInheritedBindingContext(behavior, (sender as BindableObject)?.BindingContext);
	}

	/// <summary>
	/// Sets the <see cref="VisualElement.AnchorX"/> property to the supplied <paramref name="anchorX"/>
	/// and the <see cref="VisualElement.AnchorY"/> property to the supplied <paramref name="anchorY"/>
	/// on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="anchorX"/> and <paramref name="anchorY"/> to.</param>
	/// <param name="anchorX">The X component of the center point for any transform, to apply to this <paramref name="element"/>.</param>
	/// <param name="anchorY">The Y component of the center point for any transform, to apply to this <paramref name="element"/>.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with the <see cref="VisualElement.AnchorX"/> property set to the supplied
	/// <paramref name="anchorX"/> and the <see cref="VisualElement.AnchorY"/> property set to the supplied
	/// <paramref name="anchorY"/>.
	/// </returns>
	public static TVisualElement Anchor<TVisualElement>(this TVisualElement element, double anchorX, double anchorY) where TVisualElement : VisualElement
		=> element.AnchorX(anchorX).AnchorY(anchorY);

	/// <summary>
	/// Sets the <see cref="VisualElement.ScaleX"/> property to the supplied <paramref name="scaleX"/>
	/// and the <see cref="VisualElement.ScaleY"/> property to the supplied <paramref name="scaleY"/>
	/// on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="scaleX"/> and <paramref name="scaleY"/> to.</param>
	/// <param name="scaleX">The scale value to apply in the X direction to this <paramref name="element"/>.</param>
	/// <param name="scaleY">The scale value to apply in the Y direction to this <paramref name="element"/>.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with the <see cref="VisualElement.ScaleX"/> property set to the supplied
	/// <paramref name="scaleX"/> and the <see cref="VisualElement.ScaleY"/> property set to the supplied
	/// <paramref name="scaleY"/>.
	/// </returns>
	public static TVisualElement Scale<TVisualElement>(this TVisualElement element, double scaleX, double scaleY) where TVisualElement : VisualElement
		=> element.ScaleX(scaleX).ScaleY(scaleY);

	/// <summary>
	/// Sets the <see cref="VisualElement.ScaleX"/> and <see cref="VisualElement.ScaleY"/> properties
	/// to the supplied <paramref name="scale"/>
	/// on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="scale"/> to.</param>
	/// <param name="scale">The scale value to apply in the X and Y directions to this <paramref name="element"/>.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with the <see cref="VisualElement.ScaleX"/> property set to the supplied
	/// <paramref name="scale"/> and the <see cref="VisualElement.ScaleY"/> property set to the supplied
	/// <paramref name="scale"/>.
	/// </returns>
	public static TVisualElement Scale<TVisualElement>(this TVisualElement element, double scale) where TVisualElement : VisualElement
		=> element.ScaleX(scale).ScaleY(scale);
}