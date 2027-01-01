namespace CommunityToolkit.Maui.Markup.Sample.Pages;

// .NET MAUI doesn't allow a FlyoutPage or a TabbedPage inside Shell, so this page replaces the whole AppShell in the window
sealed partial class PagesSampleFlyoutPage : FlyoutPage
{
	readonly IServiceProvider services;

	public PagesSampleFlyoutPage(IServiceProvider services)
	{
		this.services = services;

		// Popover lets the menu close itself on every device: a side by side flyout throws when IsPresented is set to false
		this.FlyoutLayoutBehavior(FlyoutLayoutBehavior.Popover)
			.Flyout(new PagesSampleMenuPage(ShowTabs, ShowTopicTabs, ShowSamples))
			.Detail(new PagesSampleTabbedPage());
	}

	void ShowTabs() => this.Detail(new PagesSampleTabbedPage()).IsPresented(false);

	void ShowTopicTabs() => this.Detail(new TopicsTabbedPage()).IsPresented(false);

	void ShowSamples() => Window?.Page = services.GetRequiredService<AppShell>();
}