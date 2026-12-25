using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class RadioButtonExtensionsTests : BaseMarkupTestFixture<RadioButton>
{
	[Test]
	public void Uppercase_SetsUppercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Uppercase(), (RadioButton.TextTransformProperty, TextTransform.None, TextTransform.Uppercase));
	}

	[Test]
	public void Lowercase_SetsLowercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Lowercase(), (RadioButton.TextTransformProperty, TextTransform.None, TextTransform.Lowercase));
	}

	[Test]
	public void TextCasing_DerivedRadioButton_ReturnsTheSameRadioButton()
	{
		// Arrange
		var element = new DerivedFromRadioButton();

		// Act
		DerivedFromRadioButton result = element.Uppercase().Lowercase();

		// Assert
		Assert.That(result, Is.SameAs(element));
	}

	class DerivedFromRadioButton : RadioButton { }
}