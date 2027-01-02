namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Runs an app's own code after each .NET Hot Reload
/// </summary>
/// <remarks>
/// Register it in <c>MauiProgram.cs</c>: <c>builder.Services.AddSingleton&lt;ICommunityToolkitHotReloadHandler, HotReloadHandler&gt;()</c>.
/// To show edited UI, put <see cref="RebuildOnHotReloadAttribute"/> on the page or view instead.
/// </remarks>
public interface ICommunityToolkitHotReloadHandler
{
	/// <summary>
	/// Runs on the main thread after each .NET Hot Reload, once Markup has rebuilt the pages and views that have <see cref="RebuildOnHotReloadAttribute"/>
	/// </summary>
	/// <remarks>Don't block here on work that you dispatch to the main thread: the app would freeze.</remarks>
	/// <param name="types">The types whose code changed, or an empty list when .NET doesn't name them</param>
	void OnHotReload(IReadOnlyList<Type> types);
}