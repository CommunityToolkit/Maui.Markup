using System.Globalization;
namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Grid Extensions
/// </summary>
public static partial class GridExtensions
{
	/// <summary>Sets the row heights of the grid. Replaces the rows it already has.</summary>
	/// <remarks>Inside a <see cref="Grid"/> subclass, call it as <c>this.RowDefinitions(...)</c>.</remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <param name="grid">The grid that gets the rows.</param>
	/// <param name="heights">One height for each row: <see cref="GridRowsColumns.Auto"/>, <see cref="GridRowsColumns.Star"/>, <see cref="GridRowsColumns.Stars(double)"/> or a number. To pass a list, spread it: <c>[.. heights]</c>. Without heights, the grid has no row definitions.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	public static TGrid RowDefinitions<TGrid>(this TGrid grid, params ReadOnlySpan<GridLength> heights) where TGrid : Grid
	{
		grid.RowDefinitions = GridRowsColumns.Rows.Define(heights);
		return grid;
	}

	/// <summary>Sets the rows of the grid, each with a name and a height. Replaces the rows it already has.</summary>
	/// <remarks>Place a view with the same names: <c>.Row(Row.Header)</c>. Inside a <see cref="Grid"/> subclass, call it as <c>this.RowDefinitions(...)</c>.</remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <typeparam name="TRow">The enum that names the rows.</typeparam>
	/// <param name="grid">The grid that gets the rows.</param>
	/// <param name="rows">The name and height of each row, in the order of the enum: <c>(Row.Header, Auto), (Row.Body, Star)</c>. The values of the names must be 0, 1, 2 and so on.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	/// <exception cref="ArgumentException">The values of the names aren't 0, 1, 2 and so on, in this order.</exception>
	public static TGrid RowDefinitions<TGrid, TRow>(this TGrid grid, params ReadOnlySpan<(TRow Name, GridLength Height)> rows) where TGrid : Grid where TRow : Enum
	{
		grid.RowDefinitions = GridRowsColumns.Rows.Define(rows);
		return grid;
	}

	/// <summary>Sets the row heights of the grid from the text that XAML uses, such as <c>"Auto,*,2*"</c>. Replaces the rows it already has.</summary>
	/// <remarks>
	/// A number in the text always has a decimal point, in every culture, and a comma always separates two rows. Don't build the text from numbers: <c>$"{height},*"</c> writes a decimal comma in some cultures. Pass the numbers instead: <c>.RowDefinitions(height, Star)</c>.
	/// Pass the text on its own. Next to other heights, .NET MAUI reads each text as one height, so <c>"100,*"</c> becomes <c>100*</c>.
	/// </remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <param name="grid">The grid that gets the rows.</param>
	/// <param name="heights">The heights, separated by commas: <c>Auto</c>, <c>*</c>, <c>2*</c> or a number. An empty text sets no row definitions.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="heights"/> is null.</exception>
	/// <exception cref="FormatException">A height in the text isn't <c>Auto</c>, a star value or a number.</exception>
	/// <exception cref="ArgumentException">A height in the text is negative.</exception>
	public static TGrid RowDefinitions<TGrid>(this TGrid grid, string heights) where TGrid : Grid
	{
		ArgumentNullException.ThrowIfNull(heights);

		grid.RowDefinitions = (RowDefinitionCollection?)new RowDefinitionCollectionTypeConverter().ConvertFrom(null, CultureInfo.InvariantCulture, heights);
		return grid;
	}

	/// <summary>Sets <see cref="Grid.RowDefinitions"/> to this collection.</summary>
	/// <remarks>The grid keeps the collection itself, not a copy. Give each grid its own, because a row that is added to a shared collection appears in every grid that uses it.</remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <param name="grid">The grid that gets the rows.</param>
	/// <param name="rowDefinitions">The rows.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="rowDefinitions"/> is null.</exception>
	public static TGrid RowDefinitions<TGrid>(this TGrid grid, RowDefinitionCollection rowDefinitions) where TGrid : Grid
	{
		// .NET MAUI logs a warning for a null collection and keeps the old rows
		ArgumentNullException.ThrowIfNull(rowDefinitions);

		grid.RowDefinitions = rowDefinitions;
		return grid;
	}

