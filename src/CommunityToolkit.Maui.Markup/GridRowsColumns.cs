using System.Globalization;
namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Grid Rows and Column Extensions
/// </summary>
public static class GridRowsColumns
{
	/// <summary>
	/// GridLength.Auto
	/// </summary>
	public static GridLength Auto => GridLength.Auto;

	/// <summary>
	/// GridLength.Star
	/// </summary>
	public static GridLength Star => GridLength.Star;

	/// <summary>
	/// new GridLength(value, GridUnitType.Star)
	/// </summary>
	/// <param name="value"></param>
	/// <returns></returns>
	public static GridLength Stars(double value) => new(value, GridUnitType.Star);

	/// <summary>Gets the same row height or column width several times, for rows or columns that are all alike.</summary>
	/// <remarks>
	/// For equal rows: <c>.RowDefinitions(Repeat(Star, 4))</c>. Next to other heights, spread it: <c>.RowDefinitions([.. Repeat(Auto, items.Count), Star])</c>.
	/// The length comes first: <c>Repeat(40, 3)</c> is three rows of 40.
	/// </remarks>
	/// <param name="length">The height or width: <see cref="Auto"/>, <see cref="Star"/>, <see cref="Stars(double)"/> or a number.</param>
	/// <param name="count">How many times to repeat it. With 0, the result is empty.</param>
	/// <returns>The lengths, one for each row or column.</returns>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
	public static GridLength[] Repeat(GridLength length, int count) => [.. Enumerable.Repeat(length, count)];

	/// <summary>Gets the span that covers every row or column named in <typeparamref name="TEnum"/>: the value of its last name plus one.</summary>
	/// <remarks>Use it with <c>RowSpan</c> and <c>ColumnSpan</c>: <c>.ColumnSpan(All&lt;Column&gt;())</c>.</remarks>
	/// <typeparam name="TEnum">The enum that names the rows or columns, with the values 0, 1, 2 and so on.</typeparam>
	/// <returns>The value of the last name plus one.</returns>
	public static int All<TEnum>() where TEnum : struct, Enum => Last<TEnum>() + 1;

	/// <summary>Gets the index of the last row or column named in <typeparamref name="TEnum"/>.</summary>
	/// <remarks>Use it with <c>Row</c> and <c>Column</c>: <c>.Row(Last&lt;Row&gt;())</c>.</remarks>
	/// <typeparam name="TEnum">The enum that names the rows or columns, with the values 0, 1, 2 and so on.</typeparam>
	/// <returns>The value of the last name.</returns>
	public static int Last<TEnum>() where TEnum : struct, Enum => Enum.GetValues<TEnum>()[^1].ToInt();

	static int ToInt(this Enum enumValue) => Convert.ToInt32(enumValue, CultureInfo.InvariantCulture);

	/// <summary>
	/// Grid Columns
	/// </summary>
	public static class Columns
	{
		/// <summary>
		/// Define Columns
		/// </summary>
		/// <param name="widths"></param>
		/// <returns></returns>
		public static ColumnDefinitionCollection Define(params ReadOnlySpan<GridLength> widths)
		{
			var columnDefinitions = new ColumnDefinitionCollection();

			foreach (var width in widths)
			{
				columnDefinitions.Add(new ColumnDefinition { Width = width });
			}

			return columnDefinitions;
		}

		/// <summary>
		/// Define Columns
		/// </summary>
		/// <typeparam name="TEnum"></typeparam>
		/// <param name="columns"></param>
		/// <returns></returns>
		/// <exception cref="ArgumentException"></exception>
		public static ColumnDefinitionCollection Define<TEnum>(params ReadOnlySpan<(TEnum Name, GridLength Width)> columns) where TEnum : Enum
		{
			var columnDefinitions = new ColumnDefinitionCollection();

			for (var i = 0; i < columns.Length; i++)
			{
				if (i != columns[i].Name.ToInt())
				{
					throw new ArgumentException(
						$"Value of column name {columns[i].Name} is not {i}. " +
						"Columns must be defined with enum names whose values form the sequence 0,1,2,...");
				}

				columnDefinitions.Add(new ColumnDefinition { Width = columns[i].Width });
			}

			return columnDefinitions;
		}
	}

	/// <summary>
	/// Grid Rows
	/// </summary>
	public static class Rows
	{
		/// <summary>
		/// Define Grid Rows
		/// </summary>
		/// <param name="heights"></param>
		/// <returns></returns>
		public static RowDefinitionCollection Define(params ReadOnlySpan<GridLength> heights)
		{
			var rowDefinitions = new RowDefinitionCollection();

			foreach (var height in heights)
			{
				rowDefinitions.Add(new RowDefinition { Height = height });
			}

			return rowDefinitions;
		}

		/// <summary>
		/// Define Grid Row
		/// </summary>
		/// <typeparam name="TEnum"></typeparam>
		/// <param name="rows"></param>
		/// <returns></returns>
		/// <exception cref="ArgumentException"></exception>
		public static RowDefinitionCollection Define<TEnum>(params ReadOnlySpan<(TEnum Name, GridLength Height)> rows) where TEnum : Enum
		{
			var rowDefinitions = new RowDefinitionCollection();
			for (var i = 0; i < rows.Length; i++)
			{
				if (i != rows[i].Name.ToInt())
				{
					throw new ArgumentException(
						$"Value of row name {rows[i].Name} is not {i}. " +
						"Rows must be defined with enum names whose values form the sequence 0,1,2,...");
				}

				rowDefinitions.Add(new RowDefinition { Height = rows[i].Height });
			}
			return rowDefinitions;
		}
	}
}