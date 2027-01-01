using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class FlyoutPageExtensionsTests : BaseTestFixture
{
	[Test]
	public void FlyoutAndDetail_Pages_SetThem()
	{
		// Arrange
		var flyoutPage = new DerivedFlyoutPage();
		var flyout = new ContentPage().Title("Menu");
		var detail = new ContentPage();

		// Act
		DerivedFlyoutPage result = flyoutPage.Flyout(flyout).Detail(detail);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(flyoutPage));
			Assert.That(flyoutPage.Flyout, Is.SameAs(flyout));
			Assert.That(flyoutPage.Detail, Is.SameAs(detail));
		}
	}

	[Test]
	public void Flyout_Null_ThrowsArgumentNullException()
	{
		// Arrange
		var flyoutPage = new FlyoutPage();

		// Act & Assert
		Assert.That(() => flyoutPage.Flyout(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("flyout"));
	}

	[Test]
	public void Detail_Null_ThrowsArgumentNullException()
	{
		// Arrange
		var flyoutPage = new FlyoutPage();

		// Act & Assert
		Assert.That(() => flyoutPage.Detail(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("detail"));
	}

	[Test]
	public void Flyout_PageWithoutTitle_ThrowsInvalidOperationException()
	{
		// Arrange
		var flyoutPage = new FlyoutPage();

		// Act & Assert
		Assert.That(() => flyoutPage.Flyout(new ContentPage()), Throws.InvalidOperationException.With.Message.Contains(nameof(Page.Title)));
	}

	[Test]
	public void IsPresented_FalseWhileSideBySide_ThrowsInvalidOperationException()
	{
		// Arrange
		var flyoutPage = new FlyoutPage().FlyoutLayoutBehavior(FlyoutLayoutBehavior.Split);

		// Act & Assert
		Assert.That(() => flyoutPage.IsPresented(false), Throws.InvalidOperationException.With.Message.Contains(nameof(FlyoutPage.IsPresented)));
	}

	[Test]
	public void IsPresented_TwoWayBinding_UpdatesTheViewModelWhenTheUserClosesTheFlyout()
	{
		// Arrange
		var viewModel = new MenuViewModel { IsMenuOpen = true };
		var flyoutPage = new FlyoutPage()
			.FlyoutLayoutBehavior(FlyoutLayoutBehavior.Popover)
			.BindingContext(viewModel)
			.Bind(
				FlyoutPage.IsPresentedProperty,
				static (MenuViewModel vm) => vm.IsMenuOpen,
				static (vm, isMenuOpen) => vm.IsMenuOpen = isMenuOpen,
				BindingMode.TwoWay);

		// Act
		((IFlyoutView)flyoutPage).IsPresented = false;

		// Assert
		Assert.That(viewModel.IsMenuOpen, Is.False);
	}

	// The "After" example of Proposal #569
	[Test]
	public void PageMethods_ProposalExample_BuildsTheSamePageTree()
	{
		// Arrange
		var inboxViewModel = new { UnreadCount = 3 };

		// Act
		var inboxPage = new ContentPage()
			.Title("Inbox")
			.NavigationPageTitleView(new SearchBar().Placeholder("Search"))
			.NavigationPageBackButtonTitle("Inbox")
			.NavigationPageIconColor(Colors.White);

		var inbox = new NavigationPage(inboxPage)
			.Title("Inbox").IconImageSource("inbox.png")
			.BarBackgroundColor(Colors.Purple).BarTextColor(Colors.White)
			.TabbedPageBadgeText($"{inboxViewModel.UnreadCount}")
			.TabbedPageBadgeColor(Colors.Red).TabbedPageBadgeTextColor(Colors.White);

		var settings = new NavigationPage(new ContentPage().Title("Settings"))
			.Title("Settings").IconImageSource("settings.png")
			.BarBackgroundColor(Colors.Purple).BarTextColor(Colors.White);

		var tabs = new TabbedPage()
			.BarBackgroundColor(Colors.White).BarTextColor(Colors.Black)
			.SelectedTabColor(Colors.Orange).UnselectedTabColor(Colors.Gray)
			.Children(inbox, settings)
			.CurrentPage(inbox);

		var flyoutPage = new FlyoutPage()
			.FlyoutLayoutBehavior(FlyoutLayoutBehavior.Popover)
			.IsGestureEnabled(false)
			.Flyout(new ContentPage().Title("Menu"))
			.Detail(tabs);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(flyoutPage.FlyoutLayoutBehavior, Is.EqualTo(FlyoutLayoutBehavior.Popover));
			Assert.That(flyoutPage.IsGestureEnabled, Is.False);
			Assert.That(flyoutPage.Flyout.Title, Is.EqualTo("Menu"));
			Assert.That(flyoutPage.Detail, Is.SameAs(tabs));
			Assert.That(tabs.Children, Is.EqualTo(new[] { inbox, settings }));
			Assert.That(tabs.CurrentPage, Is.SameAs(inbox));
			Assert.That(inbox.CurrentPage, Is.SameAs(inboxPage));
			Assert.That(NavigationPage.GetBackButtonTitle(inboxPage), Is.EqualTo("Inbox"));
			Assert.That(NavigationPage.GetTitleView(inboxPage), Is.InstanceOf<SearchBar>());
			Assert.That(NavigationPage.GetIconColor(inboxPage), Is.EqualTo(Colors.White));
			Assert.That(TabbedPage.GetBadgeText(inbox), Is.EqualTo("3"));
			Assert.That(TabbedPage.GetBadgeColor(inbox), Is.EqualTo(Colors.Red));
			Assert.That(TabbedPage.GetBadgeTextColor(inbox), Is.EqualTo(Colors.White));
		}
	}

	sealed class DerivedFlyoutPage : FlyoutPage;

	sealed class MenuViewModel
	{
		public bool IsMenuOpen { get; set; }
	}
}