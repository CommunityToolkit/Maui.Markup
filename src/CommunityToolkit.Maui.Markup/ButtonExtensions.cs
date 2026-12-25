namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Button"/>.</summary>
public static partial class ButtonExtensions
{
	/// <summary>Sets <see cref="Button.ContentLayout"/> from the position of the button's image and the space between the image and the text.</summary>
	/// <remarks>With <c>using static Microsoft.Maui.Controls.Button.ButtonContentLayout;</c> the position is just <c>ImagePosition.Left</c>.</remarks>
	/// <typeparam name="TButton">The type of the <paramref name="button"/>.</typeparam>
	/// <param name="button">The button to change.</param>
	/// <param name="position">The side of the text on which the image sits.</param>
	/// <param name="spacing">The space between the image and the text, in device-independent units. The default, 10, is also .NET MAUI's default.</param>
	/// <returns>The same <paramref name="button"/>, so calls chain.</returns>
	/// <seealso cref="ContentLayout{TButton}(TButton, Button.ButtonContentLayout)"/>
	public static TButton ContentLayout<TButton>(this TButton button, Button.ButtonContentLayout.ImagePosition position, double spacing = 10)
		where TButton : Button
	{
		return button.ContentLayout(new Button.ButtonContentLayout(position, spacing));
	}

	/// <summary>Sets <see cref="Button.ContentLayout"/>: where the button's image sits next to its text, and the space between them.</summary>
	/// <typeparam name="TButton">The type of the <paramref name="button"/>.</typeparam>
	/// <param name="button">The button to change.</param>
	/// <param name="contentLayout">The position of the image and the space between the image and the text.</param>
	/// <returns>The same <paramref name="button"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="contentLayout"/> is null.</exception>
	/// <seealso cref="ContentLayout{TButton}(TButton, Button.ButtonContentLayout.ImagePosition, double)"/>
	public static TButton ContentLayout<TButton>(this TButton button, Button.ButtonContentLayout contentLayout)
		where TButton : Button
	{
		// Not generated, because the generated method would accept null, and .NET MAUI crashes when it reads the Spacing of a null ContentLayout
		ArgumentNullException.ThrowIfNull(contentLayout);

		button.ContentLayout = contentLayout;
		return button;
	}
}