using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(StackLayout))]
[TestFixture(typeof(VerticalStackLayout))]
[TestFixture(typeof(HorizontalStackLayout))]
[TestFixture(typeof(Grid))]
[TestFixture(typeof(FlexLayout))]
[TestFixture(typeof(AbsoluteLayout))]
[TestFixture(typeof(DerivedGrid))]
class LayoutExtensionsTests<TLayout> : BaseMarkupTestFixture<TLayout> where TLayout : Layout, new()
{
	[Test]
	public void Children_SeveralViews_AddsThemInOrder()
	{
		// Arrange
		View first = new Label(), second = new Button(), third = new BoxView();

		// Act
		var actual = Bindable.Children(first, second, third);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.Children, Is.EqualTo(new[] { first, second, third }));
		}
	}

	[Test]
	public void Children_NullEntries_SkipsThem()
	{
		// Arrange
		View first = new Label(), second = new Button();

		// Act
		Bindable.Children(null, first, null, second, null);

		// Assert
		Assert.That(Bindable.Children, Is.EqualTo(new[] { first, second }));
	}

	[Test]
	public void Children_SecondCall_AppendsToTheExistingChildren()
	{
		// Arrange
		View first = new Label(), second = new Button();
		Bindable.Children(first);

		// Act
		Bindable.Children(second);

		// Assert
		Assert.That(Bindable.Children, Is.EqualTo(new[] { first, second }));
	}
}

class LayoutExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void Children_DerivedLayout_ReturnsTheDerivedType()
	{
		// Arrange
		var layout = new DerivedGrid();

		// Act
		DerivedGrid actual = layout.Children(new Label()).Children(new Button());

		// Assert
		Assert.That(actual, Is.SameAs(layout));
		Assert.That(actual.Children, Has.Count.EqualTo(2));
	}
}

class DerivedGrid : Grid;