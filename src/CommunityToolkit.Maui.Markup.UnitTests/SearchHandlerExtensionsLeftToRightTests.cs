using CommunityToolkit.Maui.Markup.LeftToRight;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SearchHandlerExtensionsLeftToRightTests : BaseMarkupTestFixture<SearchHandler>
{
	[Test]
	public void TextLeft_SetsHorizontalAlignmentToStart()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextLeft(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextRight_SetsHorizontalAlignmentToEnd()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextRight(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextLeftAndRight_DerivedSearchHandler_ReturnTheSameSearchHandler()
	{
		// Arrange
		var searchHandler = new DerivedFromSearchHandler();

		// Act
		DerivedFromSearchHandler result = searchHandler.TextLeft().TextRight();

		// Assert
		Assert.That(result, Is.SameAs(searchHandler));
	}

	class DerivedFromSearchHandler : SearchHandler { }
}