using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class IndicatorLinkTests : BaseMarkupTestFixture
{
	static readonly Action<CarouselView, IndicatorView>[] linkMethods =
	[
		static (carouselView, indicatorView) => carouselView.IndicatorView(indicatorView),
		static (carouselView, indicatorView) => indicatorView.LinkTo(carouselView)
	];

	[TestCaseSource(nameof(linkMethods))]
	public void LinkMethod_CarouselAndIndicators_ShareItemsAndPosition(Action<CarouselView, IndicatorView> link)
	{
		// Arrange
		var carouselView = new CarouselView();
		var indicatorView = new IndicatorView();

		// Act
		link(carouselView, indicatorView);
		carouselView.ItemsSource = new[] { "one", "two", "three" };
		carouselView.Position = 1;
		var positionAfterSwipe = indicatorView.Position;
		indicatorView.Position = 2;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(indicatorView.Count, Is.EqualTo(3));
			Assert.That(positionAfterSwipe, Is.EqualTo(1));
			Assert.That(carouselView.Position, Is.EqualTo(2));
		}
	}

	[Test]
	public void LinkMethods_Null_ThrowArgumentNullException()
	{
		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(static () => new CarouselView().IndicatorView(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("indicatorView"));
			Assert.That(static () => new IndicatorView().LinkTo(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("carouselView"));
		}
	}
}