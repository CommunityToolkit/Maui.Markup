using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class DatePickerExtensionsTests : BaseMarkupTestFixture<DatePicker>
{
	[Test]
	public void Date_DateOnly_SetsThatDay()
	{
		// Act & Assert
		TestPropertiesSet(datePicker => datePicker.Date(new DateOnly(2026, 1, 2)), (DatePicker.DateProperty, new DateTime(2026, 1, 2)));
	}

	[Test]
	public void MinimumDate_DateOnly_SetsThatDay()
	{
		// Act & Assert
		TestPropertiesSet(datePicker => datePicker.MinimumDate(new DateOnly(2000, 1, 2)), (DatePicker.MinimumDateProperty, new DateTime(2000, 1, 2)));
	}

	[Test]
	public void MaximumDate_DateOnly_SetsThatDay()
	{
		// Act & Assert
		TestPropertiesSet(datePicker => datePicker.MaximumDate(new DateOnly(2050, 1, 2)), (DatePicker.MaximumDateProperty, new DateTime(2050, 1, 2)));
	}

	[Test]
	public void DateOnly_NullVariable_ClearsTheDateAndTheLimits()
	{
		// Arrange
		DateOnly? noDay = null;
		Bindable.Date(new DateTime(2026, 1, 2));

		// Act
		Bindable.Date(noDay).MinimumDate(noDay).MaximumDate(noDay);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Date, Is.Null);
			Assert.That(Bindable.MinimumDate, Is.Null);
			Assert.That(Bindable.MaximumDate, Is.Null);
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	[TestCase("sv-SE")]
	[TestCase("ar-SA")]
	public void DateOnly_AnyCulture_SetsTheSameDayAsDateTime(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);
		var expected = new DatePicker().Date(new DateTime(2026, 1, 2));

		// Act
		Bindable.Date(new DateOnly(2026, 1, 2));

		// Assert
		Assert.That(Bindable.Date, Is.EqualTo(expected.Date));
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
		Bindable.Format("dd/MM/yyyy MMMM");

		// Assert
		Assert.That(Bindable.Format, Is.EqualTo("dd/MM/yyyy MMMM"));
	}

	[Test]
	public void Date_NullAfterAValue_ClearsIt()
	{
		// Arrange
		Bindable.Date(new DateTime(2026, 1, 2)).Format("yyyy-MM-dd");

		// Act
		Bindable.Date(null).Format(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Date, Is.Null);
			Assert.That(Bindable.Format, Is.Null);
		}
	}

	[Test]
	public void IsOpen_SetBeforeTheHandler_RaisesOpenedOnceWhenTheHandlerIsAttached()
	{
		// Arrange
		var openedCount = 0;
		Bindable.OnOpened(() => openedCount++).IsOpen(true);
		var openedCountWithoutHandler = openedCount;

		// Act
		Bindable.Handler = new ViewHandlerStub<DatePicker>();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(openedCountWithoutHandler, Is.Zero);
			Assert.That(openedCount, Is.EqualTo(1));
		}
	}

	[Test]
	public void SupportDerivedFromDatePicker()
	{
		// Arrange
		var datePicker = new DerivedDatePicker();

		// Act
		DerivedDatePicker actual = datePicker
			.MinimumDate(new DateOnly(2000, 1, 1))
			.MaximumDate(new DateOnly(2050, 1, 1))
			.Date(new DateOnly(2026, 1, 2));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(datePicker));
			Assert.That(actual.Date, Is.EqualTo(new DateTime(2026, 1, 2)));
		}
	}

	class DerivedDatePicker : DatePicker;
}