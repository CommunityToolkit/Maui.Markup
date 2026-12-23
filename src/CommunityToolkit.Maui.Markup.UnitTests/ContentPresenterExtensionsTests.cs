using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(ContentPresenter))]
[TestFixture(typeof(DerivedContentPresenter))]
class ContentPresenterExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : ContentPresenter, new()
{
	[Test]
	public void Content_View_SetsContent()
	{
		// Arrange
		var content = new Label();
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Content(content), (ContentPresenter.ContentProperty, content));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void Content_Null_ClearsContent()
	{
		// Arrange
		var content = new Label();

		// Act & Assert
		TestPropertiesSet(control => control.Content(null), (ContentPresenter.ContentProperty, content, (Label?)null));
	}
}

class ContentPresenterExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void Content_DerivedContentPresenter_ReturnsTheDerivedType()
	{
		// Arrange
		var control = new DerivedContentPresenter();
		var content = new Label();

		// Act
		DerivedContentPresenter actual = control.Content(new Button()).Content(content);

		// Assert
		Assert.That(actual, Is.SameAs(control));
		Assert.That(actual.Content, Is.SameAs(content));
	}
}

class DerivedContentPresenter : ContentPresenter;