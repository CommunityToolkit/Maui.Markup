using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SearchHandlerExtensionsTests : BaseMarkupTestFixture<SearchHandler>
{
	[Test]
	public void TextStart_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextStart(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextCenterHorizontal_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenterHorizontal(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void TextEnd_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextEnd(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextJustify_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextJustify(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Justify));
	}

	[Test]
	public void TextTop_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextTop(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextCenterVertical_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenterVertical(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void TextBottom_SetsItsAlignment()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextBottom(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextCenter_SetsItsAlignment()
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
	public void TextMethods_DerivedSearchHandler_KeepItsType()
	{
		// Act
		var searchHandler = new DerivedFromSearchHandler()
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
		Assert.That(searchHandler, Is.InstanceOf<DerivedFromSearchHandler>());
	}

	class DerivedFromSearchHandler : SearchHandler { }
}