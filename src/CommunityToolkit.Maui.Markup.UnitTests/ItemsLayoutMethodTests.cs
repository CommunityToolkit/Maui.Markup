using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ItemsLayoutMethodTests : BaseMarkupTestFixture
{
	[TestCase("en-US")]
	[TestCase("tr-TR")]
	public void LayoutMethods_MatchWhatXamlsConvertersCreate(string culture)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = new(culture);
		var listConverter = new ItemsLayoutTypeConverter();
		var carouselConverter = new CarouselLayoutTypeConverter();

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			AssertSame(new CollectionView().VerticalList().ItemsLayout, listConverter.ConvertFrom("VerticalList"));
			AssertSame(new CollectionView().HorizontalList().ItemsLayout, listConverter.ConvertFrom("HorizontalList"));
			AssertSame(new CollectionView().VerticalGrid(2).ItemsLayout, listConverter.ConvertFrom("VerticalGrid, 2"));
			AssertSame(new CollectionView().HorizontalGrid(3).ItemsLayout, listConverter.ConvertFrom("HorizontalGrid, 3"));
			AssertSame(new CarouselView().VerticalList().ItemsLayout, carouselConverter.ConvertFrom("VerticalList"));
			AssertSame(new CarouselView().HorizontalList().ItemsLayout, carouselConverter.ConvertFrom("HorizontalList"));
		}

		static void AssertSame(IItemsLayout actual, object? expected)
		{
			var actualLayout = (ItemsLayout)actual;
			var expectedLayout = (ItemsLayout)expected!;
			Assert.That((actualLayout.GetType(), actualLayout.Orientation, actualLayout.SnapPointsType, actualLayout.SnapPointsAlignment, (actualLayout as GridItemsLayout)?.Span),
				Is.EqualTo((expectedLayout.GetType(), expectedLayout.Orientation, expectedLayout.SnapPointsType, expectedLayout.SnapPointsAlignment, (expectedLayout as GridItemsLayout)?.Span)));
		}
	}

	[Test]
	public void LayoutMethods_SetSpacingAndCreateANewLayoutEachTime()
	{
		// Act
		var list = (LinearItemsLayout)new CollectionView().VerticalList(itemSpacing: 1.5).ItemsLayout;
		var secondList = (LinearItemsLayout)new CollectionView().VerticalList(itemSpacing: 1.5).ItemsLayout;
		var grid = (GridItemsLayout)new CollectionView().VerticalGrid(span: 2, verticalItemSpacing: 8, horizontalItemSpacing: 4).ItemsLayout;
		var carouselLayout = new CarouselView().HorizontalList(itemSpacing: 20).ItemsLayout;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(list.ItemSpacing, Is.EqualTo(1.5));
			Assert.That(list, Is.Not.SameAs(secondList));
			Assert.That((grid.Span, grid.VerticalItemSpacing, grid.HorizontalItemSpacing), Is.EqualTo((2, 8d, 4d)));
			Assert.That(carouselLayout.ItemSpacing, Is.EqualTo(20));
		}
	}

	[Test]
	public void Grid_OneItemSpacing_SpacesRowsAndColumns()
	{
		// Act
		var verticalGrid = (GridItemsLayout)new CollectionView().VerticalGrid(2, 8).ItemsLayout;
		var horizontalGrid = (GridItemsLayout)new CollectionView().HorizontalGrid(3, itemSpacing: 4).ItemsLayout;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((verticalGrid.Span, verticalGrid.VerticalItemSpacing, verticalGrid.HorizontalItemSpacing), Is.EqualTo((2, 8d, 8d)));
			Assert.That((horizontalGrid.Span, horizontalGrid.VerticalItemSpacing, horizontalGrid.HorizontalItemSpacing), Is.EqualTo((3, 4d, 4d)));
		}
	}

	[Test]
	public void ItemsLayout_ListAndCarousel_SetTheGivenLayout()
	{
		// Arrange
		var gridLayout = new GridItemsLayout(2, ItemsLayoutOrientation.Vertical);
		var carouselLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical);

		// Act
		var collectionView = new CollectionView().ItemsLayout(gridLayout);
		var carouselView = new CarouselView().ItemsLayout(carouselLayout);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(collectionView.ItemsLayout, Is.SameAs(gridLayout));
			Assert.That(carouselView.ItemsLayout, Is.SameAs(carouselLayout));
		}
	}

	[Test]
	public void ItemsLayout_Null_ThrowsArgumentNullException()
	{
		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(static () => new CollectionView().ItemsLayout(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("itemsLayout"));
			Assert.That(static () => new CarouselView().ItemsLayout(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("itemsLayout"));
		}
	}

	[Test]
	public void LayoutMethods_ValuesThatMauiRejects_AreIgnored()
	{
		// Act
		var grid = (GridItemsLayout)new CollectionView().VerticalGrid(0, -1, -1).ItemsLayout;
		var list = (LinearItemsLayout)new CollectionView().VerticalList(-1).ItemsLayout;

		// Assert
		Assert.That((grid.Span, grid.VerticalItemSpacing, grid.HorizontalItemSpacing, list.ItemSpacing), Is.EqualTo((1, 0d, 0d, 0d)));
	}
}