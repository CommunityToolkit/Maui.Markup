namespace CommunityToolkit.Maui.Markup;

/// <summary>Markup methods for <see cref="ToolTipProperties"/>.</summary>
public static partial class ToolTipPropertiesExtensions
{
	/// <summary>Sets <see cref="ToolTipProperties.TextProperty"/>: the text that describes this element in a small popup.</summary>
	/// <remarks>
	/// Android shows it on a long press. Windows and Mac Catalyst show it when the pointer rests on the element.
	/// An iOS app shows it only when it runs on a Mac with Apple silicon. iOS and Mac Catalyst need version 15 or later.
	/// </remarks>
	/// <typeparam name="TVisualElement">The type of the <paramref name="visualElement"/>.</typeparam>
	/// <param name="visualElement">The <see cref="VisualElement"/> to change.</param>
	/// <param name="text">The text of the tooltip. <see langword="null"/> removes it.</param>
	/// <returns>The same <paramref name="visualElement"/>, so calls chain.</returns>
	public static TVisualElement ToolTipText<TVisualElement>(this TVisualElement visualElement, string? text) where TVisualElement : VisualElement
	{
		// ToolTipProperties.SetText takes an object, but the property holds only a string
		visualElement.SetValue(ToolTipProperties.TextProperty, text);
		return visualElement;
	}
}