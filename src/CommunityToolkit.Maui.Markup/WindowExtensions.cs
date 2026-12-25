namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Window"/>.</summary>
public static partial class WindowExtensions
{
	// A window without a page throws, so the parameter isn't nullable as .NET MAUI's property is
	/// <summary>Sets <see cref="Window.Page"/>: the page that the window shows. A window needs a page: opening it without one, or setting <see langword="null"/> while it is open, throws an exception.</summary>
	/// <typeparam name="TWindow">The type of the <paramref name="window"/>.</typeparam>
	/// <param name="window">The <see cref="Window"/> to change.</param>
	/// <param name="page">The value for <see cref="Window.Page"/>.</param>
	/// <returns>The same <paramref name="window"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="page"/> is null.</exception>
	public static TWindow Page<TWindow>(this TWindow window, Page page)
		where TWindow : Window
	{
		ArgumentNullException.ThrowIfNull(page);

		window.Page = page;
		return window;
	}

	/// <summary>Sets <see cref="Window.Width"/> and <see cref="Window.Height"/>: the size of the window, title bar included, in device-independent units.</summary>
	/// <remarks>
	/// It works on Windows and Mac Catalyst; on Android and iOS the system decides the size.
	/// On Mac Catalyst, set it when the window is created, because .NET MAUI loses a size that is set earlier, for example in <c>CreateWindow</c>:
	/// <c>window.OnCreated(static (window, _) => window.Size(1100, 720))</c>. This works on Windows too.
	/// </remarks>
	/// <typeparam name="TWindow">The type of the <paramref name="window"/>.</typeparam>
	/// <param name="window">The <see cref="Window"/> to change.</param>
	/// <param name="width">The value for <see cref="Window.Width"/>.</param>
	/// <param name="height">The value for <see cref="Window.Height"/>.</param>
	/// <returns>The same <paramref name="window"/>, so calls chain.</returns>
	public static TWindow Size<TWindow>(this TWindow window, double width, double height)
		where TWindow : Window
		=> window.Width(width).Height(height);

	/// <summary>Sets <see cref="Window.MinimumWidth"/> and <see cref="Window.MinimumHeight"/>: the smallest size the user can give the window, in device-independent units.</summary>
	/// <remarks>
	/// It works on Windows and Mac Catalyst. A window that is smaller than the minimum grows to it.
	/// A Mac Catalyst app that uses the iPad interface is drawn at 77%, and so are its limits: a minimum of 1000 is 770 on the screen.
	/// </remarks>
	/// <typeparam name="TWindow">The type of the <paramref name="window"/>.</typeparam>
	/// <param name="window">The <see cref="Window"/> to change.</param>
	/// <param name="minimumWidth">The value for <see cref="Window.MinimumWidth"/>.</param>
	/// <param name="minimumHeight">The value for <see cref="Window.MinimumHeight"/>.</param>
	/// <returns>The same <paramref name="window"/>, so calls chain.</returns>
	public static TWindow MinSize<TWindow>(this TWindow window, double minimumWidth, double minimumHeight)
		where TWindow : Window
		=> window.MinWidth(minimumWidth).MinHeight(minimumHeight);

	/// <summary>Sets <see cref="Window.MaximumWidth"/> and <see cref="Window.MaximumHeight"/>: the largest size the user can give the window, in device-independent units.</summary>
	/// <remarks>
	/// It works on Windows and Mac Catalyst. A window that is larger than the maximum shrinks to it.
	/// A Mac Catalyst app that uses the iPad interface is drawn at 77%, and so are its limits: a maximum of 1000 is 770 on the screen.
	/// </remarks>
	/// <typeparam name="TWindow">The type of the <paramref name="window"/>.</typeparam>
	/// <param name="window">The <see cref="Window"/> to change.</param>
	/// <param name="maximumWidth">The value for <see cref="Window.MaximumWidth"/>.</param>
	/// <param name="maximumHeight">The value for <see cref="Window.MaximumHeight"/>.</param>
	/// <returns>The same <paramref name="window"/>, so calls chain.</returns>
	public static TWindow MaxSize<TWindow>(this TWindow window, double maximumWidth, double maximumHeight)
		where TWindow : Window
		=> window.MaxWidth(maximumWidth).MaxHeight(maximumHeight);

	/// <summary>Centers the window on the screen: as soon as the window is created, before the user sees it, or right away when it already is.</summary>
	/// <remarks>
	/// It works on Windows and Mac Catalyst; on Android and iOS the system decides the position.
	/// Set the size first: it centers once, with the size the window has then. To set both on Windows and Mac Catalyst: <c>window.OnCreated(static (window, _) => window.Size(1100, 720).CenterOnScreen())</c>.
	/// It sets <see cref="Window.X"/> and <see cref="Window.Y"/>, and the user can move the window afterwards.
	/// A window that is larger than the screen starts at its top left corner, so that its title bar stays in reach.
	/// The center is that of the whole screen, taskbar, menu bar and Dock included.
	/// With several screens of different sizes or scales, the window can end up off-center or on the main screen.
	/// </remarks>
	/// <typeparam name="TWindow">The type of the <paramref name="window"/>.</typeparam>
	/// <param name="window">The <see cref="Window"/> to center.</param>
	/// <returns>The same <paramref name="window"/>, so calls chain.</returns>
	public static TWindow CenterOnScreen<TWindow>(this TWindow window)
		where TWindow : Window
	{
		if (window.Handler is null)
		{
			window.Created += CenterCreatedWindow;
		}
		else
		{
			MoveToCenter(window);
		}

		return window;

		static void CenterCreatedWindow(object? sender, EventArgs e)
		{
			if (sender is Window createdWindow)
			{
				createdWindow.Created -= CenterCreatedWindow;
				MoveToCenter(createdWindow);
			}
		}

		static void MoveToCenter(Window window)
		{
			var display = DeviceDisplay.Current.MainDisplayInfo;

			// Plain .NET, for example a unit test, has no display: its density is 0
			if (display.Density <= 0)
			{
				return;
			}

			// Windows doesn't correct a negative position: the title bar would be above the screen, out of reach
			window.X = Math.Max(0, (display.Width / display.Density - window.Width) / 2);
			window.Y = Math.Max(0, (display.Height / display.Density - window.Height) / 2);
		}
	}
}