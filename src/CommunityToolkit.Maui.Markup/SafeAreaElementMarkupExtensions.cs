namespace CommunityToolkit.Maui.Markup;

// .NET MAUI has a public SafeAreaElementExtensions, so the usual name would clash
/// <summary>Fluent extension methods for <see cref="ISafeAreaElement"/>, such as layouts, <see cref="ContentPage"/>, <see cref="ContentView"/>, <see cref="Border"/> and <see cref="ScrollView"/>.</summary>
public static partial class SafeAreaElementMarkupExtensions
{
	/// <summary>Sets which safe area regions each of the four edges avoids, from a <see cref="Microsoft.Maui.SafeAreaEdges"/> value.</summary>
	/// <typeparam name="TSafeAreaElement">The <see cref="BindableObject"/> type implementing <see cref="ISafeAreaElement"/>.</typeparam>
	/// <param name="safeAreaElement">The layout, page, content view, border, scroll view or your own <see cref="ISafeAreaElement"/> to change.</param>
	/// <param name="safeAreaEdges">The regions for the left, top, right and bottom edges, for example <see cref="Microsoft.Maui.SafeAreaEdges.None"/>.</param>
	/// <returns>The same <paramref name="safeAreaElement"/>.</returns>
	/// <exception cref="NotSupportedException">Markup doesn't know the <c>SafeAreaEdges</c> property of <paramref name="safeAreaElement"/>.</exception>
	/// <remarks>
	/// <para>Inside a subclass, such as your own <see cref="ContentPage"/>, call it as <c>this.SafeAreaEdges(...)</c>.</para>
	/// <para>For your own <see cref="ISafeAreaElement"/> view that isn't a layout, page, content view, border or scroll view, declare a public <c>SafeAreaEdgesProperty</c> and add <c>[assembly: GenerateMarkupExtensions(typeof(YourView))]</c> to the project that calls this method.</para>
	/// </remarks>
	public static TSafeAreaElement SafeAreaEdges<TSafeAreaElement>(this TSafeAreaElement safeAreaElement, SafeAreaEdges safeAreaEdges)
		where TSafeAreaElement : BindableObject, ISafeAreaElement
	{
		safeAreaElement.SetValue(BindablePropertyHelpers.GetSafeAreaEdgesProperty(safeAreaElement), safeAreaEdges);
		return safeAreaElement;
	}

	/// <summary>Sets the same safe area regions for all four edges: left, top, right and bottom.</summary>
	/// <typeparam name="TSafeAreaElement">The <see cref="BindableObject"/> type implementing <see cref="ISafeAreaElement"/>.</typeparam>
	/// <param name="safeAreaElement">The layout, page, content view, border, scroll view or your own <see cref="ISafeAreaElement"/> to change.</param>
	/// <param name="uniformValue">The regions that every edge avoids.</param>
	/// <returns>The same <paramref name="safeAreaElement"/>.</returns>
	/// <exception cref="NotSupportedException">Markup doesn't know the <c>SafeAreaEdges</c> property of <paramref name="safeAreaElement"/>.</exception>
	/// <remarks>
	/// <para>Inside a subclass, such as your own <see cref="ContentPage"/>, call it as <c>this.SafeAreaEdges(...)</c>.</para>
	/// <para>For your own <see cref="ISafeAreaElement"/> view that isn't a layout, page, content view, border or scroll view, declare a public <c>SafeAreaEdgesProperty</c> and add <c>[assembly: GenerateMarkupExtensions(typeof(YourView))]</c> to the project that calls this method.</para>
	/// </remarks>
	public static TSafeAreaElement SafeAreaEdges<TSafeAreaElement>(this TSafeAreaElement safeAreaElement, SafeAreaRegions uniformValue)
		where TSafeAreaElement : BindableObject, ISafeAreaElement
		=> safeAreaElement.SafeAreaEdges(new SafeAreaEdges(uniformValue));

	/// <summary>Sets the safe area regions for the two horizontal edges (left and right) and the two vertical edges (top and bottom).</summary>
	/// <typeparam name="TSafeAreaElement">The <see cref="BindableObject"/> type implementing <see cref="ISafeAreaElement"/>.</typeparam>
	/// <param name="safeAreaElement">The layout, page, content view, border, scroll view or your own <see cref="ISafeAreaElement"/> to change.</param>
	/// <param name="horizontal">The regions that the left and right edges avoid.</param>
	/// <param name="vertical">The regions that the top and bottom edges avoid.</param>
	/// <returns>The same <paramref name="safeAreaElement"/>.</returns>
	/// <exception cref="NotSupportedException">Markup doesn't know the <c>SafeAreaEdges</c> property of <paramref name="safeAreaElement"/>.</exception>
	/// <remarks>
	/// <para>Inside a subclass, such as your own <see cref="ContentPage"/>, call it as <c>this.SafeAreaEdges(...)</c>.</para>
	/// <para>For your own <see cref="ISafeAreaElement"/> view that isn't a layout, page, content view, border or scroll view, declare a public <c>SafeAreaEdgesProperty</c> and add <c>[assembly: GenerateMarkupExtensions(typeof(YourView))]</c> to the project that calls this method.</para>
	/// </remarks>
	public static TSafeAreaElement SafeAreaEdges<TSafeAreaElement>(this TSafeAreaElement safeAreaElement, SafeAreaRegions horizontal, SafeAreaRegions vertical)
		where TSafeAreaElement : BindableObject, ISafeAreaElement
		=> safeAreaElement.SafeAreaEdges(new SafeAreaEdges(horizontal, vertical));

	/// <summary>Sets the safe area regions for each edge separately.</summary>
	/// <typeparam name="TSafeAreaElement">The <see cref="BindableObject"/> type implementing <see cref="ISafeAreaElement"/>.</typeparam>
	/// <param name="safeAreaElement">The layout, page, content view, border, scroll view or your own <see cref="ISafeAreaElement"/> to change.</param>
	/// <param name="left">The regions that the left edge avoids.</param>
	/// <param name="top">The regions that the top edge avoids.</param>
	/// <param name="right">The regions that the right edge avoids.</param>
	/// <param name="bottom">The regions that the bottom edge avoids.</param>
	/// <returns>The same <paramref name="safeAreaElement"/>.</returns>
	/// <exception cref="NotSupportedException">Markup doesn't know the <c>SafeAreaEdges</c> property of <paramref name="safeAreaElement"/>.</exception>
	/// <remarks>
	/// <para>Inside a subclass, such as your own <see cref="ContentPage"/>, call it as <c>this.SafeAreaEdges(...)</c>.</para>
	/// <para>For your own <see cref="ISafeAreaElement"/> view that isn't a layout, page, content view, border or scroll view, declare a public <c>SafeAreaEdgesProperty</c> and add <c>[assembly: GenerateMarkupExtensions(typeof(YourView))]</c> to the project that calls this method.</para>
	/// </remarks>
	public static TSafeAreaElement SafeAreaEdges<TSafeAreaElement>(this TSafeAreaElement safeAreaElement, SafeAreaRegions left, SafeAreaRegions top, SafeAreaRegions right, SafeAreaRegions bottom)
		where TSafeAreaElement : BindableObject, ISafeAreaElement
		=> safeAreaElement.SafeAreaEdges(new SafeAreaEdges(left, top, right, bottom));
}