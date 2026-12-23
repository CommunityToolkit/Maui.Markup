using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

[assembly: CommunityToolkit.Maui.Markup.GenerateMarkupExtensions(typeof(CommunityToolkit.Maui.Markup.UnitTests.OptedInSafeAreaView))]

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
[TestFixture(typeof(OptedInSafeAreaView))]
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

		TestPropertiesSet(element => actual = setSafeAreaEdges(element), (Bindable is OptedInSafeAreaView ? OptedInSafeAreaView.SafeAreaEdgesProperty : Layout.SafeAreaEdgesProperty, expected));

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

	[Test]
	public void SafeAreaEdges_ControlThatIsNotOptedIn_NamesTheAttributeToAdd()
	{
		// Arrange
		var view = new NotOptedInSafeAreaView();

		// Act & Assert
		var exception = Assert.Throws<NotSupportedException>(() => view.SafeAreaEdges(SafeAreaEdges.All));
		Assert.That(exception?.Message, Is.EqualTo($"Markup's setters don't know the SafeAreaEdges property of {typeof(NotOptedInSafeAreaView)}. If the control declares a public SafeAreaEdgesProperty, add [assembly: GenerateMarkupExtensions(typeof(CommunityToolkit.Maui.Markup.UnitTests.NotOptedInSafeAreaView))] to the project that calls this method, and restart the app."));
	}
}

class DerivedSafeAreaGrid : Grid;
class DerivedSafeAreaContentPage : ContentPage;
class DerivedSafeAreaContentView : ContentView;
class DerivedSafeAreaBorder : Border;
class DerivedSafeAreaScrollView : ScrollView;
class DerivedSafeAreaRefreshView : RefreshView;

public class OptedInSafeAreaView : View, ISafeAreaElement
{
	public static readonly BindableProperty SafeAreaEdgesProperty = BindableProperty.Create(nameof(SafeAreaEdges), typeof(SafeAreaEdges), typeof(OptedInSafeAreaView), SafeAreaEdges.None);

	public SafeAreaEdges SafeAreaEdges
	{
		get => (SafeAreaEdges)GetValue(SafeAreaEdgesProperty);
		set => SetValue(SafeAreaEdgesProperty, value);
	}
}

class NotOptedInSafeAreaView : View, ISafeAreaElement
{
	public SafeAreaEdges SafeAreaEdges { get; set; }
}