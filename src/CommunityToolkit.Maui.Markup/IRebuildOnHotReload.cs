namespace CommunityToolkit.Maui.Markup;

/// <summary>Implemented by a page or view that creates its UI in <see cref="Build"/>, so that Markup can create it again after each .NET Hot Reload</summary>
/// <remarks>
/// After each edit, Markup calls <see cref="Build"/> on the main thread for every page and view in an open window, whichever class was edited.
/// A page or view that was closed during an edit is rebuilt when it opens again. If it was closed before the first edit, it is rebuilt at the next edit while it is open.
/// Only create and assign UI in <see cref="Build"/>. Anything else it does happens again each time: an event handler that it adds to a view model then runs twice.
/// A rebuild loses the scroll position and any text that isn't bound.
/// </remarks>
public interface IRebuildOnHotReload
{
	/// <summary>Creates the UI and assigns it, for example to <see cref="ContentPage.Content"/></summary>
	/// <remarks>Call it from the constructor too, so that the first build and every rebuild run the same code</remarks>
	void Build();
}