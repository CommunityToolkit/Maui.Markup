namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="FlyoutPage"/>.</summary>
public static partial class FlyoutPageExtensions
{
	/// <summary>Sets <see cref="FlyoutPage.Flyout"/>: the page that shows the menu.</summary>
	/// <typeparam name="TFlyoutPage">The type of the <paramref name="flyoutPage"/>.</typeparam>
	/// <param name="flyoutPage">The <see cref="FlyoutPage"/> to change.</param>
	/// <param name="flyout">The menu page. It needs a <see cref="Page.Title"/>.</param>
	/// <returns>The same <paramref name="flyoutPage"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="flyout"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException"><paramref name="flyout"/> has no <see cref="Page.Title"/>, or already has a parent.</exception>
	/// <remarks>Set both <see cref="FlyoutPage.Flyout"/> and <see cref="FlyoutPage.Detail"/> before the page is shown. Otherwise .NET MAUI throws <see cref="InvalidOperationException"/>.</remarks>
	public static TFlyoutPage Flyout<TFlyoutPage>(this TFlyoutPage flyoutPage, Page flyout) where TFlyoutPage : FlyoutPage
	{
		// .NET MAUI throws NullReferenceException when the first value is null
		ArgumentNullException.ThrowIfNull(flyout);
		flyoutPage.Flyout = flyout;
		return flyoutPage;
	}

	/// <summary>Sets <see cref="FlyoutPage.Detail"/>: the page that shows what the menu selects.</summary>
	/// <typeparam name="TFlyoutPage">The type of the <paramref name="flyoutPage"/>.</typeparam>
	/// <param name="flyoutPage">The <see cref="FlyoutPage"/> to change.</param>
	/// <param name="detail">The page to show.</param>
	/// <returns>The same <paramref name="flyoutPage"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="detail"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException"><paramref name="detail"/> already has a parent.</exception>
	/// <remarks>Set both <see cref="FlyoutPage.Flyout"/> and <see cref="FlyoutPage.Detail"/> before the page is shown. Otherwise .NET MAUI throws <see cref="InvalidOperationException"/>.</remarks>
	public static TFlyoutPage Detail<TFlyoutPage>(this TFlyoutPage flyoutPage, Page detail) where TFlyoutPage : FlyoutPage
	{
		// .NET MAUI silently ignores a first value that is null
		ArgumentNullException.ThrowIfNull(detail);
		flyoutPage.Detail = detail;
		return flyoutPage;
	}
}