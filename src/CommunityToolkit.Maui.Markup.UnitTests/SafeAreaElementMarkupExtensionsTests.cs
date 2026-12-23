using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(Grid))]
[TestFixture(typeof(ContentPage))]
[TestFixture(typeof(ContentView))]
[TestFixture(typeof(Border))]
[TestFixture(typeof(ScrollView))]
[TestFixture(typeof(RefreshView))]
[TestFixture(typeof(DerivedSafeAreaGrid))]
[TestFixture(typeof(DerivedSafeAreaContentPage))]
[TestFixture(typeof(DerivedSafeAreaContentView))]
[TestFixture(typeof(DerivedSafeAreaBorder))]
[TestFixture(typeof(DerivedSafeAreaScrollView))]
[TestFixture(typeof(DerivedSafeAreaRefreshView))]
class SafeAreaElementMarkupExtensionsTests<TElement> : BaseMarkupTestFixture<TElement> where TElement : BindableObject, ISafeAreaElement, new()
{
	[Test]
	public void SafeAreaEdges_Struct_SetsTheProperty()
	{
		// Arrange
		var expected = new SafeAreaEdges(SafeAreaRegions.SoftInput, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.All);

		// Act & Assert
		AssertSetsSafeAreaEdges(element => element.SafeAreaEdges(expected), expected);
	}

	[Test]
	public void SafeAreaEdges_UniformValue_SetsEveryEdge()
	{
		// Arrange
		var expected = new SafeAreaEdges(SafeAreaRegions.Container);

		// Act & Assert
		AssertSetsSafeAreaEdges(element => element.SafeAreaEdges(SafeAreaRegions.Container), expected);
	}

	[Test]
	public void SafeAreaEdges_HorizontalAndVertical_SetsLeftRightAndTopBottom()
	{
		// Arrange
		var expected = new SafeAreaEdges(SafeAreaRegions.SoftInput, SafeAreaRegions.Container);

		// Act & Assert
		AssertSetsSafeAreaEdges(element => element.SafeAreaEdges(SafeAreaRegions.SoftInput, SafeAreaRegions.Container), expected);
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.SafeAreaEdges.Left, Is.EqualTo(SafeAreaRegions.SoftInput));
			Assert.That(Bindable.SafeAreaEdges.Top, Is.EqualTo(SafeAreaRegions.Container));
			Assert.That(Bindable.SafeAreaEdges.Right, Is.EqualTo(SafeAreaRegions.SoftInput));
			Assert.That(Bindable.SafeAreaEdges.Bottom, Is.EqualTo(SafeAreaRegions.Container));
		}
	}

	[Test]
	public void SafeAreaEdges_FourRegions_SetsLeftTopRightBottom()
	{
		// Arrange
		var expected = new SafeAreaEdges(SafeAreaRegions.SoftInput, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.All);

		// Act & Assert
		AssertSetsSafeAreaEdges(element => element.SafeAreaEdges(SafeAreaRegions.SoftInput, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.All), expected);
	}

	void AssertSetsSafeAreaEdges(Func<TElement, TElement> setSafeAreaEdges, SafeAreaEdges expected)
	{
		TElement? actual = null;

		TestPropertiesSet(element => actual = setSafeAreaEdges(element), (Layout.SafeAreaEdgesProperty, expected));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.SafeAreaEdges, Is.EqualTo(expected));
		}
	}
}

class SafeAreaElementMarkupExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SafeAreaEdges_DerivedControl_ReturnsTheDerivedType()
	{
		// Arrange
		var grid = new DerivedSafeAreaGrid();

		// Act
		DerivedSafeAreaGrid actual = grid
			.SafeAreaEdges(SafeAreaEdges.All)
			.SafeAreaEdges(SafeAreaRegions.Container)
			.SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container)
			.SafeAreaEdges(SafeAreaRegions.SoftInput, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.All);

		// Assert
		Assert.That(actual, Is.SameAs(grid));
	}
}

class DerivedSafeAreaGrid : Grid;
class DerivedSafeAreaContentPage : ContentPage;
class DerivedSafeAreaContentView : ContentView;
class DerivedSafeAreaBorder : Border;
class DerivedSafeAreaScrollView : ScrollView;
class DerivedSafeAreaRefreshView : RefreshView;