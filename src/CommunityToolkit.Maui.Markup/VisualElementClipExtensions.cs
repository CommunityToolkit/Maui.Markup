using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods that clip a <see cref="VisualElement"/> to a shape that follows its size.</summary>
public static class VisualElementClipExtensions
{
	/// <summary>Clips the element to an ellipse that always fills it, also after the element changes size. An element as wide as it is high becomes a circle.</summary>
	/// <remarks>To change or remove the clip, set <see cref="VisualElement.Clip"/>. The element's own background color can keep its square corners. For a round background, put the element in a <see cref="Border"/> with <see cref="BorderExtensions.RoundRectangle{TBorder}(TBorder, CornerRadius)"/>, and set the background there.</remarks>
	/// <typeparam name="TVisualElement">The type of the <paramref name="element"/>.</typeparam>
	/// <param name="element">The element to clip.</param>
	/// <returns>The same <paramref name="element"/>, so calls chain.</returns>
	public static TVisualElement ClipToEllipse<TVisualElement>(this TVisualElement element) where TVisualElement : VisualElement
	{
		element.Clip = new FullSizeGeometry(element, static (path, width, height) => path.AppendEllipse(0, 0, width, height));
		return element;
	}

	/// <summary>Clips the element to a rectangle with rounded corners that always fills it, also after the element changes size.</summary>
	/// <remarks><inheritdoc cref="ClipToEllipse{TVisualElement}(TVisualElement)" path="/remarks/node()"/></remarks>
	/// <typeparam name="TVisualElement">The type of the <paramref name="element"/>.</typeparam>
	/// <param name="element">The element to clip.</param>
	/// <param name="cornerRadius">One radius for all corners, such as <c>12</c>, or a <see cref="CornerRadius"/>. To give each corner its own radius, use <see cref="ClipToRoundRectangle{TVisualElement}(TVisualElement, double, double, double, double)"/>. A radius larger than half of the element's width or height is drawn as that half.</param>
	/// <returns>The same <paramref name="element"/>, so calls chain.</returns>
	public static TVisualElement ClipToRoundRectangle<TVisualElement>(this TVisualElement element, CornerRadius cornerRadius) where TVisualElement : VisualElement
	{
		element.Clip = new FullSizeGeometry(element, (path, width, height) => path.AppendRoundedRectangle(
			0, 0, width, height, (float)cornerRadius.TopLeft, (float)cornerRadius.TopRight, (float)cornerRadius.BottomLeft, (float)cornerRadius.BottomRight));
		return element;
	}

	/// <summary>Clips the element to a rectangle with a radius for each corner that always fills it, also after the element changes size.</summary>
	/// <remarks>The order is .NET MAUI's: both top corners first, then both bottom corners. A radius larger than half of the element's width or height is drawn as that half. <inheritdoc cref="ClipToEllipse{TVisualElement}(TVisualElement)" path="/remarks/node()"/></remarks>
	/// <typeparam name="TVisualElement">The type of the <paramref name="element"/>.</typeparam>
	/// <param name="element">The element to clip.</param>
	/// <param name="topLeft">The radius of the top left corner.</param>
	/// <param name="topRight">The radius of the top right corner.</param>
	/// <param name="bottomLeft">The radius of the bottom left corner.</param>
	/// <param name="bottomRight">The radius of the bottom right corner.</param>
	/// <returns>The same <paramref name="element"/>, so calls chain.</returns>
	public static TVisualElement ClipToRoundRectangle<TVisualElement>(this TVisualElement element, double topLeft, double topRight, double bottomLeft, double bottomRight) where TVisualElement : VisualElement =>
		element.ClipToRoundRectangle(new CornerRadius(topLeft, topRight, bottomLeft, bottomRight));

	// .NET MAUI asks the geometry for its path again each time the element's size changes, so nothing has to listen to SizeChanged
	sealed class FullSizeGeometry(VisualElement element, Action<PathF, float, float> appendShape) : Geometry, IShape
	{
		// The native view keeps the geometry, so a strong reference could keep the element's page alive on iOS
		readonly WeakReference<VisualElement> elementReference = new(element);

		public override void AppendPath(PathF path)
		{
			if (elementReference.TryGetTarget(out var element))
			{
				AppendShape(path, element.Width, element.Height);
			}
		}

		PathF IShape.PathForBounds(Rect bounds)
		{
			var path = new PathF();
			AppendPath(path);

			// iOS never gives the TitleView of a NavigationPage a Width and Height. The bounds are only the second choice, because on iOS they include the element's Scale and Rotation
			if (path.OperationCount is 0)
			{
				AppendShape(path, bounds.Width, bounds.Height);
			}

			return path;
		}

		void AppendShape(PathF path, double width, double height)
		{
			if (width > 0 && height > 0)
			{
				appendShape(path, (float)width, (float)height);
			}
		}
	}
}