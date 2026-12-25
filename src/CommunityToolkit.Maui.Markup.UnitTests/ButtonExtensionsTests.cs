using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ButtonExtensionsTests : BaseMarkupTestFixture<Button>
{
	[Test]
	public void Uppercase_SetsUppercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Uppercase(), (Button.TextTransformProperty, TextTransform.None, TextTransform.Uppercase));
	}

	[Test]
	public void Lowercase_SetsLowercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Lowercase(), (Button.TextTransformProperty, TextTransform.None, TextTransform.Lowercase));
	}

	[Test]
	public void TextCasing_DerivedButton_ReturnsTheSameButton()
	{
		// Arrange
		var element = new DerivedFromButton();

		// Act
		DerivedFromButton result = element.Uppercase().Lowercase();

		// Assert
		Assert.That(result, Is.SameAs(element));
	}

	class DerivedFromButton : Button { }
}