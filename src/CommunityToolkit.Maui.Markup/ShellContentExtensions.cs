using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ShellContent"/>.</summary>
public static partial class ShellContentExtensions
{
	/// <summary>Sets <see cref="ShellContent.Content"/>: the page to show. <c>ContentTemplate</c> creates the page only when it is shown first, so the app starts faster.</summary>
	/// <remarks>Set either <c>Content</c> or <c>ContentTemplate</c>, not both. <see cref="Shell"/> can't show a <see cref="TabbedPage"/>, a <see cref="FlyoutPage"/> or a <see cref="NavigationPage"/>: it throws <see cref="NotSupportedException"/> when the content is shown.</remarks>
	/// <typeparam name="TShellContent">The type of the <paramref name="shellContent"/>.</typeparam>
	/// <param name="shellContent">The <see cref="ShellContent"/> to change.</param>
	/// <param name="content">The page to show. Without a page and without a <c>ContentTemplate</c>, <see cref="Shell"/> throws <see cref="InvalidOperationException"/> when it shows this content.</param>
	/// <returns>The same <paramref name="shellContent"/>.</returns>
	public static TShellContent Content<TShellContent>(this TShellContent shellContent, Page? content) where TShellContent : ShellContent
	{
		shellContent.Content = content;
		return shellContent;
	}

	/// <summary>Sets <see cref="ShellContent.ContentTemplate"/> to a template that creates a <typeparamref name="TPage"/> when it is shown first.</summary>
	/// <remarks>
	/// The app's services create the page, so its constructor can take registered services. The page itself doesn't have to be registered.
	/// A page that is registered as transient is created again when the user comes back from another flyout item or tab bar; a page that isn't registered is kept.
	/// It returns a <see cref="ShellContent"/>, so call the methods of your own subclass before it.
	/// </remarks>
	/// <typeparam name="TPage">The type of the page to create.</typeparam>
	/// <param name="shellContent">The <see cref="ShellContent"/> to change.</param>
	/// <returns>The same <paramref name="shellContent"/>.</returns>
	public static ShellContent ContentTemplate<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage>(this ShellContent shellContent) where TPage : Page
	{
		shellContent.ContentTemplate = new DataTemplate(typeof(TPage));
		return shellContent;
	}

	/// <summary>Adds the parameters to <see cref="ShellContent.QueryParameters"/>. The page or its view model gets them each time the content is selected, and again when one of them changes.</summary>
	/// <remarks>
	/// Calling it again adds to the existing parameters; it never replaces them. A parameter wins over the same name in <see cref="ShellContent.QueryString"/>, and the last one wins when two have the same name.
	/// Use it to bind a parameter. For a fixed value, <c>ShellContentQueryParameter(name, value)</c> is shorter.
	/// </remarks>
	/// <typeparam name="TShellContent">The type of the <paramref name="shellContent"/>.</typeparam>
	/// <param name="shellContent">The <see cref="ShellContent"/> that receives the parameters.</param>
	/// <param name="queryParameters">The parameters to add. A <see langword="null"/> entry is ignored.</param>
	/// <returns>The same <paramref name="shellContent"/>.</returns>
	/// <exception cref="InvalidOperationException">A parameter already belongs to another <see cref="ShellContent"/>.</exception>
	public static TShellContent QueryParameters<TShellContent>(this TShellContent shellContent, params ReadOnlySpan<ShellContentQueryParameter?> queryParameters) where TShellContent : ShellContent
	{
		foreach (var queryParameter in queryParameters)
		{
			if (queryParameter is not null)
			{
				shellContent.QueryParameters.Add(queryParameter);
			}
		}

		return shellContent;
	}

	/// <summary>Adds a <see cref="Microsoft.Maui.Controls.ShellContentQueryParameter"/> to <see cref="ShellContent.QueryParameters"/>. The page or its view model gets it each time the content is selected.</summary>
	/// <typeparam name="TShellContent">The type of the <paramref name="shellContent"/>.</typeparam>
	/// <param name="shellContent">The <see cref="ShellContent"/> that receives the parameter.</param>
	/// <param name="name">The name that <see cref="IQueryAttributable.ApplyQueryAttributes"/> gets. Upper and lower case differ. An empty name is ignored.</param>
	/// <param name="value">The value, of any type. It needs no encoding.</param>
	/// <returns>The same <paramref name="shellContent"/>.</returns>
	public static TShellContent ShellContentQueryParameter<TShellContent>(this TShellContent shellContent, string name, object? value) where TShellContent : ShellContent
	{
		shellContent.QueryParameters.Add(new ShellContentQueryParameter { Name = name, Value = value });
		return shellContent;
	}

	/// <summary>Adds the menu items to the end of <see cref="ShellContent.MenuItems"/>, in order. The flyout shows them below this content.</summary>
	/// <remarks>
	/// The flyout shows them only when it has an entry for this content: the content stands directly in the <see cref="Shell"/>, or in a <see cref="FlyoutItem"/> with <see cref="FlyoutDisplayOptions.AsMultipleItems"/>. Add them before the <see cref="Shell"/> is shown: the flyout doesn't notice a later one.
	/// Calling it again adds to the existing menu items; it never replaces them.
	/// </remarks>
	/// <typeparam name="TShellContent">The type of the <paramref name="shellContent"/>.</typeparam>
	/// <param name="shellContent">The <see cref="ShellContent"/> that receives the menu items.</param>
	/// <param name="menuItems">The menu items to add. To add one only for some users, choose between two lists: <c>isAdmin ? [sort, edit] : [sort]</c>.</param>
	/// <returns>The same <paramref name="shellContent"/>.</returns>
	public static TShellContent MenuItems<TShellContent>(this TShellContent shellContent, params ReadOnlySpan<MenuItem> menuItems) where TShellContent : ShellContent
	{
		foreach (var menuItem in menuItems)
		{
			shellContent.MenuItems.Add(menuItem);
		}

		return shellContent;
	}
}