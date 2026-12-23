using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class GridRowsColumns : BaseMarkupTestFixture
{
	const double starsValue = 1.5;
	readonly GridLength starsLength = new(starsValue, GridUnitType.Star);

	enum Row { First, Second, Third, Fourth }
	enum Col { First, Second, Third, Fourth, Fifth }

	[Test]
	public void DefineRowsWithoutEnums()
	{
		var grid = new Grid
		{
			RowDefinitions = Rows.Define(Auto, Star, Stars(starsValue), 20)
		};

		Assert.Multiple(() =>
		{
			Assert.That(grid.RowDefinitions, Has.Count.EqualTo(4));
			Assert.That(grid.RowDefinitions[0].Height, Is.EqualTo(GridLength.Auto));
			Assert.That(grid.RowDefinitions[1].Height, Is.EqualTo(GridLength.Star));
			Assert.That(grid.RowDefinitions[2].Height, Is.EqualTo(starsLength));
			Assert.That(grid.RowDefinitions[3].Height, Is.EqualTo(new GridLength(20)));
		});
	}

	[Test]
	public void DefineRowsWithEnums()
	{
		var grid = new Grid
		{
			RowDefinitions = Rows.Define(
				(Row.First, Auto),
				(Row.Second, Star),
				(Row.Third, Stars(starsValue)),
				(Row.Fourth, 20)
			)
		};

		Assert.Multiple(() =>
		{
			Assert.That(grid.RowDefinitions, Has.Count.EqualTo(4));
			Assert.That(grid.RowDefinitions[0].Height, Is.EqualTo(GridLength.Auto));
			Assert.That(grid.RowDefinitions[1].Height, Is.EqualTo(GridLength.Star));
			Assert.That(grid.RowDefinitions[2].Height, Is.EqualTo(starsLength));
			Assert.That(grid.RowDefinitions[3].Height, Is.EqualTo(new GridLength(20)));
		});
	}

	[Test]
	public void InvalidRowEnumOrder()
	{
		Assert.Throws<ArgumentException>(
			() => Rows.Define((Row.First, 8), (Row.Third, 8)),
			"Value of row name Third is not 1. " +
			"Rows must be defined with enum names whose values form the sequence 0,1,2,...");
	}

	[Test]
	public void DefineColumnsWithoutEnums()
	{
		var grid = new Grid
		{
			ColumnDefinitions = Columns.Define(Auto, Star, Stars(starsValue), 20, 40)
		};

		Assert.Multiple(() =>
		{
			Assert.That(grid.ColumnDefinitions, Has.Count.EqualTo(5));
			Assert.That(grid.ColumnDefinitions[0].Width, Is.EqualTo(GridLength.Auto));
			Assert.That(grid.ColumnDefinitions[1].Width, Is.EqualTo(GridLength.Star));
			Assert.That(grid.ColumnDefinitions[2].Width, Is.EqualTo(starsLength));
			Assert.That(grid.ColumnDefinitions[3].Width, Is.EqualTo(new GridLength(20)));
			Assert.That(grid.ColumnDefinitions[4].Width, Is.EqualTo(new GridLength(40)));
		});
	}

	[Test]
	public void DefineColumnsWithEnums()
	{
		var grid = new Grid
		{
			ColumnDefinitions = Columns.Define(
				(Col.First, Auto),
				(Col.Second, Star),
				(Col.Third, Stars(starsValue)),
				(Col.Fourth, 20),
				(Col.Fifth, 40)
			)
		};

		Assert.Multiple(() =>
		{
			Assert.That(grid.ColumnDefinitions, Has.Count.EqualTo(5));
			Assert.That(grid.ColumnDefinitions[0].Width, Is.EqualTo(GridLength.Auto));
			Assert.That(grid.ColumnDefinitions[1].Width, Is.EqualTo(GridLength.Star));
			Assert.That(grid.ColumnDefinitions[2].Width, Is.EqualTo(starsLength));
			Assert.That(grid.ColumnDefinitions[3].Width, Is.EqualTo(new GridLength(20)));
			Assert.That(grid.ColumnDefinitions[4].Width, Is.EqualTo(new GridLength(40)));
		});
	}

	[Test]
	public void InvalidColumnEnumOrder()
	{
		Assert.Throws<ArgumentException>(
			() => Columns.Define((Col.Second, 8), (Col.First, 8)),
			"Value of column name Second is not 0. " +
			"Columns must be defined with enum names whose values form the sequence 0,1,2,...");
	}

	[Test]
	public void AllColumns() => Assert.That(All<Col>(), Is.EqualTo(5));

	[Test]
	public void LastRow() => Assert.That(Last<Row>(), Is.EqualTo(3));

	[Test]
	public void Repeat_LengthThenCount_ReturnsTheLengthThatManyTimes()
	{
		// Act
		var lengths = Repeat(40, 3);

		// Assert
		Assert.That(lengths, Is.EqualTo(new GridLength[] { 40, 40, 40 }));
	}

	[Test]
	public void Repeat_ZeroTimes_ReturnsNoLengths()
	{
		// Act
		var lengths = Repeat(Star, 0);

		// Assert
		Assert.That(lengths, Is.Empty);
	}

	[Test]
	public void Repeat_NegativeCount_ThrowsArgumentOutOfRangeException()
	{
		// Act & Assert
		var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Repeat(Star, -1));

		// Assert
		Assert.That(exception.ParamName, Is.EqualTo("count"));
	}
}

[TestFixture(typeof(ByteRow))]
[TestFixture(typeof(SByteRow))]
[TestFixture(typeof(ShortRow))]
[TestFixture(typeof(UShortRow))]
[TestFixture(typeof(IntRow))]
[TestFixture(typeof(UIntRow))]
[TestFixture(typeof(LongRow))]
[TestFixture(typeof(ULongRow))]
class AllAndLastTests<TRow> where TRow : struct, Enum
{
	[Test]
	public void AllAndLast_EveryUnderlyingType_ReturnSpanAndIndex()
	{
		// Act
		var span = All<TRow>();
		var index = Last<TRow>();

		// Assert
		Assert.That((span, index), Is.EqualTo((3, 2)));
	}
}

enum ByteRow : byte { First, Second, Third }

enum SByteRow : sbyte { First, Second, Third }

enum ShortRow : short { First, Second, Third }

enum UShortRow : ushort { First, Second, Third }

enum IntRow { First, Second, Third }

enum UIntRow : uint { First, Second, Third }

enum LongRow : long { First, Second, Third }

enum ULongRow : ulong { First, Second, Third }