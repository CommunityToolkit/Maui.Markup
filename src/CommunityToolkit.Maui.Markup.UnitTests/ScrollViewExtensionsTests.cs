using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class ScrollViewExtensionsTests : BaseMarkupTestFixture<ScrollView>
{
	[Test]
	public void Content_View_SetsContent()
	{
		// Arrange
		var content = new Label();

		// Act
		var actual = Bindable.Content(content);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.Content, Is.SameAs(content));
		}
	}

	[Test]
	public void Content_Null_ClearsContent()
	{
		// Arrange
		Bindable.Content = new Label();

		// Act
		Bindable.Content(null);

		// Assert
		Assert.That(Bindable.Content, Is.Null);
	}

	[TestCase(ScrollBarVisibility.Always)]
	[TestCase(ScrollBarVisibility.Never)]
	public void ScrollBarVisibility_Value_SetsBothAxes(ScrollBarVisibility visibility)
	{
		// Arrange
		ScrollView? actual = null;

		// Act & Assert
		TestPropertiesSet(scrollView => actual = scrollView.ScrollBarVisibility(visibility),
			(ScrollView.HorizontalScrollBarVisibilityProperty, visibility),
			(ScrollView.VerticalScrollBarVisibilityProperty, visibility));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[TestCase(true, false)]
	[TestCase(false, true)]
	public void CascadeInputTransparent_Value_SetsTheProperty(bool before, bool expected)
	{
		// Arrange
		ScrollView? actual = null;

		// Act & Assert
		TestPropertiesSet(scrollView => actual = scrollView.CascadeInputTransparent(expected),
			(ScrollView.CascadeInputTransparentProperty, before, expected));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.CascadeInputTransparent, Is.EqualTo(expected));
		}
	}

	[Test]
	public void CascadeInputTransparent_NewScrollView_IsTrueByDefault()
	{
		// Act
		var actual = new ScrollView().CascadeInputTransparent;

		// Assert
		Assert.That(actual, Is.True);
	}

	[Test]
	public void ScrollViewMethods_DerivedScrollView_ReturnTheDerivedType()
	{
		// Arrange
		var scrollView = new DerivedScrollView();
		var content = new Label();

		// Act
		DerivedScrollView actual = scrollView
			.Content(content)
			.ScrollBarVisibility(ScrollBarVisibility.Never)
			.CascadeInputTransparent(false);

		// Assert
		Assert.That(actual, Is.SameAs(scrollView));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual.Content, Is.SameAs(content));
			Assert.That(actual.HorizontalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Never));
			Assert.That(actual.VerticalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Never));
			Assert.That(actual.CascadeInputTransparent, Is.False);
		}
	}

	class DerivedScrollView : ScrollView;
}