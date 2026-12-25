using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class WindowExtensionsTests : BaseMarkupTestFixture<Window>
{
	[Test]
	public void Page_SetsThePage()
	{
		// Arrange
		var page = new ContentPage();
		var window = new Window();

		// Act
		window.Page(page);

		// Assert
		Assert.That(window.Page, Is.SameAs(page));
	}

	[Test]
	public void Size_SetsWidthAndHeight()
	{
		// Act & Assert
		TestPropertiesSet(window => window.Size(1100, 720), (Window.WidthProperty, 1100d), (Window.HeightProperty, 720d));
	}

	[Test]
	public void MinSize_SetsTheMinimumWidthAndHeight()
	{
		// Act & Assert
		TestPropertiesSet(window => window.MinSize(600, 400), (Window.MinimumWidthProperty, 600d), (Window.MinimumHeightProperty, 400d));
	}

	[Test]
	public void MaxSize_SetsTheMaximumWidthAndHeight()
	{
		// Act & Assert
		TestPropertiesSet(window => window.MaxSize(1600, 900), (Window.MaximumWidthProperty, 1600d), (Window.MaximumHeightProperty, 900d));
	}

	[Test]
	public void SupportDerivedFromWindow()
	{
		// Arrange
		var window = new DerivedWindow();
		var page = new ContentPage();

		// Act
		DerivedWindow actual = window.Page(page).Size(1100, 720).MinSize(600, 400).MaxSize(1600, 900);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(window));
			Assert.That(actual.Page, Is.SameAs(page));
			Assert.That((actual.Width, actual.Height), Is.EqualTo((1100d, 720d)));
		}
	}

	sealed class DerivedWindow : Window;
}