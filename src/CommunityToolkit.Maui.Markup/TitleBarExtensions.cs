namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="TitleBar"/>.</summary>
public static partial class TitleBarExtensions
{
	// .NET MAUI declares Icon, Title, Subtitle and ForegroundColor as never null, although null hides them, so the generator would not accept it

	/// <summary>Sets <see cref="TitleBar.Icon"/>: the icon in the title bar, or <see langword="null"/> for none. It is shown at 16 by 16 units.</summary>
	/// <typeparam name="TTitleBar">The type of the <paramref name="titleBar"/>.</typeparam>
	/// <param name="titleBar">The <see cref="TitleBar"/> to change.</param>
	/// <param name="icon">The value for <see cref="TitleBar.Icon"/>. A string works too: <c>.Icon("app.png")</c>.</param>
	/// <returns>The same <paramref name="titleBar"/>, so calls chain.</returns>
	public static TTitleBar Icon<TTitleBar>(this TTitleBar titleBar, ImageSource? icon)
		where TTitleBar : TitleBar
	{
		titleBar.SetValue(TitleBar.IconProperty, icon);
		return titleBar;
	}

	/// <summary>Sets <see cref="TitleBar.Title"/>: the title in the title bar, or <see langword="null"/> to hide it.</summary>
	/// <typeparam name="TTitleBar">The type of the <paramref name="titleBar"/>.</typeparam>
	/// <param name="titleBar">The <see cref="TitleBar"/> to change.</param>
	/// <param name="title">The value for <see cref="TitleBar.Title"/>.</param>
	/// <returns>The same <paramref name="titleBar"/>, so calls chain.</returns>
	public static TTitleBar Title<TTitleBar>(this TTitleBar titleBar, string? title)
		where TTitleBar : TitleBar
	{
		titleBar.SetValue(TitleBar.TitleProperty, title);
		return titleBar;
	}

	/// <summary>Sets <see cref="TitleBar.Subtitle"/>: the text after the title in the title bar, or <see langword="null"/> to hide it.</summary>
	/// <typeparam name="TTitleBar">The type of the <paramref name="titleBar"/>.</typeparam>
	/// <param name="titleBar">The <see cref="TitleBar"/> to change.</param>
	/// <param name="subtitle">The value for <see cref="TitleBar.Subtitle"/>.</param>
	/// <returns>The same <paramref name="titleBar"/>, so calls chain.</returns>
	public static TTitleBar Subtitle<TTitleBar>(this TTitleBar titleBar, string? subtitle)
		where TTitleBar : TitleBar
	{
		titleBar.SetValue(TitleBar.SubtitleProperty, subtitle);
		return titleBar;
	}

	/// <summary>Sets <see cref="TitleBar.ForegroundColor"/>: the color of the title and the subtitle, or <see langword="null"/> for the default text color.</summary>
	/// <typeparam name="TTitleBar">The type of the <paramref name="titleBar"/>.</typeparam>
	/// <param name="titleBar">The <see cref="TitleBar"/> to change.</param>
	/// <param name="foregroundColor">The value for <see cref="TitleBar.ForegroundColor"/>.</param>
	/// <returns>The same <paramref name="titleBar"/>, so calls chain.</returns>
	public static TTitleBar ForegroundColor<TTitleBar>(this TTitleBar titleBar, Color? foregroundColor)
		where TTitleBar : TitleBar
	{
		titleBar.SetValue(TitleBar.ForegroundColorProperty, foregroundColor);
		return titleBar;
	}

	/// <summary>Adds elements of the title bar that handle clicks themselves instead of dragging the window, to the end of <see cref="TitleBar.PassthroughElements"/>, and skips every <see langword="null"/>.</summary>
	/// <remarks>
	/// Only Windows needs and reads it. <see cref="TitleBar.LeadingContent"/>, <see cref="TitleBar.Content"/> and <see cref="TitleBar.TrailingContent"/> are already included, so it is for views in your own <see cref="TemplatedView.ControlTemplate"/>.
	/// Call it before the title bar is shown: an element that is added later isn't noticed until another property of the title bar changes.
	/// </remarks>
	/// <typeparam name="TTitleBar">The type of the <paramref name="titleBar"/>.</typeparam>
	/// <param name="titleBar">The <see cref="TitleBar"/> that receives the elements.</param>
	/// <param name="passthroughElements">The elements that handle clicks themselves. A <see langword="null"/> entry is ignored.</param>
	/// <returns>The same <paramref name="titleBar"/>, so calls chain.</returns>
	public static TTitleBar PassthroughElements<TTitleBar>(this TTitleBar titleBar, params ReadOnlySpan<IView?> passthroughElements)
		where TTitleBar : TitleBar
	{
		foreach (var passthroughElement in passthroughElements)
		{
			if (passthroughElement is not null)
			{
				titleBar.PassthroughElements.Add(passthroughElement);
			}
		}

		return titleBar;
	}
}