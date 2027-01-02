using System.Reflection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Reads a Shell's settings the way .NET MAUI's handler of each platform reads them.</summary>
static class MauiShellReader
{
	const MauiPlatforms apple = MauiPlatforms.iOS | MauiPlatforms.MacCatalyst;

	/// <summary>The template that a test sets, to find out whether a row of the flyout uses it.</summary>
	public static DataTemplate RowTemplate { get; } = new(static () => new Label());

	// What the platforms ask .NET MAUI's shared code, and which of them ask it. Read in .NET MAUI 11.0.20: Handlers/Shell and Compatibility/Handlers/Shell
	public static IReadOnlyList<(MauiPlatforms Platforms, object? Answer)> ReadAsEachPlatform(Shell shell)
	{
		var page = ((IShellContentController)shell.CurrentItem.CurrentItem.CurrentItem).GetOrCreateContent();
		var flyout = GetAppearance(shell, shell);
		var tabBar = (IShellAppearanceElement?)GetAppearance(shell, shell.CurrentItem);
		var bar = GetAppearance(shell, shell.CurrentItem.CurrentItem);
		var rows = ((IShellController)shell).GenerateFlyoutGrouping().SelectMany(static group => group).ToList();

		return
		[
			(apple | MauiPlatforms.Android, flyout?.FlyoutBackdrop ?? Brush.Default),
			(apple, flyout?.FlyoutWidth ?? -1),
			(apple | MauiPlatforms.Windows, flyout?.FlyoutHeight ?? -1),
			(MauiPlatforms.Windows, shell.FlyoutBackdrop),
			(MauiPlatforms.Android | MauiPlatforms.Windows, shell.FlyoutWidth),
			(MauiPlatforms.Android, shell.FlyoutHeight),
			(MauiPlatforms.All, (tabBar?.EffectiveTabBarBackgroundColor, tabBar?.EffectiveTabBarForegroundColor, tabBar?.EffectiveTabBarTitleColor, tabBar?.EffectiveTabBarUnselectedColor, tabBar?.EffectiveTabBarDisabledColor)),
			(MauiPlatforms.All, (bar?.BackgroundColor, bar?.Background ?? Brush.Default, bar?.ForegroundColor, bar?.TitleColor)),
			(apple | MauiPlatforms.Android, bar?.UnselectedColor),
			(MauiPlatforms.All, ((Microsoft.Maui.IFlyoutView)shell).FlyoutBehavior),
			(MauiPlatforms.All, ((IShellItemController)shell.CurrentItem).ShowTabs),
			(MauiPlatforms.All, Shell.GetNavBarIsVisible(page)),
			(apple | MauiPlatforms.Android, Shell.GetNavBarHasShadow(page)),
			(apple, Shell.GetNavBarVisibilityAnimationEnabled(page)),
			(MauiPlatforms.All, Shell.GetPresentationMode(page)),
			(MauiPlatforms.All, FindEffectiveValue(Shell.TitleViewProperty, includesShell: true) is not null),
			(apple | MauiPlatforms.Android, Shell.GetSearchHandler(page)),
			(MauiPlatforms.Windows, FindEffectiveValue(Shell.SearchHandlerProperty, includesShell: false)),
			(MauiPlatforms.All, typeof(Shell).GetMethod("GetEffectiveBackButtonBehavior", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [page])),
			(MauiPlatforms.All, string.Join(", ", rows.Select(static row => row.GetType().Name))),
			(MauiPlatforms.All, rows.Any(row => ReferenceEquals(((IShellController)shell).GetFlyoutItemDataTemplate(row), RowTemplate)))
		];

		object? FindEffectiveValue(BindableProperty property, bool includesShell)
		{
			Element? element = page;
			while (element is not null && !element.IsSet(property) && element != shell)
			{
				element = element.Parent;
			}

			return element is null || (element == shell && !includesShell) ? null : element.GetValue(property);
		}
	}

	static ShellAppearance? GetAppearance(Shell shell, Element pivot)
	{
		var observer = new AppearanceObserver();
		((IShellController)shell).AddAppearanceObserver(observer, pivot);
		((IShellController)shell).RemoveAppearanceObserver(observer);

		return observer.Appearance;
	}

	sealed class AppearanceObserver : IAppearanceObserver
	{
		public ShellAppearance? Appearance { get; private set; }

		public void OnAppearanceChanged(ShellAppearance appearance) => Appearance = appearance;
	}
}