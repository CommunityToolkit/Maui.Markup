using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class TimePickerExtensionsTests : BaseMarkupTestFixture<TimePicker>
{
	[Test]
	public void Time_TimeOnly_SetsThatTime()
	{
		// Act & Assert
		TestPropertiesSet(timePicker => timePicker.Time(new TimeOnly(7, 30, 15)), (TimePicker.TimeProperty, new TimeSpan(7, 30, 15)));
	}

	[Test]
	public void Time_NullTimeOnlyVariable_ClearsTheTime()
	{
		// Arrange
		TimeOnly? noTime = null;
		Bindable.Time(new TimeSpan(7, 30, 0));

		// Act
		Bindable.Time(noTime);

		// Assert
		Assert.That(Bindable.Time, Is.Null);
	}

	[TestCase(0, 0)]
	[TestCase(23, 59)]
	public void Time_HoursAndMinutes_SetsThatTime(int hours, int minutes)
	{
		// Arrange
		Bindable.Time(new TimeSpan(12, 34, 56));

		// Act
		var actual = Bindable.Time(hours, minutes);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.Time, Is.EqualTo(new TimeSpan(hours, minutes, 0)));
		}
	}

	[TestCase(24, 0, "hours")]
	[TestCase(-1, 0, "hours")]
	[TestCase(7, 60, "minutes")]
	[TestCase(7, -1, "minutes")]
	public void Time_OutOfRange_ThrowsForThatValueAndKeepsTheTime(int hours, int minutes, string parameterName)
	{
		// Arrange
		Bindable.Time(8, 15);

		// Act & Assert
		Assert.That(() => Bindable.Time(hours, minutes), Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo(parameterName));
		Assert.That(Bindable.Time, Is.EqualTo(new TimeSpan(8, 15, 0)));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	[TestCase("sv-SE")]
	[TestCase("ar-SA")]
	public void TimeOnly_AnyCulture_SetsTheSameTimeAsTimeSpan(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);
		var expected = new TimePicker().Time(new TimeSpan(19, 5, 0));

		// Act
		Bindable.Time(new TimeOnly(19, 5));

		// Assert
		Assert.That(Bindable.Time, Is.EqualTo(expected.Time));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	[TestCase("sv-SE")]
	[TestCase("ar-SA")]
	public void Format_AnyCulture_KeepsTheString(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);

		// Act
		Bindable.Format("HH:mm tt");

		// Assert
		Assert.That(Bindable.Format, Is.EqualTo("HH:mm tt"));
	}

	[Test]
	public void Time_NullAfterAValue_ClearsIt()
	{
		// Arrange
		Bindable.Time(7, 30).Format("HH:mm");

		// Act
		Bindable.Time(null).Format(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Time, Is.Null);
			Assert.That(Bindable.Format, Is.Null);
		}
	}

	[Test]
	public void IsOpen_SetBeforeTheHandler_RaisesOpenedOnceWhenTheHandlerIsAttached()
	{
		// Arrange
		var openedCount = 0;
		// Without the check, this net11.0 project's build reports MCTM022
		if (!OperatingSystem.IsMacCatalyst())
		{
			Bindable.OnOpened(() => openedCount++).IsOpen(true);
		}

		var openedCountWithoutHandler = openedCount;

		// Act
		Bindable.Handler = new ViewHandlerStub<TimePicker>();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(openedCountWithoutHandler, Is.Zero);
			Assert.That(openedCount, Is.EqualTo(1));
		}
	}

	[Test]
	public void SupportDerivedFromTimePicker()
	{
		// Arrange
		var timePicker = new DerivedTimePicker();

		// Act
		DerivedTimePicker actual = timePicker.Time(7, 30).Time(new TimeOnly(8, 45)).Format("HH:mm");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(timePicker));
			Assert.That(actual.Time, Is.EqualTo(new TimeSpan(8, 45, 0)));
		}
	}

	class DerivedTimePicker : TimePicker;
}