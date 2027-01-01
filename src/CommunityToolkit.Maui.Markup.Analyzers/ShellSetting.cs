using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Markup methods whose value .NET MAUI reads from the same types, and the platforms that read it from each of them.</summary>
/// <param name="PlaceThatWorks">Where to set it, for the message.</param>
/// <param name="NeedsElement">Whether .NET MAUI casts the object to an Element when the value changes, and so throws for a SearchHandler.</param>
sealed record ShellSetting(ImmutableArray<string> MethodNames, string PlaceThatWorks, bool NeedsElement, params ImmutableArray<(string TypeName, MauiPlatforms Platforms)> Readers)
{
	const MauiPlatforms apple = MauiPlatforms.iOS | MauiPlatforms.MacCatalyst;

	const string anywhere = "the page or its ShellContent, Tab, FlyoutItem, TabBar or Shell";

	// Read in .NET MAUI 11.0.20. The most derived type wins: a Shell is a Page too. A type that isn't here is never read.
	public static ImmutableArray<ShellSetting> All { get; } =
	[
		new(["ShellBackground", "ShellBackgroundColor", "ShellForegroundColor", "ShellTitleColor", "ShellUnselectedColor", "ShellFlyoutBehavior"], anywhere, true, ("Page", MauiPlatforms.All), ("BaseShellItem", MauiPlatforms.All)),
		new(["ShellTitleView", "ShellTabBarIsVisible", "ShellNavBarIsVisible", "ShellNavBarHasShadow", "ShellNavBarVisibilityAnimationEnabled"], anywhere, false, ("Page", MauiPlatforms.All), ("BaseShellItem", MauiPlatforms.All)),
		// The tab bar asks the flyout item, its tab and its content, never the page (Shell.WalkToPage)
		new(["ShellTabBarBackgroundColor", "ShellTabBarForegroundColor", "ShellTabBarTitleColor", "ShellTabBarUnselectedColor", "ShellTabBarDisabledColor", "ShellDisabledColor"], "the ShellContent, Tab, FlyoutItem, TabBar or Shell", true, ("Shell", MauiPlatforms.All), ("BaseShellItem", MauiPlatforms.All)),
		// The flyout asks the Shell and its current item. Where a platform is missing, its ShellHandler reads the Shell's own property.
		new(["ShellFlyoutBackdrop"], "the Shell", true, ("Shell", MauiPlatforms.All), ("ShellItem", apple | MauiPlatforms.Android)),
		new(["ShellFlyoutWidth"], "the Shell", true, ("Shell", MauiPlatforms.All), ("ShellItem", apple)),
		new(["ShellFlyoutHeight"], "the Shell", true, ("Shell", MauiPlatforms.All), ("ShellItem", apple | MauiPlatforms.Windows)),
		// ShellItemHandler.Windows.cs walks from the page up to the Shell, and stops before it
		new(["ShellSearchHandler"], "the page", false, ("Page", MauiPlatforms.All), ("Shell", MauiPlatforms.None), ("BaseShellItem", MauiPlatforms.Windows)),
		new(["ShellBackButtonBehavior"], "the page or the Shell", false, ("Page", MauiPlatforms.All)),
		new(["ShellPresentationMode"], "the page that Shell opens", false, ("Page", MauiPlatforms.All), ("Shell", MauiPlatforms.None)),
		new(["ShellFlyoutItemIsVisible"], "the ShellContent, Tab, FlyoutItem or MenuItem", false, ("BaseShellItem", MauiPlatforms.All), ("MenuItem", MauiPlatforms.All)),
		// A TabBar is never a row of the flyout
		new(["ShellItemTemplate"], "the ShellContent, Tab, FlyoutItem or Shell (for a MenuItem, call ShellMenuItemTemplate)", false, ("Shell", MauiPlatforms.All), ("BaseShellItem", MauiPlatforms.All), ("TabBar", MauiPlatforms.None)),
		new(["ShellMenuItemTemplate"], "the MenuItem, its ShellContent or the Shell (for a FlyoutItem or Tab, call ShellItemTemplate)", false, ("Shell", MauiPlatforms.All), ("ShellContent", MauiPlatforms.All), ("MenuItem", MauiPlatforms.All))
	];

	static readonly ImmutableDictionary<string, ShellSetting> settings = All
		.SelectMany(static setting => setting.MethodNames.Select(name => (Name: name, Setting: setting)))
		.ToImmutableDictionary(static row => row.Name, static row => row.Setting, StringComparer.Ordinal);

	/// <summary>Whether the Shell is the only object that every platform reads the value from.</summary>
	public bool WorksOnlyOnShell => Readers.Where(static reader => reader.Platforms is MauiPlatforms.All).Select(static reader => reader.TypeName).SequenceEqual(["Shell"], StringComparer.Ordinal);

	public static bool TryFind(string methodName, [NotNullWhen(true)] out ShellSetting? setting) => settings.TryGetValue(methodName, out setting);

	/// <summary>Finds the platforms that read the value from an object of this type.</summary>
	public MauiPlatforms FindPlatforms(INamedTypeSymbol receiverType, MarkupSymbols symbols)
	{
		for (var type = receiverType; type is not null; type = type.BaseType)
		{
			if (symbols.IsControlsType(type) && Readers.FirstOrDefault(reader => string.Equals(reader.TypeName, type.Name, StringComparison.Ordinal)) is { TypeName: not null } reader)
			{
				return reader.Platforms;
			}
		}

		// A Page variable can hold a Shell, and an Element variable can hold anything
		return Readers.Where(reader => symbols.DerivesFrom(symbols.FindControlsType(reader.TypeName), receiverType))
			.Aggregate(MauiPlatforms.None, static (all, reader) => all | reader.Platforms);
	}
}