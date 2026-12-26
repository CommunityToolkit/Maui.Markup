using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Handlers;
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
	public void Page_Null_ThrowsArgumentNullException()
	{
		// Arrange
		var window = new Window(new ContentPage());
		Page? page = null;

		// Act & Assert
#nullable disable
		Assert.That(() => window.Page(page), Throws.ArgumentNullException);
#nullable restore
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
		DerivedWindow actual = window.Page(page).Size(1100, 720).MinSize(600, 400).MaxSize(1600, 900).CenterOnScreen();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(window));
			Assert.That(actual.Page, Is.SameAs(page));
			Assert.That((actual.Width, actual.Height), Is.EqualTo((1100d, 720d)));
		}
	}

	[TestCase(1920, 1080, 1)]
	[TestCase(3840, 2160, 2)]
	[SetCulture("tr-TR")]
	public void CenterOnScreen_WindowIsCreated_CentersTheWindow(double displayWidth, double displayHeight, double density)
	{
		// Arrange
		using var app = UseDisplay(displayWidth, displayHeight, density);
		var window = new Window(new ContentPage()).CenterOnScreen().Size(1100, 720);
		Assume.That(window.X, Is.NaN);

		// Act
		((IWindow)window).Created();

		// Assert
		Assert.That((window.X, window.Y), Is.EqualTo((410d, 180d)));
	}

	[Test]
	public void CenterOnScreen_LargerThanTheScreen_StartsAtTheTopLeft()
	{
		// Arrange
		using var app = UseDisplay(1920, 1080, 1.75);
		var window = new Window(new ContentPage()).Size(1100, 720).CenterOnScreen();

		// Act
		((IWindow)window).Created();

		// Assert
		Assert.That((window.X, window.Y, window.Width, window.Height), Is.EqualTo((0d, 0d, 1100d, 720d)));
	}

	[Test]
	public void CenterOnScreen_NoDisplay_LeavesThePositionUnset()
	{
		// Arrange
		var window = new Window(new ContentPage()).Size(1100, 720).CenterOnScreen();

		// Act
		((IWindow)window).Created();

		// Assert
		Assert.That((window.X, window.Y), Is.EqualTo((double.NaN, double.NaN)));
	}

	[Test]
	public void CenterOnScreen_NoDisplay_KeepsAPositionThatWasSet()
	{
		// Arrange
		var window = new Window(new ContentPage()).Size(1100, 720).X(10).Y(20).CenterOnScreen();

		// Act
		((IWindow)window).Created();

		// Assert
		Assert.That((window.X, window.Y), Is.EqualTo((10d, 20d)));
	}

	[Test]
	public void CenterOnScreen_CreatedAgain_CentersOnlyOnce()
	{
		// Arrange
		using var app = UseDisplay(1920, 1080, 1);
		var window = new Window(new ContentPage()).Size(1100, 720).CenterOnScreen();
		((IWindow)window).Created();
		window.X = 5;

		// Act
		((IWindow)window).Destroying();
		((IWindow)window).Created();

		// Assert
		Assert.That(window.X, Is.EqualTo(5));
	}

	[Test]
	public void CenterOnScreen_SecondWindow_CentersBothWindows()
	{
		// Arrange
		using var app = UseDisplay(1920, 1080, 1);
		var first = new Window(new ContentPage()).Size(1100, 720).CenterOnScreen();
		var second = new Window(new ContentPage()).Size(920, 480).CenterOnScreen();

		// Act
		((IWindow)first).Created();
		((IWindow)second).Created();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((first.X, first.Y), Is.EqualTo((410d, 180d)));
			Assert.That((second.X, second.Y), Is.EqualTo((500d, 300d)));
		}
	}

	[Test]
	public void CenterOnScreen_InsideOnCreated_CentersTheWindow()
	{
		// Arrange
		using var app = UseDisplay(1920, 1080, 1);
		var window = new Window(new ContentPage()).OnCreated(static (window, _) => window.Size(1100, 720).CenterOnScreen());
		window.Handler = new WindowHandlerStub();

		// Act
		((IWindow)window).Created();

		// Assert
		Assert.That((window.X, window.Y), Is.EqualTo((410d, 180d)));
	}

	[Test]
	public void CenterOnScreen_WindowThatAlreadyIsCreated_CentersItAtOnce()
	{
		// Arrange
		using var app = UseDisplay(1920, 1080, 1);
		var window = new Window(new ContentPage()).Size(1100, 720);
		window.Handler = new WindowHandlerStub();

		// Act
		window.CenterOnScreen();

		// Assert
		Assert.That((window.X, window.Y), Is.EqualTo((410d, 180d)));
	}

	// Disposing the app gives DeviceDisplay.Current back
	static MauiApp UseDisplay(double width, double height, double density)
	{
		var builder = MauiApp.CreateBuilder();
		builder.Services.AddSingleton<IDeviceDisplay>(new DisplayStub(new DisplayInfo(width, height, density, DisplayOrientation.Landscape, DisplayRotation.Rotation0)));
		return builder.Build();
	}

	sealed class DerivedWindow : Window;

	sealed class DisplayStub(DisplayInfo displayInfo) : IDeviceDisplay
	{
		public event EventHandler<DisplayInfoChangedEventArgs>? MainDisplayInfoChanged
		{
			add { }
			remove { }
		}

		public bool KeepScreenOn { get; set; }

		public DisplayInfo MainDisplayInfo => displayInfo;
	}

	sealed class WindowHandlerStub() : ElementHandler<IWindow, object>(new PropertyMapper<IWindow, WindowHandlerStub>())
	{
		protected override object CreatePlatformElement() => new();
	}
}