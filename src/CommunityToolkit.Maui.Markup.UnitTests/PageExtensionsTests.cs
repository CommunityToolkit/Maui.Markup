using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class PageExtensionsTests : BaseTestFixture
{
	[Test]
	public void Title_Null_RestoresTheDefault()
	{
		// Arrange
		var page = new ContentPage().Title("Home");

		// Act
		page.Title(null);

		// Assert
		Assert.That(page.Title, Is.Null);
	}

	[Test]
	public void IconImageSource_Null_StoresNoImageSource()
	{
		// Arrange
		var page = new ContentPage().IconImageSource("home.png");

		// Act
		page.IconImageSource(null);

		// Assert
		Assert.That(page.IconImageSource, Is.Null);
	}

	[Test]
	public void IconImageSource_FileNameOrFontImageSource_SetsTheIcon()
	{
		// Arrange
		var fileIconPage = new ContentPage();
		var fontIconPage = new ContentPage();
		var fontIcon = new FontImageSource { Glyph = "a", FontFamily = "Icons" };

		// Act
		fileIconPage.IconImageSource("home.png");
		fontIconPage.IconImageSource(fontIcon);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((FileImageSource)fileIconPage.IconImageSource).File, Is.EqualTo("home.png"));
			Assert.That(fontIconPage.IconImageSource, Is.SameAs(fontIcon));
		}
	}

	[Test]
	public void BarBackgroundColor_Null_RestoresTheDefault()
	{
		// Arrange
		var navigationPage = new NavigationPage().BarBackgroundColor(Colors.Purple);
		var tabbedPage = new TabbedPage().BarBackgroundColor(Colors.Purple);

		// Act
		navigationPage.BarBackgroundColor(null);
		tabbedPage.BarBackgroundColor(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(navigationPage.BarBackgroundColor, Is.Null);
			Assert.That(tabbedPage.BarBackgroundColor, Is.Null);
		}
	}

	[Test]
	public void NavigationPageTitleView_View_InheritsThePagesBindingContext()
	{
		// Arrange
		var viewModel = new object();
		var page = new ContentPage().BindingContext(viewModel);
		var titleView = new SearchBar();

		// Act
		page.NavigationPageTitleView(titleView);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(NavigationPage.GetTitleView(page), Is.SameAs(titleView));
			Assert.That(titleView.BindingContext, Is.SameAs(viewModel));
		}
	}

	[Test]
	public void NavigationPageTitleView_Null_RemovesTheViewFromThePage()
	{
		// Arrange
		var titleView = new SearchBar();
		var page = new ContentPage().NavigationPageTitleView(titleView);

		// Act
		page.NavigationPageTitleView(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(NavigationPage.GetTitleView(page), Is.Null);
			Assert.That(titleView.Parent, Is.Null);
		}
	}

	[Test]
	[SetCulture("tr-TR"), SetUICulture("tr-TR")]
	public void TitleAndBadgeText_TurkishCulture_StayUnchanged()
	{
		// Arrange
		const string title = "Isparta İzmir";
		const string badgeText = "i I ı İ";
		var page = new ContentPage();

		// Act
		page.Title(title).TabbedPageBadgeText(badgeText);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(page.Title, Is.EqualTo(title));
			Assert.That(TabbedPage.GetBadgeText(page), Is.EqualTo(badgeText));
		}
	}
}