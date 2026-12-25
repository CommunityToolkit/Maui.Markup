using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class InputViewExtensionsTests : BaseMarkupTestFixture<Entry>
{
	[Test]
	public void Uppercase_SetsUppercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Uppercase(), (Entry.TextTransformProperty, TextTransform.None, TextTransform.Uppercase));
	}

	[Test]
	public void Lowercase_SetsLowercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Lowercase(), (Entry.TextTransformProperty, TextTransform.None, TextTransform.Lowercase));
	}

	[Test]
	public void TextCasing_DerivedEntry_ReturnsTheSameEntry()
	{
		// Arrange
		var element = new DerivedFromEntry();

		// Act
		DerivedFromEntry result = element.Uppercase().Lowercase();

		// Assert
		Assert.That(result, Is.SameAs(element));
	}

	class DerivedFromEntry : Entry { }
}