	/// <summary>Sets the column widths of the grid. Replaces the columns it already has.</summary>
	/// <remarks>Inside a <see cref="Grid"/> subclass, call it as <c>this.ColumnDefinitions(...)</c>.</remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <param name="grid">The grid that gets the columns.</param>
	/// <param name="widths">One width for each column: <see cref="GridRowsColumns.Auto"/>, <see cref="GridRowsColumns.Star"/>, <see cref="GridRowsColumns.Stars(double)"/> or a number. To pass a list, spread it: <c>[.. widths]</c>. Without widths, the grid has no column definitions.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	public static TGrid ColumnDefinitions<TGrid>(this TGrid grid, params ReadOnlySpan<GridLength> widths) where TGrid : Grid
	{
		grid.ColumnDefinitions = GridRowsColumns.Columns.Define(widths);
		return grid;
	}

	/// <summary>Sets the columns of the grid, each with a name and a width. Replaces the columns it already has.</summary>
	/// <remarks>Place a view with the same names: <c>.Column(Column.Label)</c>. Inside a <see cref="Grid"/> subclass, call it as <c>this.ColumnDefinitions(...)</c>.</remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <typeparam name="TColumn">The enum that names the columns.</typeparam>
	/// <param name="grid">The grid that gets the columns.</param>
	/// <param name="columns">The name and width of each column, in the order of the enum: <c>(Column.Label, Auto), (Column.Input, Star)</c>. The values of the names must be 0, 1, 2 and so on.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	/// <exception cref="ArgumentException">The values of the names aren't 0, 1, 2 and so on, in this order.</exception>
	public static TGrid ColumnDefinitions<TGrid, TColumn>(this TGrid grid, params ReadOnlySpan<(TColumn Name, GridLength Width)> columns) where TGrid : Grid where TColumn : Enum
	{
		grid.ColumnDefinitions = GridRowsColumns.Columns.Define(columns);
		return grid;
	}

	/// <summary>Sets the column widths of the grid from the text that XAML uses, such as <c>"100,*"</c>. Replaces the columns it already has.</summary>
	/// <remarks>
	/// A number in the text always has a decimal point, in every culture, and a comma always separates two columns. Don't build the text from numbers: <c>$"{width},*"</c> writes a decimal comma in some cultures. Pass the numbers instead: <c>.ColumnDefinitions(width, Star)</c>.
	/// Pass the text on its own. Next to other widths, .NET MAUI reads each text as one width, so <c>"100,*"</c> becomes <c>100*</c>.
	/// </remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <param name="grid">The grid that gets the columns.</param>
	/// <param name="widths">The widths, separated by commas: <c>Auto</c>, <c>*</c>, <c>2*</c> or a number. An empty text sets no column definitions.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="widths"/> is null.</exception>
	/// <exception cref="FormatException">A width in the text isn't <c>Auto</c>, a star value or a number.</exception>
	/// <exception cref="ArgumentException">A width in the text is negative.</exception>
	public static TGrid ColumnDefinitions<TGrid>(this TGrid grid, string widths) where TGrid : Grid
	{
		ArgumentNullException.ThrowIfNull(widths);

		grid.ColumnDefinitions = (ColumnDefinitionCollection?)new ColumnDefinitionCollectionTypeConverter().ConvertFrom(null, CultureInfo.InvariantCulture, widths);
		return grid;
	}

	/// <summary>Sets <see cref="Grid.ColumnDefinitions"/> to this collection.</summary>
	/// <remarks>The grid keeps the collection itself, not a copy. Give each grid its own, because a change to a shared collection appears in every grid that uses it.</remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <param name="grid">The grid that gets the columns.</param>
	/// <param name="columnDefinitions">The columns.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="columnDefinitions"/> is null.</exception>
	public static TGrid ColumnDefinitions<TGrid>(this TGrid grid, ColumnDefinitionCollection columnDefinitions) where TGrid : Grid
	{
		// .NET MAUI logs a warning for a null collection and keeps the old columns
		ArgumentNullException.ThrowIfNull(columnDefinitions);

		grid.ColumnDefinitions = columnDefinitions;
		return grid;
	}

	/// <summary>Sets the space between rows and the space between columns to the same value.</summary>
	/// <remarks>For two different values, use <c>RowSpacing</c> and <c>ColumnSpacing</c>. Inside a <see cref="Grid"/> subclass, call it as <c>this.Spacing(...)</c>.</remarks>
	/// <typeparam name="TGrid">The type of the <paramref name="grid"/>.</typeparam>
	/// <param name="grid">The grid to change.</param>
	/// <param name="spacing">The value for <see cref="Grid.RowSpacing"/> and <see cref="Grid.ColumnSpacing"/>.</param>
	/// <returns>The same <paramref name="grid"/>.</returns>
	public static TGrid Spacing<TGrid>(this TGrid grid, double spacing) where TGrid : Grid
	{
		grid.RowSpacing = spacing;
		grid.ColumnSpacing = spacing;

		return grid;
	}

