namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// <see cref="MauiAppBuilder"/> Extensions
/// </summary>
public static class AppBuilderExtensions
{
	/// <summary>
	/// Adds the .NET MAUI Community Toolkit Markup Library to the app
	/// </summary>
	/// <remarks>Markup has nothing to set up at the moment, so its methods and <see cref="IRebuildOnHotReload"/> also work without this call. Call it anyway, so that a later version can set itself up here.</remarks>
	/// <param name="builder">The <see cref="MauiAppBuilder"/> of the app</param>
	/// <returns>The same <see cref="MauiAppBuilder"/></returns>
	public static MauiAppBuilder UseMauiCommunityToolkitMarkup(this MauiAppBuilder builder) => builder;
}