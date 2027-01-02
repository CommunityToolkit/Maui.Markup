using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates the UI of a page or view again after each .NET Hot Reload, so that an edit of your C# UI shows while the app runs</summary>
/// <remarks>
/// <para><b>Use it</b> on a page or view that has <c>Content</c>. Make the class <c>partial</c>, and set <c>Content</c>, with <c>Content = grid</c> or <c>this.Content(grid)</c>, in the constructor or in one <c>void</c> method without parameters that doesn't await. A page that derives from this one needs the attribute too. Add it before you start the app.</para>
/// <para><b>What runs again:</b> Markup sets <c>Content</c> again, with everything in the constructor that the UI needs. The rest of the constructor, such as <c>Title</c>, <c>ToolbarItems</c> and <c>BindingContext</c>, runs only once. A method that sets <c>Content</c> runs again as a whole. When your edited UI code throws an exception, the page or view keeps its UI from before the edit, and the exception is in the output.</para>
/// <para><b>What stays:</b> bound data, and what the other code of the class gave a view in a field or property. Children stay only in a layout that the UI code leaves empty. When you change the code that gives a view its first value, the page shows your new value.</para>
/// <para><b>What starts over:</b> the scroll position, text that isn't bound, the <c>Content</c> of a <c>ScrollView</c>, attached properties other than those of <c>Grid</c>, <c>AbsoluteLayout</c>, <c>FlexLayout</c> and <c>BindableLayout</c>, and what code outside the class sets directly on a view. Bindings and event handlers that other code adds to a view are lost, so add them where you create the view.</para>
/// <para><b><c>OnAppearing</c>:</b> when it uses one of the views of a page that is on screen, Markup runs <c>OnDisappearing</c> before and <c>OnAppearing</c> after, unless repeating them does harm. Turn both off with <c>[RebuildOnHotReload(false, false)]</c>.</para>
/// <para><b>Release builds</b> ignore the attribute. When Markup can't rebuild a class, the build warning MCTM024 says why.</para>
/// <para>More details: <see href="https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/dotnet-hot-reload">.NET Hot Reload with C# Markup</see></para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[Conditional("DEBUG")]
public sealed class RebuildOnHotReloadAttribute : Attribute
{
	/// <summary>Creates the UI of the page or view again after each .NET Hot Reload</summary>
	/// <remarks>
	/// <para>Both parameters only matter for a page that is on screen and whose <c>OnAppearing</c> uses one of its views. Every other page or view only gets its UI again.</para>
	/// <para><c>OnDisappearing</c> usually stops what <c>OnAppearing</c> starts, so turn off both unless each works without the other. With only <paramref name="shouldRunOnAppearing"/> off, what <c>OnDisappearing</c> stops stays stopped until the page opens again. With only <paramref name="shouldRunOnDisappearing"/> off, <c>OnAppearing</c> starts everything once more after each edit.</para>
	/// </remarks>
	/// <param name="shouldRunOnDisappearing">Whether <c>OnDisappearing</c> runs before the page gets its UI again. Turn it off when it does something that you don't want after each edit, such as signing out or closing a connection</param>
	/// <param name="shouldRunOnAppearing">Whether <c>OnAppearing</c> runs after the page got its UI again. Turn it off when it does something that you don't want after each edit, such as loading data from a server or opening another page. The new views then keep the values that it set, but the children that it added are missing until the page opens again</param>
	public RebuildOnHotReloadAttribute(bool shouldRunOnDisappearing = true, bool shouldRunOnAppearing = true)
	{
		ShouldRunOnDisappearing = shouldRunOnDisappearing;
		ShouldRunOnAppearing = shouldRunOnAppearing;
	}

	/// <summary>Whether <c>OnDisappearing</c> runs before a page that is on screen gets its UI again, when its <c>OnAppearing</c> uses one of its views</summary>
	public bool ShouldRunOnDisappearing { get; }

	/// <summary>Whether <c>OnAppearing</c> runs after a page that is on screen got its UI again, when it uses one of the page's views</summary>
	public bool ShouldRunOnAppearing { get; }
}