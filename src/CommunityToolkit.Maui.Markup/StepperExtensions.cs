namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Stepper"/>.</summary>
public static partial class StepperExtensions
{
	/// <summary>Sets <see cref="Stepper.Minimum"/> and <see cref="Stepper.Maximum"/> together.</summary>
	/// <remarks>
	/// Use it rather than <c>.Minimum(200).Maximum(300)</c>: .NET MAUI ignores a minimum that is above the current maximum, 100 by default, so that chain leaves the range at 0 to 300. A value that was set before is kept, or moved to the nearest bound when it is outside the new range. Call it before any binding of <see cref="Stepper.Value"/>. Called after a one-way binding, it stops that binding from updating the stepper. A two-way binding that already has its source writes the value that fits the old range, 0 to 100 by default, back to the view model.
	/// </remarks>
	/// <typeparam name="TStepper">The type of the <paramref name="stepper"/>.</typeparam>
	/// <param name="stepper">The stepper to change.</param>
	/// <param name="minimum">The lowest value of the stepper.</param>
	/// <param name="maximum">The highest value of the stepper. It can equal <paramref name="minimum"/>.</param>
	/// <returns>The same <paramref name="stepper"/>.</returns>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="minimum"/> is above <paramref name="maximum"/>. The stepper stays unchanged.</exception>
	public static TStepper Range<TStepper>(this TStepper stepper, double minimum, double maximum)
		where TStepper : Stepper
	{
		ArgumentOutOfRangeException.ThrowIfGreaterThan(minimum, maximum);

		// .NET MAUI ignores a bound on the wrong side of the other one
		if (maximum >= stepper.Minimum)
		{
			stepper.Maximum = maximum;
			stepper.Minimum = minimum;
		}
		else
		{
			stepper.Minimum = minimum;
			stepper.Maximum = maximum;
		}

		return stepper;
	}
}