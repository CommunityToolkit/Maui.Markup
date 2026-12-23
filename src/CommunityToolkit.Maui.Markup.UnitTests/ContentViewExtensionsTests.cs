using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(ContentView))]
[TestFixture(typeof(RefreshView))]
[TestFixture(typeof(SwipeView))]
[TestFixture(typeof(SwipeItemView))]
[TestFixture(typeof(DerivedContentView))]
class ContentViewExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : ContentView, new()
{
	[Test]
	public void Content_View_SetsContent()
	{
		// Arrange
		var content = new Label();
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Content(content), (ContentView.ContentProperty, content));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void Content_Null_ClearsContent()
	{
		// Arrange
		var content = new Label();

		// Act & Assert
		TestPropertiesSet(control => control.Content(null), (ContentView.ContentProperty, content, (Label?)null));
	}
}

class ContentViewExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void Content_DerivedContentView_ReturnsTheDerivedType()
	{
		// Arrange
		var control = new DerivedContentView();
		var content = new Label();

		// Act
		DerivedContentView actual = control.Content(new Button()).Content(content);

		// Assert
		Assert.That(actual, Is.SameAs(control));
		Assert.That(actual.Content, Is.SameAs(content));
	}
}

class DerivedContentView : ContentView;