namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// <see cref="MauiAppBuilder"/> Extensions
/// </summary>
public static class AppBuilderExtensions
{
	/// <summary>
	/// Adds the .NET MAUI Community Toolkit Markup Library to the app
	/// </summary>
	/// <remarks>Call it in <c>MauiProgram.cs</c>. It returns the builder unchanged: Markup's methods and <see cref="IRebuildOnHotReload"/> need no other setup.</remarks>
	/// <param name="builder">The <see cref="MauiAppBuilder"/> of the app</param>
	/// <returns>The same <see cref="MauiAppBuilder"/></returns>
	public static MauiAppBuilder UseMauiCommunityToolkitMarkup(this MauiAppBuilder builder) => builder;
}