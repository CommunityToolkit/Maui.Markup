namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class PagesSampleTabbedPage : TabbedPage
{
	public PagesSampleTabbedPage()
	{
		var inboxViewModel = new InboxViewModel();

		var searchTab = new NavigationPage(new SearchPage(new SearchViewModel()))
			.Title("Search")
			.IconImageSource(CreateTabIcon("\uf002"));

		// A badge only shows on a direct child of the TabbedPage, which here is the NavigationPage
		var inboxTab = new NavigationPage(new InboxPage(inboxViewModel, showSearch: () => this.CurrentPage(searchTab)))
			.Title("Inbox")
			.IconImageSource(CreateTabIcon("\uf01c"))
			.TabbedPageBadgeColor(Colors.Crimson)
			.TabbedPageBadgeTextColor(Colors.White)
			.BindingContext(inboxViewModel)
			.Bind(TabbedPage.BadgeTextProperty, static (InboxViewModel vm) => vm.BadgeText);

		var moreTab = new NavigationPage(new NavigationSamplePage())
			.Title("Navigation")
			.IconImageSource(CreateTabIcon("\uf14e"));

		this.ThemedTabColors()
			.Children(inboxTab, searchTab, moreTab);
	}

	static FontImageSource CreateTabIcon(string glyph) => new FontImageSource().FontFamily("FontAwesome").Glyph(glyph).Size(22);
}