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
	public void Range_NewLimits_SetsMinimumDateAndMaximumDate()
	{
		// Arrange
		DatePicker? actual = null;

		// Act & Assert
		TestPropertiesSet(datePicker => actual = datePicker.Range(new DateTime(2000, 1, 1), new DateTime(2050, 1, 1)),
			(DatePicker.MinimumDateProperty, new DateTime(2000, 1, 1)),
			(DatePicker.MaximumDateProperty, new DateTime(2050, 1, 1)));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void Range_LaterThenEarlierThanTheCurrentOne_SetsBothLimitsEachTime()
	{
		// Act
		Bindable.Range(new DateTime(2200, 1, 1), new DateTime(2300, 1, 1));
		var (laterMinimum, laterMaximum, laterDate) = (Bindable.MinimumDate, Bindable.MaximumDate, Bindable.Date);
		Bindable.Range(new DateTime(1800, 1, 1), new DateTime(1850, 1, 1));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(laterMinimum, Is.EqualTo(new DateTime(2200, 1, 1)));
			Assert.That(laterMaximum, Is.EqualTo(new DateTime(2300, 1, 1)));
			Assert.That(laterDate, Is.EqualTo(new DateTime(2200, 1, 1)));
			Assert.That(Bindable.MinimumDate, Is.EqualTo(new DateTime(1800, 1, 1)));
			Assert.That(Bindable.MaximumDate, Is.EqualTo(new DateTime(1850, 1, 1)));
			Assert.That(Bindable.Date, Is.EqualTo(new DateTime(1850, 1, 1)));
		}
	}

	[Test]
	public void Range_LimitsAfterTheCurrentOnes_SetsBothUnlikeSeparateCalls()
	{
		// Arrange
		var separateCalls = new DatePicker().Range(new DateTime(2027, 1, 1), new DateTime(2027, 1, 31))
			.MinimumDate(new DateTime(2027, 3, 1)).MaximumDate(new DateTime(2027, 3, 31));
		Bindable.Range(new DateTime(2027, 1, 1), new DateTime(2027, 1, 31));

		// Act
		Bindable.Range(new DateTime(2027, 3, 1), new DateTime(2027, 3, 31));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(separateCalls.MinimumDate, Is.EqualTo(new DateTime(2027, 1, 1)));
			Assert.That(Bindable.MinimumDate, Is.EqualTo(new DateTime(2027, 3, 1)));
			Assert.That(Bindable.MaximumDate, Is.EqualTo(new DateTime(2027, 3, 31)));
		}
	}

	[TestCase(true, false)]
	[TestCase(false, true)]
	[TestCase(true, true)]
	public void Range_Null_RemovesThatLimit(bool isMinimumNull, bool isMaximumNull)
	{
		// Arrange
		DateTime? minimum = isMinimumNull ? null : new DateTime(2000, 1, 1);
		DateTime? maximum = isMaximumNull ? null : new DateTime(2050, 1, 1);

		// Act
		Bindable.Range(minimum, maximum);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.MinimumDate, Is.EqualTo(minimum));
			Assert.That(Bindable.MaximumDate, Is.EqualTo(maximum));
		}
	}

	[Test]
	public void Range_SameDayWithALaterTimeFirst_SetsThatDayAsBothLimits()
	{
		// Act
		Bindable.Range(new DateTime(2026, 1, 1, 10, 0, 0), new DateTime(2026, 1, 1, 8, 0, 0));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.MinimumDate, Is.EqualTo(new DateTime(2026, 1, 1)));
			Assert.That(Bindable.MaximumDate, Is.EqualTo(new DateTime(2026, 1, 1)));
		}
	}

	[Test]
	public void Range_MinimumAfterMaximum_ThrowsAndChangesNothing()
	{
		// Arrange
		Bindable.Range(new DateTime(2020, 1, 1), new DateTime(2030, 1, 1)).Date(new DateTime(2025, 1, 1));

		// Act & Assert
		Assert.That(() => Bindable.Range(new DateTime(2041, 1, 1), new DateTime(2040, 1, 1)),
			Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo("minimum"));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.MinimumDate, Is.EqualTo(new DateTime(2020, 1, 1)));
			Assert.That(Bindable.MaximumDate, Is.EqualTo(new DateTime(2030, 1, 1)));
			Assert.That(Bindable.Date, Is.EqualTo(new DateTime(2025, 1, 1)));
		}
	}

	[TestCase(2010, 2030)]
	[TestCase(2035, 2035)]
	[TestCase(2045, 2040)]
	public void Range_DateSetBefore_IsMovedIntoTheRange(int year, int expectedYear)
	{
		// Arrange
		Bindable.Date(new DateTime(year, 1, 1));

		// Act
		Bindable.Range(new DateTime(2030, 1, 1), new DateTime(2040, 1, 1));

		// Assert
		Assert.That(Bindable.Date, Is.EqualTo(new DateTime(expectedYear, 1, 1)));
	}

	[Test]
	public void Range_BeforeATwoWayBinding_KeepsTheViewModelsDate()
	{
		// Arrange
		var viewModel = new BookingViewModel { Arrival = new DateTime(2025, 5, 5) };
		Bindable.BindingContext = viewModel;

		// Act
		Bindable.Range(new DateTime(2030, 1, 1), new DateTime(2040, 1, 1))
			.Bind(DatePicker.DateProperty, static (BookingViewModel vm) => vm.Arrival, static (BookingViewModel vm, DateTime? date) => vm.Arrival = date);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Date, Is.EqualTo(new DateTime(2030, 1, 1)));
			Assert.That(viewModel.Arrival, Is.EqualTo(new DateTime(2025, 5, 5)));
		}
	}

	[Test]
	public void Range_AfterATwoWayBinding_WritesTheMovedDateToTheViewModel()
	{
		// Arrange
		var viewModel = new BookingViewModel { Arrival = new DateTime(2025, 5, 5) };
		Bindable.BindingContext = viewModel;
		Bindable.Bind(DatePicker.DateProperty, static (BookingViewModel vm) => vm.Arrival, static (BookingViewModel vm, DateTime? date) => vm.Arrival = date);

		// Act
		Bindable.Range(new DateTime(2030, 1, 1), new DateTime(2040, 1, 1));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Date, Is.EqualTo(new DateTime(2030, 1, 1)));
			Assert.That(viewModel.Arrival, Is.EqualTo(new DateTime(2030, 1, 1)));
		}
	}

	[Test]
	public void Range_AfterATwoWayBindingWithoutAViewModelYet_KeepsTheViewModelsDate()
	{
		// Arrange
		var viewModel = new BookingViewModel { Arrival = new DateTime(2025, 5, 5) };
		Bindable.Bind(DatePicker.DateProperty, static (BookingViewModel vm) => vm.Arrival, static (BookingViewModel vm, DateTime? date) => vm.Arrival = date)
			.Range(new DateTime(2030, 1, 1), new DateTime(2040, 1, 1));

		// Act
		Bindable.BindingContext = viewModel;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Date, Is.EqualTo(new DateTime(2030, 1, 1)));
			Assert.That(viewModel.Arrival, Is.EqualTo(new DateTime(2025, 5, 5)));
		}
	}

	[TestCaseSource(nameof(LimitsThatMoveTheDate))]
	public void Limits_SetAfterAOneWayBinding_StopItWhenTheyMoveTheDate(Func<DatePicker, DatePicker> setLimits, DateTime movedDate, DateTime dateInsideTheLimits)
	{
		// Arrange
		var viewModel = new BookingViewModel { Arrival = new DateTime(2025, 5, 5) };
		Bindable.BindingContext = viewModel;
		Bindable.Bind(DatePicker.DateProperty, static (BookingViewModel vm) => vm.Arrival, mode: BindingMode.OneWay);

		// Act
		setLimits(Bindable);
		viewModel.Arrival = dateInsideTheLimits;

		// Assert
		Assert.That(Bindable.Date, Is.EqualTo(movedDate));
	}

	[TestCaseSource(nameof(LimitsThatMoveTheDate))]
	public void Limits_SetBeforeAOneWayBinding_KeepItWorking(Func<DatePicker, DatePicker> setLimits, DateTime movedDate, DateTime dateInsideTheLimits)
	{
		// Arrange
		var viewModel = new BookingViewModel { Arrival = new DateTime(2025, 5, 5) };
		Bindable.BindingContext = viewModel;

		// Act
		setLimits(Bindable).Bind(DatePicker.DateProperty, static (BookingViewModel vm) => vm.Arrival, mode: BindingMode.OneWay);
		var firstDate = Bindable.Date;
		viewModel.Arrival = dateInsideTheLimits;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(firstDate, Is.EqualTo(movedDate));
			Assert.That(Bindable.Date, Is.EqualTo(dateInsideTheLimits));
		}
	}

	[Test]
	public void Range_DateOnly_SetsTheSameLimitsAsDateTime()
	{
		// Act
		Bindable.Range(new DateOnly(2000, 1, 2), new DateOnly(2050, 1, 2));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.MinimumDate, Is.EqualTo(new DateTime(2000, 1, 2)));
			Assert.That(Bindable.MaximumDate, Is.EqualTo(new DateTime(2050, 1, 2)));
		}
	}

	[Test]
	public void Range_NullDateOnlyVariables_RemovesBothLimits()
	{
		// Arrange
		DateOnly? noDay = null;

		// Act
		Bindable.Range(noDay, noDay);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.MinimumDate, Is.Null);
			Assert.That(Bindable.MaximumDate, Is.Null);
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
			.Range(new DateOnly(2000, 1, 1), new DateOnly(2050, 1, 1))
			.Range(new DateTime(2000, 1, 1), new DateTime(2050, 1, 1))
			.Date(new DateOnly(2026, 1, 2));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(datePicker));
			Assert.That(actual.Date, Is.EqualTo(new DateTime(2026, 1, 2)));
		}
	}

	static IEnumerable<TestCaseData> LimitsThatMoveTheDate()
	{
		yield return new TestCaseData(new Func<DatePicker, DatePicker>(static datePicker => datePicker.Range(new DateTime(2030, 1, 1), new DateTime(2040, 1, 1))), new DateTime(2030, 1, 1), new DateTime(2035, 5, 5)).SetArgDisplayNames("Range");
		yield return new TestCaseData(new Func<DatePicker, DatePicker>(static datePicker => datePicker.MinimumDate(new DateTime(2030, 1, 1))), new DateTime(2030, 1, 1), new DateTime(2035, 5, 5)).SetArgDisplayNames("MinimumDate");
		yield return new TestCaseData(new Func<DatePicker, DatePicker>(static datePicker => datePicker.MaximumDate(new DateTime(2020, 1, 1))), new DateTime(2020, 1, 1), new DateTime(2015, 5, 5)).SetArgDisplayNames("MaximumDate");
	}

	internal sealed class BookingViewModel : System.ComponentModel.INotifyPropertyChanged
	{
		DateTime? arrival;

		public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

		public DateTime? Arrival
		{
			get => arrival;
			set
			{
				arrival = value;
				PropertyChanged?.Invoke(this, new(nameof(Arrival)));
			}
		}
	}

	class DerivedDatePicker : DatePicker;
}