	/// <summary>
	/// Set Row
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="row"></param>
	/// <returns>View with row set</returns>
	public static TBindable Row<TBindable>(this TBindable bindable, int row) where TBindable : BindableObject
	{
		bindable.SetValue(Grid.RowProperty, row);
		return bindable;
	}

	/// <summary>
	/// Set Row
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="row"></param>
	/// <param name="span"></param>
	/// <returns>View with row set</returns>
	public static TBindable Row<TBindable>(this TBindable bindable, int row, int span) where TBindable : BindableObject
	{
		bindable.SetValue(Grid.RowProperty, row);
		bindable.SetValue(Grid.RowSpanProperty, span);

		return bindable;
	}

	/// <summary>
	/// Set Row Span
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="span"></param>
	/// <returns>View with row span set</returns>
	public static TBindable RowSpan<TBindable>(this TBindable bindable, int span) where TBindable : BindableObject
	{
		bindable.SetValue(Grid.RowSpanProperty, span);
		return bindable;
	}

	/// <summary>
	/// Set Column
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="column"></param>
	/// <returns>View with Column set</returns>
	public static TBindable Column<TBindable>(this TBindable bindable, int column) where TBindable : BindableObject
	{
		bindable.SetValue(Grid.ColumnProperty, column);
		return bindable;
	}

	/// <summary>
	/// Set Column 
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="column"></param>
	/// <param name="span"></param>
	/// <returns>View with Column set</returns>
	public static TBindable Column<TBindable>(this TBindable bindable, int column, int span) where TBindable : BindableObject
	{
		bindable.SetValue(Grid.ColumnProperty, column);
		bindable.SetValue(Grid.ColumnSpanProperty, span);

		return bindable;
	}

	/// <summary>
	/// Set Column Span
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="span"></param>
	/// <returns>View with ColumnSpan set</returns>
	public static TBindable ColumnSpan<TBindable>(this TBindable bindable, int span) where TBindable : BindableObject
	{
		bindable.SetValue(Grid.ColumnSpanProperty, span);
		return bindable;
	}

	/// <summary>
	/// Set Row
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <typeparam name="TRow"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="row"></param>
	/// <returns>View with Row set</returns>
	public static TBindable Row<TBindable, TRow>(this TBindable bindable, TRow row) where TBindable : BindableObject where TRow : Enum
	{
		int rowIndex = row.ToInt();
		bindable.SetValue(Grid.RowProperty, rowIndex);

		return bindable;
	}

	/// <summary>
	/// Set Row
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <typeparam name="TRow"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="first"></param>
	/// <param name="last"></param>
	/// <returns>View with Row set</returns>
	public static TBindable Row<TBindable, TRow>(this TBindable bindable, TRow first, TRow last) where TBindable : BindableObject where TRow : Enum
	{
		int rowIndex = first.ToInt();
		int span = last.ToInt() - rowIndex + 1;

		bindable.SetValue(Grid.RowProperty, rowIndex);
		bindable.SetValue(Grid.RowSpanProperty, span);

		return bindable;
	}

	/// <summary>
	/// Set Column
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <typeparam name="TColumn"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="column"></param>
	/// <returns>View with Column set</returns>
	public static TBindable Column<TBindable, TColumn>(this TBindable bindable, TColumn column) where TBindable : BindableObject where TColumn : Enum
	{
		int columnIndex = column.ToInt();
		bindable.SetValue(Grid.ColumnProperty, columnIndex);

		return bindable;
	}

	/// <summary>
	/// Set Column
	/// </summary>
	/// <typeparam name="TBindable"></typeparam>
	/// <typeparam name="TColumn"></typeparam>
	/// <param name="bindable"></param>
	/// <param name="first"></param>
	/// <param name="last"></param>
	/// <returns>Vie with Column set</returns>
	public static TBindable Column<TBindable, TColumn>(this TBindable bindable, TColumn first, TColumn last) where TBindable : BindableObject where TColumn : Enum
	{
		int columnIndex = first.ToInt();
		bindable.SetValue(Grid.ColumnProperty, columnIndex);

		int span = last.ToInt() + 1 - columnIndex;
		bindable.SetValue(Grid.ColumnSpanProperty, span);

		return bindable;
	}

	static int ToInt(this Enum enumValue) => Convert.ToInt32(enumValue, CultureInfo.InvariantCulture);
}