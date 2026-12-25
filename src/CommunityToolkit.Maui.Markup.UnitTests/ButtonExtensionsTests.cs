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
	public void TextCasing_DerivedButton_KeepsItsType()
	{
		// Act
		var element = new DerivedFromButton().Uppercase().Lowercase();

		// Assert
		Assert.That(element, Is.InstanceOf<DerivedFromButton>());
	}

	class DerivedFromButton : Button { }
}