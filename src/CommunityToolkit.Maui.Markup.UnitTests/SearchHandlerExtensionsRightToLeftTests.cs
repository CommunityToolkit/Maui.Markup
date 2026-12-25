using CommunityToolkit.Maui.Markup.RightToLeft;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SearchHandlerExtensionsRightToLeftTests : BaseMarkupTestFixture<SearchHandler>
{
	[Test]
	public void TextLeft_SetsHorizontalAlignmentToEnd()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextLeft(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextRight_SetsHorizontalAlignmentToStart()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextRight(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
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