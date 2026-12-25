using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SearchHandlerExtensionsTests : BaseMarkupTestFixture<SearchHandler>
{
	[Test]
	public void TextStart_SetsHorizontalAlignmentToStart()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextStart(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextCenterHorizontal_SetsHorizontalAlignmentToCenter()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenterHorizontal(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void TextEnd_SetsHorizontalAlignmentToEnd()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextEnd(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextJustify_SetsHorizontalAlignmentToJustify()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextJustify(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Justify));
	}

	[Test]
	public void TextTop_SetsVerticalAlignmentToStart()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextTop(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextCenterVertical_SetsVerticalAlignmentToCenter()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenterVertical(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void TextBottom_SetsVerticalAlignmentToEnd()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextBottom(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextCenter_SetsBothAlignmentsToCenter()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenter(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void Uppercase_SetsUppercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Uppercase(), (SearchHandler.TextTransformProperty, TextTransform.None, TextTransform.Uppercase));
	}

	[Test]
	public void Lowercase_SetsLowercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Lowercase(), (SearchHandler.TextTransformProperty, TextTransform.None, TextTransform.Lowercase));
	}

	[Test]
	public void TextMethods_DerivedSearchHandler_ReturnTheSameSearchHandler()
	{
		// Arrange
		var searchHandler = new DerivedFromSearchHandler();

		// Act
		DerivedFromSearchHandler result = searchHandler
			.TextStart()
			.TextCenterHorizontal()
			.TextEnd()
			.TextJustify()
			.TextTop()
			.TextCenterVertical()
			.TextBottom()
			.TextCenter()
			.Uppercase()
			.Lowercase();

		// Assert
		Assert.That(result, Is.SameAs(searchHandler));
	}

	class DerivedFromSearchHandler : SearchHandler { }
}