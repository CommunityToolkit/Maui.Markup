using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class StepperExtensionsTests : BaseMarkupTestFixture<Stepper>
{
	[Test]
	public void Range_NewBounds_SetsMinimumAndMaximum()
	{
		// Arrange
		Stepper? actual = null;

		// Act & Assert
		TestPropertiesSet(stepper => actual = stepper.Range(2, 8),
			(Stepper.MinimumProperty, 2d),
			(Stepper.MaximumProperty, 8d));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[TestCase(0, 10, 200, 300)]
	[TestCase(200, 300, -20, -10)]
	[TestCase(-20, -10, 200, 300)]
	[TestCase(200, 300, 0, 10)]
	public void Range_ReplacesAnEarlierRange_NeverReversesTheBounds(double oldMinimum, double oldMaximum, double minimum, double maximum)
	{
		// Arrange
		Bindable.Range(oldMinimum, oldMaximum);
		var wasReversed = false;
		Bindable.PropertyChanged += (_, _) => wasReversed |= Bindable.Minimum > Bindable.Maximum;

		// Act
		Bindable.Range(minimum, maximum);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Minimum, Is.EqualTo(minimum));
			Assert.That(Bindable.Maximum, Is.EqualTo(maximum));
			Assert.That(wasReversed, Is.False);
		}
	}

	[Test]
	public void Range_EqualBounds_SetsBoth()
	{
		// Act
		Bindable.Range(5, 5);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Minimum, Is.EqualTo(5));
			Assert.That(Bindable.Maximum, Is.EqualTo(5));
		}
	}

	[Test]
	public void Range_MinimumAboveMaximum_ThrowsAndChangesNothing()
	{
		// Arrange
		Bindable.Range(10, 20);

		// Act & Assert
		Assert.That(() => Bindable.Range(3, 2), Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo("minimum"));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Minimum, Is.EqualTo(10));
			Assert.That(Bindable.Maximum, Is.EqualTo(20));
		}
	}

	[Test]
	public void Range_ValueSetBefore_KeepsTheValue()
	{
		// Arrange
		Bindable.Value = 250;

		// Act
		Bindable.Range(200, 300);

		// Assert
		Assert.That(Bindable.Value, Is.EqualTo(250));
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public void Range_TurkishCulture_SetsBothBounds()
	{
		// Act
		Bindable.Range(0.5, 2.5);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Minimum, Is.EqualTo(0.5));
			Assert.That(Bindable.Maximum, Is.EqualTo(2.5));
		}
	}

	[Test]
	[SetCulture("de-DE")]
	[SetUICulture("de-DE")]
	public void Range_GermanCulture_SetsBothBounds()
	{
		// Act
		Bindable.Range(0.5, 2.5);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Minimum, Is.EqualTo(0.5));
			Assert.That(Bindable.Maximum, Is.EqualTo(2.5));
		}
	}

	[Test]
	public void SupportDerivedFromStepper()
	{
		// Arrange
		var stepper = new DerivedStepper();

		// Act
		DerivedStepper actual = stepper.Range(1, 10).Value(5);

		// Assert
		Assert.That(actual, Is.SameAs(stepper));
		Assert.That(actual.Value, Is.EqualTo(5));
	}

	[Test]
	public void Range_BoundsAboveTheDefaultMaximum_SetsBothUnlikeSeparateCalls()
	{
		// Arrange
		var separateCalls = new Stepper().Minimum(200).Maximum(300);

		// Act
		Bindable.Range(200, 300);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(separateCalls.Minimum, Is.Zero);
			Assert.That(Bindable.Minimum, Is.EqualTo(200));
			Assert.That(Bindable.Maximum, Is.EqualTo(300));
		}
	}

	class DerivedStepper : Stepper;
}