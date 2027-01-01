using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="DatePicker"/>.</summary>
public static partial class DatePickerExtensions
{
	// The lower priority lets null, default and new(2026, 1, 2) pick the DateTime? method instead of being ambiguous

	/// <summary>Sets <see cref="DatePicker.Date"/>.</summary>
	/// <remarks>A date outside <see cref="DatePicker.MinimumDate"/> to <see cref="DatePicker.MaximumDate"/> is moved to the nearest one.</remarks>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="date">The selected date, or <see langword="null"/> for no date.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	[OverloadResolutionPriority(-1)]
	public static TDatePicker Date<TDatePicker>(this TDatePicker datePicker, DateOnly? date)
		where TDatePicker : DatePicker
		=> datePicker.Date(date?.ToDateTime(TimeOnly.MinValue));

	/// <summary>Sets <see cref="DatePicker.MinimumDate"/>.</summary>
	/// <remarks>.NET MAUI ignores a date after <see cref="DatePicker.MaximumDate"/>. It moves an earlier <see cref="DatePicker.Date"/> to the minimum, which stops a one-way binding, so set the minimum before binding the date. Use <c>Range</c> to set both limits.</remarks>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="minimumDate">The earliest date that the user can select, or <see langword="null"/> for no limit.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	[OverloadResolutionPriority(-1)]
	public static TDatePicker MinimumDate<TDatePicker>(this TDatePicker datePicker, DateOnly? minimumDate)
		where TDatePicker : DatePicker
		=> datePicker.MinimumDate(minimumDate?.ToDateTime(TimeOnly.MinValue));

	/// <summary>Sets <see cref="DatePicker.MaximumDate"/>.</summary>
	/// <remarks>.NET MAUI ignores a date before <see cref="DatePicker.MinimumDate"/>. It moves a later <see cref="DatePicker.Date"/> to the maximum, which stops a one-way binding, so set the maximum before binding the date. Use <c>Range</c> to set both limits.</remarks>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="maximumDate">The latest date that the user can select, or <see langword="null"/> for no limit.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	[OverloadResolutionPriority(-1)]
	public static TDatePicker MaximumDate<TDatePicker>(this TDatePicker datePicker, DateOnly? maximumDate)
		where TDatePicker : DatePicker
		=> datePicker.MaximumDate(maximumDate?.ToDateTime(TimeOnly.MinValue));

	/// <summary>Sets <see cref="DatePicker.MinimumDate"/> and <see cref="DatePicker.MaximumDate"/> together.</summary>
	/// <remarks>
	/// Separate calls can lose a limit: on a date picker limited to January 2027, <c>.MinimumDate(new(2027, 3, 1)).MaximumDate(new(2027, 3, 31))</c> leaves the minimum at January 1, because .NET MAUI ignores a minimum after the current maximum. A <see cref="DatePicker.Date"/> outside the new range is moved to the nearest end of it. Call it before binding <see cref="DatePicker.Date"/>: a moved date stops an earlier one-way binding, and an earlier two-way binding that already has its view model writes the moved date to it.
	/// </remarks>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="minimum">The earliest date that the user can select, or <see langword="null"/> for no limit (on Windows, .NET MAUI then uses 100 years before today). The time of day doesn't count.</param>
	/// <param name="maximum">The latest date that the user can select, or <see langword="null"/> for no limit (on Windows, .NET MAUI then uses 100 years after today). It can be the same day as <paramref name="minimum"/>.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The day of <paramref name="minimum"/> is after the day of <paramref name="maximum"/>. The date picker stays unchanged.</exception>
	public static TDatePicker Range<TDatePicker>(this TDatePicker datePicker, DateTime? minimum, DateTime? maximum)
		where TDatePicker : DatePicker
	{
		if (minimum?.Date > maximum?.Date)
		{
			throw new ArgumentOutOfRangeException(nameof(minimum), minimum, $"{nameof(minimum)} must not be later than {nameof(maximum)}.");
		}

		// .NET MAUI ignores a date on the wrong side of the other one
		return minimum?.Date > datePicker.MaximumDate
			? datePicker.MaximumDate(maximum).MinimumDate(minimum)
			: datePicker.MinimumDate(minimum).MaximumDate(maximum);
	}

	/// <summary>Sets <see cref="DatePicker.MinimumDate"/> and <see cref="DatePicker.MaximumDate"/> together.</summary>
	/// <remarks>It works as <see cref="Range{TDatePicker}(TDatePicker, DateTime?, DateTime?)"/> does.</remarks>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="minimum">The earliest date that the user can select, or <see langword="null"/> for no limit.</param>
	/// <param name="maximum">The latest date that the user can select, or <see langword="null"/> for no limit.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="minimum"/> is after <paramref name="maximum"/>. The date picker stays unchanged.</exception>
	[OverloadResolutionPriority(-1)]
	public static TDatePicker Range<TDatePicker>(this TDatePicker datePicker, DateOnly? minimum, DateOnly? maximum)
		where TDatePicker : DatePicker
		=> datePicker.Range(minimum?.ToDateTime(TimeOnly.MinValue), maximum?.ToDateTime(TimeOnly.MinValue));
}