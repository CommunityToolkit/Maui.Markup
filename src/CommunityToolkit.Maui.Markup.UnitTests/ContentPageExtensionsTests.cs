using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(ContentPage))]
[TestFixture(typeof(DerivedContentPage))]
class ContentPageExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : ContentPage, new()
{
	[Test]
	public void Content_View_SetsContent()
	{
		// Arrange
		var content = new Label();
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Content(content), (ContentPage.ContentProperty, content));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void Content_Null_ClearsContent()
	{
		// Arrange
		var content = new Label();

		// Act & Assert
		TestPropertiesSet(control => control.Content(null), (ContentPage.ContentProperty, content, (Label?)null));
	}
}

class ContentPageExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void Content_DerivedContentPage_ReturnsTheDerivedType()
	{
		// Arrange
		var control = new DerivedContentPage();
		var content = new Label();

		// Act
		DerivedContentPage actual = control.Content(new Button()).Content(content);

		// Assert
		Assert.That(actual, Is.SameAs(control));
		Assert.That(actual.Content, Is.SameAs(content));
	}
}

class DerivedContentPage : ContentPage;