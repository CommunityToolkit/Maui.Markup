namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for the attached property of <see cref="FlyoutBase"/>.</summary>
public static partial class FlyoutBaseExtensions
{
	/// <summary>Sets the attached property <see cref="FlyoutBase.ContextFlyoutProperty"/>: the menu that opens when the user right-clicks the element, or <see langword="null"/> for none.</summary>
	/// <remarks>It works on Windows and Mac Catalyst. A second call replaces the menu.</remarks>
	/// <typeparam name="TVisualElement">The type of the <paramref name="element"/>.</typeparam>
	/// <param name="element">The element that the menu belongs to.</param>
	/// <param name="contextFlyout">The menu: <c>new MenuFlyout().Items(...)</c>. <see langword="null"/> removes it.</param>
	/// <returns>The same <paramref name="element"/>, so calls chain.</returns>
	public static TVisualElement ContextFlyout<TVisualElement>(this TVisualElement element, FlyoutBase? contextFlyout)
		where TVisualElement : VisualElement
	{
		element.SetValue(FlyoutBase.ContextFlyoutProperty, contextFlyout);
		return element;
	}
}