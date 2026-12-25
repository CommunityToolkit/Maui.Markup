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
	public void TextCasing_DerivedEntry_KeepsItsType()
	{
		// Act
		var element = new DerivedFromEntry().Uppercase().Lowercase();

		// Assert
		Assert.That(element, Is.InstanceOf<DerivedFromEntry>());
	}

	class DerivedFromEntry : Entry { }
}