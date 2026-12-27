using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates the UI of a page or view again after each .NET Hot Reload, so that an edit of your C# UI shows while the app runs</summary>
/// <remarks>
/// <para><b>Use it</b> on a page or view that has <c>Content</c>. Make the class <c>partial</c>, and set <c>Content</c> in the constructor or in one <c>void</c> method without parameters. A page that derives from this one needs the attribute too.</para>
/// <para><b>What runs again:</b> Markup sets <c>Content</c> again, with everything in the constructor that the UI needs, such as locals, fields with views and the event handlers of those views. When a method sets <c>Content</c>, the whole method runs again.</para>
/// <para><b>What doesn't:</b> the rest of the constructor, such as <c>Title</c>, <c>ToolbarItems</c> and <c>BindingContext</c>. So keep what must happen only once directly in the constructor, not in a method that sets <c>Content</c>: creating the view model, subscribing to events of other objects.</para>
/// <para>Bindings that the constructor adds to the finished UI with another library, such as ReactiveUI's <c>this.Bind(ViewModel, ...)</c>, are not created again. Put them into the method that sets <c>Content</c>.</para>
/// <para><b>What you lose:</b> the scroll position and text that isn't bound. Views that are bound to a view model keep their data.</para>
/// <para><b>Views that stay empty:</b> views that other code fills, until that code runs again. Examples are <c>ApplyQueryAttributes</c>, <c>OnNavigatedTo</c>, a <c>Loaded</c> or <c>SizeChanged</c> handler, the <c>propertyChanged</c> callback of a bindable property, a method that another class calls, and an <c>OnAppearing</c> that fills its views only the first time. When the constructor sets a placeholder and another method sets the real UI, the page shows the placeholder until that method runs again.</para>
/// <para><b>Views that stay as they are:</b> a view that the class doesn't create together with its UI, such as one that a base class creates but doesn't put into its own <c>Content</c>, that a property creates on first use, or that only a click shows. An edit of it shows when the page opens again.</para>
/// <para><b><c>OnAppearing</c>:</b> many pages fill their views there. So for a page that is on screen and whose <c>OnAppearing</c> uses one of its views, Markup runs <c>OnDisappearing</c>, creates the UI again, and runs <c>OnAppearing</c>. Both methods have to work again, as they do when the user leaves the page and comes back. For example, when <c>OnDisappearing</c> cancels a <c>CancellationTokenSource</c>, create a new one in <c>OnAppearing</c>, or turn both off with <c>[RebuildOnHotReload(false, false)]</c>.</para>
/// <para><b>While the app runs:</b> .NET Hot Reload can't add the attribute to a class that is already running, so add it before you start the app. A page that was closed during an edit is rebuilt when it opens again. A new field for something that the constructor gets or creates once, such as the view model, is empty on a page that is already open. Until you open that page again, it keeps its old UI, or a click that uses the field fails. New fields for views, numbers and text work at once.</para>
/// <para><b>Release builds</b> ignore the attribute: they add neither it nor any generated code to the class. When Markup can't rebuild a class, the build warning MCTM024 says why.</para>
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
	/// <param name="shouldRunOnAppearing">Whether <c>OnAppearing</c> runs after the page got its UI again. Turn it off when it does something that you don't want after each edit, such as loading data from a server or opening another page. The views that it fills are then empty until the page opens again</param>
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