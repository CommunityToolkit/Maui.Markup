using CommunityToolkit.Maui.Markup.RightToLeft;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SearchHandlerExtensionsRightToLeftTests : BaseMarkupTestFixture<SearchHandler>
{
	[Test]
	public void TextLeft_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextLeft(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextRight_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextRight(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextLeftAndRight_DerivedSearchHandler_KeepItsType()
	{
		// Act
		var searchHandler = new DerivedFromSearchHandler().TextLeft().TextRight();

		// Assert
		Assert.That(searchHandler, Is.InstanceOf<DerivedFromSearchHandler>());
	}

	class DerivedFromSearchHandler : SearchHandler { }
}