namespace CommunityToolkit.Maui.Markup;

/// <summary>Implemented by a page or view that creates its UI in <see cref="Build"/>, so that Markup can create it again after each .NET Hot Reload</summary>
/// <remarks>
/// Markup calls <see cref="Build"/> on the main thread, and more than once on the same page or view.
/// Only assign the UI there: an event of a view model or a service that <see cref="Build"/> subscribes to is subscribed again at each call.
/// </remarks>
public interface IRebuildOnHotReload
{
	/// <summary>Creates the UI and assigns it, for example to <see cref="ContentPage.Content"/></summary>
	/// <remarks>Call it from the constructor too, so that the first build and every rebuild run the same code</remarks>
	void Build();
}
