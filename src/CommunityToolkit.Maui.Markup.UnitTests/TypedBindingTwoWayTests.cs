#pragma warning disable MCTM008, MCTM010, MCTM012 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Runtime.ExceptionServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using Switch = Microsoft.Maui.Controls.Switch;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TypedBindingTwoWayTests : BaseMarkupTestFixture
{
	[Test]
	public void BindTwoWayShowsTheSourceAndFollowsItsChanges()
	{
		// Arrange
		var viewModel = new TwoWayViewModel();

		// Act
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Email);
		var firstText = entry.Text;
		viewModel.Email = "next";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstText, Is.EqualTo("email"));
			Assert.That(entry.Text, Is.EqualTo("next"));
			BindingHelpers.AssertTypedBindingExists(entry, Entry.TextProperty, BindingMode.TwoWay, viewModel);
		});
	}

	[Test]
	public void BindTwoWayWritesBackFromAPropertyThatIsOneWayByDefault()
	{
		// Arrange
		var viewModel = new TwoWayViewModel();
		var label = new Label { BindingContext = viewModel }.BindTwoWay(Label.TextProperty, static (TwoWayViewModel vm) => vm.Email);

		// Act
		label.Text = "set by the app";

		// Assert
		Assert.That(viewModel.Email, Is.EqualTo("set by the app"));
	}

	[Test]
	public void BindTwoWayWithConvertAndConvertBackConvertsInBothDirections()
	{
		// Arrange
		var viewModel = new TwoWayViewModel { Unit = Unit.Imperial };
		var picker = new Picker { ItemsSource = new[] { "Metric", "Imperial" }, BindingContext = viewModel }.BindTwoWay(
			Picker.SelectedIndexProperty,
			static (TwoWayViewModel vm) => vm.Unit,
			convert: static unit => (int)unit,
			convertBack: static index => (Unit)index);
		var firstIndex = picker.SelectedIndex;

		// Act
		picker.SelectedIndex = 0;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstIndex, Is.EqualTo(1));
			Assert.That(viewModel.Unit, Is.EqualTo(Unit.Metric));
		});
	}

	[TestCase("en-US", "2.5")]
	[TestCase("tr-TR", "2,5")]
	[TestCase("de-DE", "2,5")]
	public void BindTwoWayWritesANumberTypedInTheCurrentCulture(string cultureName, string typedText)
	{
		// Arrange
		var originalCulture = CultureInfo.CurrentCulture;
		var originalUICulture = CultureInfo.CurrentUICulture;
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		var viewModel = new TwoWayViewModel();

		try
		{
			var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Price);

			// Act
			entry.Text = typedText;

			// Assert
			Assert.That(viewModel.Price, Is.EqualTo(2.5m));
		}
		finally
		{
			CultureInfo.CurrentCulture = originalCulture;
			CultureInfo.CurrentUICulture = originalUICulture;
		}
	}

	[Test]
	public void BindTwoWayWritesAnEnumThroughAnIntFromAStepper()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var stepper = new Stepper { Maximum = 2, BindingContext = viewModel }.BindTwoWay(
			Stepper.ValueProperty,
			static (NumberViewModel vm) => vm.Unit,
			convert: static unit => (int)unit,
			convertBack: static value => (Unit)value);

		// Act
		stepper.Value = 1;

		// Assert
		Assert.That(viewModel.Unit, Is.EqualTo(Unit.Imperial));
	}

	[Test]
	public void BindTwoWayWritesAnEnumThroughAnIntFromASlider()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var slider = new Slider { Maximum = 2, BindingContext = viewModel }.BindTwoWay(
			Slider.ValueProperty,
			static (NumberViewModel vm) => vm.Unit,
			convert: static unit => (int)unit,
			convertBack: static value => (Unit)value);

		// Act
		slider.Value = 1;

		// Assert
		Assert.That(viewModel.Unit, Is.EqualTo(Unit.Imperial));
	}

	[Test]
	public void BindTwoWayWithAConverterToANullableIntWritesBackFromASlider()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var slider = new Slider { Maximum = 10, BindingContext = viewModel }.BindTwoWay(
			Slider.ValueProperty,
			static (NumberViewModel vm) => vm.Count,
			convert: static count => (int?)count,
			convertBack: static value => value ?? 0);

		// Act
		slider.Value = 4;

		// Assert
		Assert.That(viewModel.Count, Is.EqualTo(4));
	}

	[Test]
	public void BindTwoWayWithAConverterToADecimalWritesBackFromAStepper()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var stepper = new Stepper { BindingContext = viewModel }.BindTwoWay(
			Stepper.ValueProperty,
			static (NumberViewModel vm) => vm.Count,
			convert: static count => (decimal)count,
			convertBack: static value => (int)value);

		// Act
		stepper.Value = 3;

		// Assert
		Assert.That(viewModel.Count, Is.EqualTo(3));
	}

	[TestCase(typeof(int))]
	[TestCase(typeof(float))]
	[TestCase(typeof(decimal))]
	public void BindTwoWayThatOnlyShowsANumberNeverWritesIt(Type converterType)
	{
		// Arrange
		var viewModel = new NumberViewModel { Amount = new Amount(1.25m) };
		var slider = new Slider { Maximum = 10, BindingContext = viewModel };

		// Act
		if (converterType == typeof(int))
		{
			slider.BindTwoWay(Slider.ValueProperty, static (NumberViewModel vm) => vm.Amount, convert: static amount => (int)amount!.Value, convertBack: static value => new Amount(value));
		}
		else if (converterType == typeof(float))
		{
			slider.BindTwoWay(Slider.ValueProperty, static (NumberViewModel vm) => vm.Amount, convert: static amount => (float)amount!.Value, convertBack: static value => new Amount((decimal)value));
		}
		else
		{
			slider.BindTwoWay(Slider.ValueProperty, static (NumberViewModel vm) => vm.Amount, convert: static amount => amount!.Value, convertBack: static value => new Amount(value));
		}

		viewModel.Amount = new Amount(2.75m);

		// Assert
		Assert.That(viewModel.AmountSetCount, Is.EqualTo(2));
	}

	[Test]
	public void BindWithASetterAndAnIntConverterStillIgnoresTheDoubleOfAStepper()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var stepper = new Stepper { BindingContext = viewModel }.Bind(
			Stepper.ValueProperty,
			static (NumberViewModel vm) => vm.Count,
			setter: static (vm, count) => vm.Count = count,
			convert: static count => count,
			convertBack: static value => value);

		// Act
		stepper.Value = 3;

		// Assert
		Assert.That(viewModel.Count, Is.Zero);
	}

	[TestCase("de-DE", "en-US")]
	[TestCase("tr-TR", "tr-TR")]
	public void BindTwoWayWithADecimalConverterNeverWritesAWrongNumberFromAnEntry(string cultureName, string uiCultureName)
	{
		// Arrange
		var originalCulture = CultureInfo.CurrentCulture;
		var originalUICulture = CultureInfo.CurrentUICulture;
		CultureInfo.CurrentCulture = new CultureInfo(cultureName);
		CultureInfo.CurrentUICulture = new CultureInfo(uiCultureName);
		var viewModel = new NumberViewModel { Count = 7 };

		try
		{
			var entry = new Entry { BindingContext = viewModel }.BindTwoWay(
				Entry.TextProperty,
				static (NumberViewModel vm) => vm.Count,
				convert: static count => (decimal)count,
				convertBack: static value => (int)value);

			// Act
			entry.Text = "2,5";

			// Assert
			Assert.That(viewModel.Count, Is.EqualTo(7));
		}
		finally
		{
			CultureInfo.CurrentCulture = originalCulture;
			CultureInfo.CurrentUICulture = originalUICulture;
		}
	}

	[Test]
	public void BindTwoWayWithoutATargetPropertyUsesTheDefaultProperty()
	{
		// Arrange
		var viewModel = new TwoWayViewModel();
		var picker = new Picker { ItemsSource = new[] { "A", "B" }, BindingContext = viewModel }.BindTwoWay(static (TwoWayViewModel vm) => vm.CountryIndex);

		// Act
		picker.SelectedIndex = 1;

		// Assert
		Assert.That(viewModel.CountryIndex, Is.EqualTo(1));
	}

	[TestCase(typeof(SearchBar))]
	[TestCase(typeof(RefreshView))]
	[TestCase(typeof(Grid))]
	public void BindTwoWayOnAControlWithoutADefaultPropertyForTheValueThrowsArgumentException(Type controlType)
	{
		// Arrange
		Action bind = controlType.Name switch
		{
			nameof(SearchBar) => static () => new SearchBar().BindTwoWay(static (TwoWayViewModel vm) => vm.Email),
			nameof(RefreshView) => static () => new RefreshView().BindTwoWay(static (TwoWayViewModel vm) => vm.IsRemembered),
			_ => static () => new Grid().BindTwoWay(static (TwoWayViewModel vm) => vm.Email)
		};

		// Act & Assert
		Assert.Throws<ArgumentException>(() => bind());
	}

	[Test]
	public void BindTwoWayWritesANestedPropertyAndNothingWhileItsOwnerIsNull()
	{
		// Arrange
		var viewModel = new TwoWayViewModel { Address = null };
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Address!.Street);

		// Act & Assert
		Assert.DoesNotThrow(() => entry.Text = "typed while null");

		// Act
		var address = new Address();
		viewModel.Address = address;
		entry.Text = "Main St";

		// Assert
		Assert.That(address.Street, Is.EqualTo("Main St"));
	}

	[Test]
	public void BindTwoWayWithANullNestedOwnerThrowsNoFirstChanceNullReferenceException()
	{
		// Arrange
		var viewModel = new TwoWayViewModel { Address = null };
		var threadId = Environment.CurrentManagedThreadId;
		var nullReferenceCount = 0;
		void CountNullReference(object? sender, FirstChanceExceptionEventArgs args)
		{
			if (args.Exception is NullReferenceException && Environment.CurrentManagedThreadId == threadId)
			{
				nullReferenceCount++;
			}
		}

		AppDomain.CurrentDomain.FirstChanceException += CountNullReference;

		try
		{
			// Act
			new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Address!.Street);
		}
		finally
		{
			AppDomain.CurrentDomain.FirstChanceException -= CountNullReference;
		}

		// Assert
		Assert.That(nullReferenceCount, Is.Zero);
	}

	[Test]
	public void BindTwoWayWithASourceWritesToItInAListRow()
	{
		// Arrange
		var page = new TwoWayViewModel();
		var story = new TwoWayViewModel();
		var template = new DataTemplate(() => new HorizontalStackLayout
		{
			new Switch().BindTwoWay(static (TwoWayViewModel item) => item.IsRemembered),
			new CheckBox().BindTwoWay(CheckBox.IsCheckedProperty, static (TwoWayViewModel vm) => vm.IsSelecting, source: page)
		});
		var row = (HorizontalStackLayout)template.CreateContent();
		row.BindingContext = story;

		// Act
		((Switch)row[0]).IsToggled = true;
		((CheckBox)row[1]).IsChecked = true;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(story.IsRemembered, Is.True);
			Assert.That(page.IsSelecting, Is.True);
			Assert.That(story.IsSelecting, Is.False);
		});
	}

	[Test]
	public void BindTwoWay_CastOnTheOwner_WritesBack()
	{
		// Arrange
		var viewModel = new CastViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (CastViewModel vm) => ((Address)vm.Selected).Street);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(((Address)viewModel.Selected).Street, Is.EqualTo("edited"));
	}

	[Test]
	public void BindTwoWay_StructOwnerBehindAnInterfaceCast_WritesTheStructBack()
	{
		// Arrange
		var viewModel = new CastViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (CastViewModel vm) => ((INamedPlace)vm.Place).City);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Place.City, Is.EqualTo("edited"));
	}

	[Test]
	public void BindTwoWay_BoxedStructBehindACast_WritesIntoTheBox()
	{
		// Arrange
		var viewModel = new CastViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (CastViewModel vm) => ((Place)vm.Boxed).City);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(((Place)viewModel.Boxed).City, Is.EqualTo("edited"));
	}

	[Test]
	public void BindTwoWay_StructOwnerWithAPrivateSetter_OnlyReads()
	{
		// Arrange
		var viewModel = new CastViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (CastViewModel vm) => vm.FixedPlace.City);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.FixedPlace.City, Is.EqualTo("city"));
		BindingHelpers.AssertTypedBindingExists(entry, Entry.TextProperty, BindingMode.OneWay, viewModel);
	}

	[Test]
	public void BindTwoWayWritesAnOverrideThatOnlyHasAGetterWhenItsBaseHasASetter()
	{
		// Arrange
		var viewModel = new OverridingViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (OverridingViewModel vm) => vm.Title);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Title, Is.EqualTo("edited"));
	}

	[Test]
	public void BindTwoWayOnAPropertyThatCannotBeWrittenReadsItAsAOneWayBinding()
	{
		// Arrange
		var viewModel = new TwoWayViewModel();

		// Act
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Id);

		// Assert
		BindingHelpers.AssertTypedBindingExists(entry, Entry.TextProperty, BindingMode.OneWay, viewModel);
	}

	[Test]
	public void BindTwoWayThrowsWhenTheBindingContextHasTheWrongType()
	{
		// Arrange
		var entry = new Entry { BindingContext = "not a view model" };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => entry.BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Email));
	}

	static IEnumerable<TestCaseData> LambdasThatNameNoMember()
	{
		var captured = new TwoWayViewModel();

		yield return Case("TheItemItself", static () => new Entry().BindTwoWay(Entry.TextProperty, static (string item) => item));
		yield return Case("Calculated", static () => new Entry().BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Email + "!"));
		yield return Case("Coalesced", static () => new Entry().BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Optional ?? string.Empty));
		yield return Case("Cast", static () => new Slider().BindTwoWay(Slider.ValueProperty, static (TwoWayViewModel vm) => (double)vm.CountryIndex));
		yield return Case("MethodCall", static () => new Entry().BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Email.Trim()));
		yield return Case("ListIndexer", static () => new Entry().BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Addresses[0].Street));
		yield return Case("ListItem", static () => new Entry().BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Names[0]));
		yield return Case("ArrayItem", static () => new Entry().BindTwoWay(Entry.TextProperty, static (TwoWayViewModel vm) => vm.Tags[0]));
		yield return Case("CapturedVariable", () => new Entry().BindTwoWay(Entry.TextProperty, (TwoWayViewModel _) => captured.Email));
		yield return Case("StaticMember", static () => new Entry().BindTwoWay(Entry.TextProperty, static (TwoWayViewModel _) => TwoWayViewModel.Shared));

		static TestCaseData Case(string name, Action bind) => new TestCaseData(bind).SetArgDisplayNames(name);
	}

	[TestCaseSource(nameof(LambdasThatNameNoMember))]
	public void BindTwoWayWithALambdaThatNamesNoMemberThrowsAboutSourceProperty(Action bind)
	{
		// Act & Assert
		var exception = Assert.Throws<InvalidOperationException>(() => bind());
		Assert.That(exception?.Message, Does.StartWith("Invalid sourceProperty.").And.Not.Contain("getter").And.Contain("with `handlers`"));
	}

	[Test]
	public void BindTwoWayWithNullArgumentsThrowsArgumentNullException()
	{
		// Arrange
		var entry = new Entry();
		Expression<Func<TwoWayViewModel, string>> sourceProperty = static vm => vm.Email;

		// Act & Assert
		Assert.Multiple(() =>
		{
			Assert.Throws<ArgumentNullException>(() => entry.BindTwoWay(Entry.TextProperty, (Expression<Func<TwoWayViewModel, string>>)null!));
			Assert.Throws<ArgumentNullException>(() => entry.BindTwoWay(Entry.TextProperty, sourceProperty, convert: null!, convertBack: static (string? text) => text ?? string.Empty));
			Assert.Throws<ArgumentNullException>(() => entry.BindTwoWay(Entry.TextProperty, sourceProperty, convert: static (string? text) => text, convertBack: null!));
		});
	}

	[Test]
	public void SupportDerivedFromEntry()
	{
		// Arrange
		var viewModel = new TwoWayViewModel();

		// Act
		BorderlessEntry entry = new BorderlessEntry { BindingContext = viewModel }
			.BindTwoWay(Entry.PlaceholderProperty, static (TwoWayViewModel vm) => vm.Optional)
			.BindTwoWay(static (TwoWayViewModel vm) => vm.Email)
			.BindTwoWay(
				Entry.CursorPositionProperty,
				static (TwoWayViewModel vm) => vm.CountryIndex,
				convert: static index => index,
				convertBack: static position => position);
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Email, Is.EqualTo("edited"));
	}

	sealed class BorderlessEntry : Entry;

	interface INamedPlace
	{
		string City { get; set; }
	}

	struct Place : INamedPlace
	{
		public string City { get; set; }
	}

	sealed class CastViewModel
	{
		public object Selected { get; } = new Address();

		public object Boxed { get; } = new Place { City = "city" };

		public Place Place { get; set; } = new() { City = "city" };

		public Place FixedPlace { get; private set; } = new() { City = "city" };
	}

	enum Unit
	{
		Metric,
		Imperial
	}

	sealed class Address
	{
		public string Street { get; set; } = "";
	}

	class TitledViewModel
	{
		public virtual string Title { get; set; } = "title";
	}

	sealed class OverridingViewModel : TitledViewModel
	{
		public override string Title => base.Title;
	}

	sealed class Amount(decimal value)
	{
		public decimal Value { get; } = value;
	}

	sealed class NumberViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public int Count { get; set; }

		public Unit Unit { get; set; }

		public int AmountSetCount { get; private set; }

		public Amount? Amount
		{
			get;
			set
			{
				field = value;
				AmountSetCount++;
				PropertyChanged?.Invoke(this, new(nameof(Amount)));
			}
		}
	}

	sealed class TwoWayViewModel : INotifyPropertyChanged
	{
		public static string Shared { get; set; } = "shared";

		public event PropertyChangedEventHandler? PropertyChanged;

		public string Email
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Email)));
			}
		} = "email";

		public string Id { get; } = "id";

		public string? Optional { get; set; }

		public bool IsRemembered { get; set; }

		public bool IsSelecting { get; set; }

		public int CountryIndex { get; set; }

		public decimal Price { get; set; }

		public Unit Unit { get; set; }

		public Address? Address
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Address)));
			}
		} = new();

		public List<Address> Addresses { get; } = [new()];

		public List<string> Names { get; } = ["name"];

		public string[] Tags { get; } = ["tag"];
	}
}