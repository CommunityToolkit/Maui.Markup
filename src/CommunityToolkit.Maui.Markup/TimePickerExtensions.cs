using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="TimePicker"/>.</summary>
public static partial class TimePickerExtensions
{
	// The lower priority lets null, default and new(7, 30, 0) pick the TimeSpan? method instead of being ambiguous

	/// <summary>Sets <see cref="TimePicker.Time"/>.</summary>
	/// <typeparam name="TTimePicker">The type of the <paramref name="timePicker"/>.</typeparam>
	/// <param name="timePicker">The time picker to change.</param>
	/// <param name="time">The selected time of day, or <see langword="null"/> for no time.</param>
	/// <returns>The same <paramref name="timePicker"/>.</returns>
	[OverloadResolutionPriority(-1)]
	public static TTimePicker Time<TTimePicker>(this TTimePicker timePicker, TimeOnly? time)
		where TTimePicker : TimePicker
		=> timePicker.Time(time?.ToTimeSpan());

	/// <summary>Sets <see cref="TimePicker.Time"/> from hours and minutes.</summary>
	/// <remarks>It throws for a time outside one day, because .NET MAUI ignores such a time.</remarks>
	/// <typeparam name="TTimePicker">The type of the <paramref name="timePicker"/>.</typeparam>
	/// <param name="timePicker">The time picker to change.</param>
	/// <param name="hours">The hour, from 0 to 23.</param>
	/// <param name="minutes">The minutes, from 0 to 59.</param>
	/// <returns>The same <paramref name="timePicker"/>.</returns>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="hours"/> or <paramref name="minutes"/> is out of range. The time picker stays unchanged.</exception>
	public static TTimePicker Time<TTimePicker>(this TTimePicker timePicker, int hours, int minutes)
		where TTimePicker : TimePicker
	{
		ArgumentOutOfRangeException.ThrowIfNegative(hours);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(hours, 23);
		ArgumentOutOfRangeException.ThrowIfNegative(minutes);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(minutes, 59);

		return timePicker.Time(new TimeSpan(hours, minutes, 0));
	}
}