namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="BaseShellItem"/>.</summary>
public static partial class BaseShellItemExtensions
{
	/// <summary>Sets <see cref="BaseShellItem.Route"/>: the name that <see cref="Shell.GoToAsync(ShellNavigationState)"/> uses to open this item.</summary>
	/// <remarks>
	/// .NET MAUI reads the route from the Shell item: set it on the <see cref="ShellContent"/>, <see cref="Tab"/>, <see cref="FlyoutItem"/> or <see cref="TabBar"/>. <see cref="Shell"/> doesn't use the route of the page inside.
	/// A page that you push yourself is named with <c>Routing.SetRoute(page, "name")</c>. A page that isn't in the <see cref="Shell"/> and that <c>GoToAsync</c> opens gets its route from <c>RegisterRoute</c>.
	/// </remarks>
	/// <typeparam name="TBaseShellItem">The type of the <paramref name="baseShellItem"/>.</typeparam>
	/// <param name="baseShellItem">The Shell item to change.</param>
	/// <param name="route">The name, without a <c>/</c>. Upper and lower case differ. Items with the same parent need different names.</param>
	/// <returns>The same <paramref name="baseShellItem"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="route"/> is <see langword="null"/>.</exception>
	public static TBaseShellItem Route<TBaseShellItem>(this TBaseShellItem baseShellItem, string route) where TBaseShellItem : BaseShellItem
	{
		// .NET MAUI accepts null and throws NullReferenceException later, when the item is added
		ArgumentNullException.ThrowIfNull(route);
		baseShellItem.Route = route;
		return baseShellItem;
	}
}