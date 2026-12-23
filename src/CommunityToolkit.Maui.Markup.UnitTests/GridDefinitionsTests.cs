using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class GridDefinitionsTests : BaseMarkupTestFixture<Grid>
{
	enum Row { Header, Body }

	enum Column { Label, Input }

	[Test]
	public void RowDefinitions_Heights_ReplaceTheExistingRows()
	{
		// Arrange
		Bindable.RowDefinitions(10, 20, 30);

		// Act
		var actual = Bindable.RowDefinitions(Auto, 40, Stars(2));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(GetHeights(Bindable), Is.EqualTo(new[] { Auto, 40, Stars(2) }));
		}
	}

	[Test]
	public void ColumnDefinitions_Widths_ReplaceTheExistingColumns()
	{
		// Arrange
		Bindable.ColumnDefinitions(10, 20, 30);

		// Act
		var actual = Bindable.ColumnDefinitions(Auto, 40, Stars(2));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(GetWidths(Bindable), Is.EqualTo(new[] { Auto, 40, Stars(2) }));
		}
	}

	[Test]
	public void Definitions_NamedRowsAndColumns_ReplaceTheExistingOnes()
	{
		// Arrange
		Bindable.RowDefinitions(10, 20, 30).ColumnDefinitions(10, 20, 30);

		// Act
		var actual = Bindable.RowDefinitions((Row.Header, Auto), (Row.Body, Star)).ColumnDefinitions((Column.Label, 80), (Column.Input, Star));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(Bindable), Is.EqualTo(new[] { Auto, Star }));
			Assert.That(GetWidths(Bindable), Is.EqualTo(new[] { 80, Star }));
			Assert.That(actual, Is.SameAs(Bindable));
		}
	}

	[Test]
	public void Definitions_NamesOutOfOrder_ThrowAndKeepTheOldDefinitions()
	{
		// Arrange
		Bindable.RowDefinitions(5).ColumnDefinitions(6);

		// Act & Assert
		Assert.Throws<ArgumentException>(() => Bindable.RowDefinitions((Row.Body, Star), (Row.Header, Auto)));
		Assert.Throws<ArgumentException>(() => Bindable.ColumnDefinitions((Column.Input, Star), (Column.Label, Auto)));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(Bindable), Is.EqualTo(new GridLength[] { 5 }));
			Assert.That(GetWidths(Bindable), Is.EqualTo(new GridLength[] { 6 }));
		}
	}

	[TestCase("en-US")]
	[TestCase("tr-TR")]
	[TestCase("de-DE")]
	public void Definitions_Text_IsReadTheSameInEveryCulture(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new(cultureName);
		Bindable.RowDefinitions(10, 20, 30, 40, 50).ColumnDefinitions(10, 20, 30, 40, 50);

		// Act
		var actual = Bindable.RowDefinitions(" auto ,2.5*,100.5,*").ColumnDefinitions("AUTO,2.5*,100.5,*");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(Bindable), Is.EqualTo(new[] { Auto, Stars(2.5), 100.5, Star }));
			Assert.That(GetWidths(Bindable), Is.EqualTo(new[] { Auto, Stars(2.5), 100.5, Star }));
			Assert.That(actual, Is.SameAs(Bindable));
		}
	}

	[Test]
	public void Definitions_EmptyText_SetNoDefinitions()
	{
		// Arrange
		Bindable.RowDefinitions(5).ColumnDefinitions(6);

		// Act
		Bindable.RowDefinitions("").ColumnDefinitions("");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.RowDefinitions, Is.Empty);
			Assert.That(Bindable.ColumnDefinitions, Is.Empty);
		}
	}

	[Test]
	public void Definitions_NoLengths_SetNoDefinitions()
	{
		// Arrange
		Bindable.RowDefinitions(5).ColumnDefinitions(6);

		// Act
		Bindable.RowDefinitions().ColumnDefinitions();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.RowDefinitions, Is.Empty);
			Assert.That(Bindable.ColumnDefinitions, Is.Empty);
		}
	}

	[Test]
	public void Definitions_RepeatedLength_SetsEqualRowsAndColumns()
	{
		// Act
		Bindable.RowDefinitions(Repeat(Star, 4)).ColumnDefinitions(Repeat(40, 3));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(Bindable), Is.EqualTo(new[] { Star, Star, Star, Star }));
			Assert.That(GetWidths(Bindable), Is.EqualTo(new GridLength[] { 40, 40, 40 }));
		}
	}

	[TestCase(0)]
	[TestCase(2)]
	public void Definitions_RepeatedLengthNextToAnother_SetBoth(int count)
	{
		// Arrange
		List<GridLength> expected = [.. Enumerable.Repeat(Auto, count), Star];

		// Act
		Bindable.RowDefinitions([.. Repeat(Auto, count), Star]).ColumnDefinitions([.. Repeat(Auto, count), Star]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(Bindable), Is.EqualTo(expected));
			Assert.That(GetWidths(Bindable), Is.EqualTo(expected));
		}
	}

	[TestCase("Auto *", typeof(FormatException))]
	[TestCase("Auto,", typeof(FormatException))]
	[TestCase("abc", typeof(FormatException))]
	[TestCase("-5", typeof(ArgumentException))]
	public void Definitions_BadText_ThrowsTheDocumentedException(string text, Type exceptionType)
	{
		// Act & Assert
		Assert.Throws(exceptionType, () => Bindable.RowDefinitions(text));
		Assert.Throws(exceptionType, () => Bindable.ColumnDefinitions(text));
	}

	[Test]
	public void Definitions_Null_ThrowsAndKeepsTheOldDefinitions()
	{
		// Arrange
		Bindable.RowDefinitions(5).ColumnDefinitions(6);
		RowDefinitionCollection? noRows = null;
		ColumnDefinitionCollection? noColumns = null;
		string? noText = null;

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.RowDefinitions(noText!));
		Assert.Throws<ArgumentNullException>(() => Bindable.RowDefinitions(noRows!));
		Assert.Throws<ArgumentNullException>(() => Bindable.ColumnDefinitions(noText!));
		Assert.Throws<ArgumentNullException>(() => Bindable.ColumnDefinitions(noColumns!));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(Bindable), Is.EqualTo(new GridLength[] { 5 }));
			Assert.That(GetWidths(Bindable), Is.EqualTo(new GridLength[] { 6 }));
		}
	}

	[Test]
	public void Definitions_Collection_IsKeptAndNotCopied()
	{
		// Arrange
		var rows = Rows.Define(Auto);
		var columns = Columns.Define(Star);
		Bindable.RowDefinitions(10, 20).ColumnDefinitions(10, 20);

		// Act
		var actual = Bindable.RowDefinitions(rows).ColumnDefinitions(columns);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.RowDefinitions, Is.SameAs(rows));
			Assert.That(Bindable.ColumnDefinitions, Is.SameAs(columns));
			Assert.That(actual, Is.SameAs(Bindable));
		}
	}

	[Test]
	public void Spacing_SetsRowAndColumnSpacing()
		=> TestPropertiesSet(g => g.Spacing(2.5), (Grid.RowSpacingProperty, 1d, 2.5), (Grid.ColumnSpacingProperty, 1d, 2.5));

	[Test]
	public void SupportDerivedFromGrid()
	{
		// Act
		DerivedFormGrid actual = new DerivedFormGrid()
			.RowDefinitions(Auto)
			.RowDefinitions((Row.Header, Auto))
			.RowDefinitions("Auto")
			.RowDefinitions(Rows.Define(Auto))
			.ColumnDefinitions(Auto)
			.ColumnDefinitions((Column.Label, Auto))
			.ColumnDefinitions("Auto")
			.ColumnDefinitions(Columns.Define(Auto, Star))
			.RowSpacing(1)
			.ColumnSpacing(2)
			.Spacing(3)
			.Children(
				new Label().Row(0).Column(0),
				new Entry().Row(0).Column(1));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(actual), Is.EqualTo(new[] { Auto }));
			Assert.That(GetWidths(actual), Is.EqualTo(new[] { Auto, Star }));
			Assert.That(actual.Children, Has.Count.EqualTo(2));
		}
	}

	[Test]
	public void Constructor_OfAGridSubclass_CallsTheMethodsOnThis()
	{
		// Act
		var grid = new FormGrid();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetHeights(grid), Is.EqualTo(new[] { Auto, Star }));
			Assert.That(GetWidths(grid), Is.EqualTo(new[] { Star }));
			Assert.That((grid.RowSpacing, grid.ColumnSpacing), Is.EqualTo((4d, 4d)));
		}
	}

	static GridLength[] GetHeights(Grid grid) => [.. grid.RowDefinitions.Select(static row => row.Height)];

	static GridLength[] GetWidths(Grid grid) => [.. grid.ColumnDefinitions.Select(static column => column.Width)];

	sealed class DerivedFormGrid : Grid;

	sealed class FormGrid : Grid
	{
		public FormGrid() => this.RowDefinitions(Auto, Star).ColumnDefinitions(Star).Spacing(4);
	}
}