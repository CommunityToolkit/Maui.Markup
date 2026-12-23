using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(Border))]
[TestFixture(typeof(DerivedBorder))]
class BorderExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : Border, new()
{
	[Test]
	public void Content_View_SetsContent()
	{
		// Arrange
		var content = new Label();
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Content(content), (Border.ContentProperty, content));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void Content_Null_ClearsContent()
	{
		// Arrange
		var content = new Label();

		// Act & Assert
		TestPropertiesSet(control => control.Content(null), (Border.ContentProperty, content, (Label?)null));
	}
}

class BorderExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void Content_DerivedBorder_ReturnsTheDerivedType()
	{
		// Arrange
		var control = new DerivedBorder();
		var content = new Label();

		// Act
		DerivedBorder actual = control.Content(new Button()).Content(content);

		// Assert
		Assert.That(actual, Is.SameAs(control));
		Assert.That(actual.Content, Is.SameAs(content));
	}
}

class DerivedBorder : Border;