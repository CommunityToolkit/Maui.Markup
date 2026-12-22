namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension methods that apply to all implementations inheriting from a <see cref="VisualElement"/>.
/// These methods provide helpful ways of fluently setting properties.
/// </summary>
public static partial class VisualElementExtensions
{
	/// <summary>
	/// Sets the <see cref="VisualElement"/>s AutomationId property for the supplied <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of visual element being updated.</typeparam>
	/// <param name="element">This element to apply the <paramref name="automationId"/> to.</param>
	/// <param name="automationId">The value that the automation framework can use to find and interact with.</param>
	/// <returns>
	/// The supplied <paramref name="element"/> with the AutomationId property set
	/// to the supplied <paramref name="automationId"/>.
	/// </returns>
	public static TVisualElement AutomationId<TVisualElement>(
		this TVisualElement element,
		string automationId)
		where TVisualElement : VisualElement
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

	/// <summary>
	/// Sets the supplied <paramref name="style"/> on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="style"/> to.</param>
	/// <param name="style">The <see cref="Markup.Style{T}"/> to apply.</param>
	/// <returns>The supplied <paramref name="element"/> with the supplied <paramref name="style"/> applied.</returns>
	public static TVisualElement Style<TVisualElement>(this TVisualElement element, Style<TVisualElement> style) where TVisualElement : VisualElement
		=> element.Style(style.MauiStyle);

	/// <summary>
	/// Sets the supplied <paramref name="style"/> on this <paramref name="element"/>.
	/// </summary>
	/// <typeparam name="TVisualElement">The type of element.</typeparam>
	/// <param name="element">This element to apply the <paramref name="style"/> to.</param>
	/// <param name="style">The <see cref="Microsoft.Maui.Controls.Style"/> to apply.</param>
	/// <returns>The supplied <paramref name="element"/> with the supplied <paramref name="style"/> applied.</returns>
	public static TVisualElement Style<TVisualElement>(this TVisualElement element, Style style) where TVisualElement : VisualElement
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