using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="DatePicker"/>.</summary>
public static partial class DatePickerExtensions
{
	// The lower priority lets null, default and new(2026, 1, 2) pick the DateTime? method instead of being ambiguous

	/// <summary>Sets <see cref="DatePicker.Date"/>.</summary>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="date">The selected date, or <see langword="null"/> for no date.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	[OverloadResolutionPriority(-1)]
	public static TDatePicker Date<TDatePicker>(this TDatePicker datePicker, DateOnly? date)
		where TDatePicker : DatePicker
		=> datePicker.Date(date?.ToDateTime(TimeOnly.MinValue));

	/// <summary>Sets <see cref="DatePicker.MinimumDate"/>.</summary>
	/// <remarks>.NET MAUI ignores a date after <see cref="DatePicker.MaximumDate"/>.</remarks>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="minimumDate">The earliest date that the user can select, or <see langword="null"/> for no limit.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	[OverloadResolutionPriority(-1)]
	public static TDatePicker MinimumDate<TDatePicker>(this TDatePicker datePicker, DateOnly? minimumDate)
		where TDatePicker : DatePicker
		=> datePicker.MinimumDate(minimumDate?.ToDateTime(TimeOnly.MinValue));

	/// <summary>Sets <see cref="DatePicker.MaximumDate"/>.</summary>
	/// <remarks>.NET MAUI ignores a date before <see cref="DatePicker.MinimumDate"/>.</remarks>
	/// <typeparam name="TDatePicker">The type of the <paramref name="datePicker"/>.</typeparam>
	/// <param name="datePicker">The date picker to change.</param>
	/// <param name="maximumDate">The latest date that the user can select, or <see langword="null"/> for no limit.</param>
	/// <returns>The same <paramref name="datePicker"/>.</returns>
	[OverloadResolutionPriority(-1)]
	public static TDatePicker MaximumDate<TDatePicker>(this TDatePicker datePicker, DateOnly? maximumDate)
		where TDatePicker : DatePicker
		=> datePicker.MaximumDate(maximumDate?.ToDateTime(TimeOnly.MinValue));
}