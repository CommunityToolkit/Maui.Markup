#pragma warning disable MCTM010, MCTM012 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Xaml.Diagnostics;
using NUnit.Framework;
using Switch = Microsoft.Maui.Controls.Switch;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TypedBindingWriteBackTests : BaseMarkupTestFixture
{
	const string mauiDiagnosticsSwitch = "Microsoft.Maui.RuntimeFeature.EnableMauiDiagnostics";

	[Test]
	public void BindTwoWay_EntryText_WritesBack()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Email);

		// Act
		entry.Text = "me@example.com";

		// Assert
		Assert.That(viewModel.Email, Is.EqualTo("me@example.com"));
	}

	[Test]
	public void BindTwoWay_SwitchAndCheckBox_WriteBack()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var toggle = new Switch { BindingContext = viewModel }.BindTwoWay(Switch.IsToggledProperty, static (WriteBackViewModel vm) => vm.IsToggled);
		var checkBox = new CheckBox { BindingContext = viewModel }.BindTwoWay(CheckBox.IsCheckedProperty, static (WriteBackViewModel vm) => vm.IsChecked);

		// Act
		toggle.IsToggled = true;
		checkBox.IsChecked = true;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.IsToggled, Is.True);
			Assert.That(viewModel.IsChecked, Is.True);
		});
	}

	[Test]
	public void BindTwoWay_SliderAndPicker_WriteBack()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var slider = new Slider { BindingContext = viewModel }.BindTwoWay(Slider.ValueProperty, static (WriteBackViewModel vm) => vm.Volume);
		var picker = new Picker { ItemsSource = new[] { "A", "B" }, BindingContext = viewModel }
			.BindTwoWay(Picker.SelectedIndexProperty, static (WriteBackViewModel vm) => vm.SelectedIndex);

		// Act
		slider.Value = 0.25;
		picker.SelectedIndex = 1;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Volume, Is.EqualTo(0.25));
			Assert.That(viewModel.SelectedIndex, Is.EqualTo(1));
		});
	}

	[Test]
	public void NestedPathWritesToTheCurrentOwnerAndSkipsANullOwner()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Child!.Email);

		// Act
		entry.Text = "no owner";

		// Assert
		Assert.That(viewModel.Child, Is.Null);

		// Act
		viewModel.Child = new WriteBackViewModel();
		entry.Text = "with owner";

		// Assert
		Assert.That(viewModel.Child.Email, Is.EqualTo("with owner"));
	}

	[Test]
	public void OneWayToSourceWithoutSetterDoesNothing()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var entry = new Entry { Text = "typed", BindingContext = viewModel };

		// Act
		entry.Bind(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Email, mode: BindingMode.OneWayToSource);

		// Assert
		Assert.That(viewModel.Email, Is.Not.EqualTo("typed"));
	}

	[Test]
	public void StructOnThePathIsWrittenBackToItsOwner()
	{
		// Arrange
		var viewModel = new WriteBackViewModel { Location = new Coordinate { Latitude = 0.1, Longitude = 0.2 } };
		var changedProperties = new List<string?>();
		var slider = new Slider { BindingContext = viewModel }.BindTwoWay(Slider.ValueProperty, static (WriteBackViewModel vm) => vm.Location.Latitude);
		viewModel.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

		// Act
		slider.Value = 0.75;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Location.Latitude, Is.EqualTo(0.75));
			Assert.That(viewModel.Location.Longitude, Is.EqualTo(0.2));
			Assert.That(changedProperties, Is.EqualTo(new[] { nameof(WriteBackViewModel.Location) }));
		});
	}

	[Test]
	public void NestedStructsAndStructFieldsAreWrittenBack()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var slider = new Slider { BindingContext = viewModel }.BindTwoWay(Slider.ValueProperty, static (WriteBackViewModel vm) => vm.Area.Center.Latitude);
		var stepper = new Stepper { BindingContext = viewModel }.BindTwoWay(Stepper.ValueProperty, static (WriteBackViewModel vm) => vm.Area.Zoom);

		// Act
		slider.Value = 0.75;
		stepper.Value = 3;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Area.Center.Latitude, Is.EqualTo(0.75));
			Assert.That(viewModel.Area.Zoom, Is.EqualTo(3));
		});
	}

	[Test]
	public void FieldInternalSetterAndProtectedInternalSetterAreWritable()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var fieldEntry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Field);
		var internalEntry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.InternalSet);
		var protectedInternalEntry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.ProtectedInternalSet);

		// Act
		fieldEntry.Text = "field";
		internalEntry.Text = "internal";
		protectedInternalEntry.Text = "protected internal";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Field, Is.EqualTo("field"));
			Assert.That(viewModel.InternalSet, Is.EqualTo("internal"));
			Assert.That(viewModel.ProtectedInternalSet, Is.EqualTo("protected internal"));
		});
	}

	static IEnumerable<TestCaseData> GettersThatCannotBeWritten()
	{
		yield return Case("ReadOnly", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.ReadOnly));
		yield return Case("Computed", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Computed));
		yield return Case("InitOnly", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.InitOnly));
		yield return Case("PrivateSet", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.PrivateSet));
		yield return Case("ProtectedSet", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.ProtectedSet));
		yield return Case("PrivateProtectedSet", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.PrivateProtectedSet));
		yield return Case("ReadOnlyField", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.ReadOnlyField));
		yield return Case("ReadOnlyStructOnPath", static entry => entry.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.ReadOnlyLocation.Latitude));
		yield return Case("ConvertWithoutConvertBack", static entry => entry.Bind(Entry.TextProperty, static (WriteBackViewModel vm) => vm.SelectedIndex, convert: static (int index) => $"{index}"));
		yield return Case("ConvertWithParameterWithoutConvertBack", static entry => entry.Bind(Entry.TextProperty, static (WriteBackViewModel vm) => vm.SelectedIndex, convert: static (int index, string? unit) => $"{index}{unit}"));
		yield return Case("OneWayToSource", static entry => entry.Bind(Entry.TextProperty, static (WriteBackViewModel vm) => vm.ReadOnly, mode: BindingMode.OneWayToSource));
		yield return Case("ValueConverter", static entry => entry.Bind<Entry, WriteBackViewModel, string, string>(Entry.TextProperty, static vm => vm.ReadOnly, converter: new ThrowingNotSupportedConverter()));

		static TestCaseData Case(string name, Action<Entry> bind) => new TestCaseData(bind).SetArgDisplayNames(name);
	}

	[TestCaseSource(nameof(GettersThatCannotBeWritten))]
	public void GetterThatCannotBeWrittenDoesNotThrowAndOnlyReads(Action<Entry> bind)
	{
		// Arrange
		var viewModel = new WriteBackViewModel { OptionalQuantity = 1 };
		var entry = new Entry { BindingContext = viewModel };
		var initialValues = viewModel.GetValues();

		// Act
		Assert.DoesNotThrow(() => bind(entry));
		entry.Text = "7";

		// Assert
		Assert.That(viewModel.GetValues(), Is.EqualTo(initialValues));
	}

	static IEnumerable<TestCaseData> ReadOnlyBindingsComparedWithMaui()
	{
		BindingMode[] modes = [BindingMode.Default, BindingMode.TwoWay, BindingMode.OneWayToSource];

		foreach (var mode in modes)
		{
			yield return Case("Text", mode, static (entry, mode) => entry.SetBinding(Entry.TextProperty, static (ReadingViewModel vm) => vm.Name, mode),
				static (entry, mode) => entry.Bind(Entry.TextProperty, static (ReadingViewModel vm) => vm.Name, mode: mode));
			yield return Case("HandlersWithoutSetter", mode, static (entry, mode) => entry.SetBinding(Entry.TextProperty, static (ReadingViewModel vm) => vm.Name, mode),
				static (entry, mode) => entry.Bind<Entry, ReadingViewModel, string, string>(Entry.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ReadingViewModel.Name))], mode: mode, converter: null));
			yield return Case("ConvertWithoutConvertBack", mode, static (entry, mode) => entry.SetBinding(Entry.TextProperty, static (ReadingViewModel vm) => vm.Name, mode, new OneDirectionConverter()),
				static (entry, mode) => entry.Bind(Entry.TextProperty, static (ReadingViewModel vm) => vm.Name, mode: mode, convert: static (string? name) => $"#{name}"));
		}

		static TestCaseData Case(string name, BindingMode mode, Action<Entry, BindingMode> bindWithMaui, Action<Entry, BindingMode> bindWithMarkup)
			=> new TestCaseData(mode, bindWithMaui, bindWithMarkup).SetArgDisplayNames(name, mode.ToString());
	}

	[TestCaseSource(nameof(ReadOnlyBindingsComparedWithMaui))]
	public void BindingThatCannotWriteBackShowsWhatMauiSetBindingShows(BindingMode mode, Action<Entry, BindingMode> bindWithMaui, Action<Entry, BindingMode> bindWithMarkup)
	{
		// Arrange
		var mauiText = GetShownTexts(mode, bindWithMaui);

		// Act
		var markupText = GetShownTexts(mode, bindWithMarkup);

		// Assert
		Assert.That(markupText, Is.EqualTo(mauiText));
	}

	// What an Entry shows when bound, after an edit, after the source raises PropertyChanged, and after a new BindingContext
	static List<string> GetShownTexts(BindingMode mode, Action<Entry, BindingMode> bind)
	{
		var first = new ReadingViewModel("First");
		var second = new ReadingViewModel("Second");
		var entry = new Entry { BindingContext = first };
		var shownTexts = new List<string>();

		bind(entry, mode);
		shownTexts.Add(entry.Text ?? string.Empty);

		((ITextInput)entry).Text = "Typed";
		shownTexts.Add(entry.Text ?? string.Empty);

		first.RaiseNameChanged();
		shownTexts.Add(entry.Text ?? string.Empty);

		((ITextInput)entry).Text = "Typed again";
		entry.BindingContext = second;
		shownTexts.Add(entry.Text ?? string.Empty);

		second.RaiseNameChanged();
		shownTexts.Add(entry.Text ?? string.Empty);

		return shownTexts;
	}

	[Test]
	public void ExplicitTwoWayOnAOneWayCommandPropertyOnlyReadsAReadOnlyCommand()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var button = new Button { BindingContext = viewModel };

		// Act
		button.BindCommand(static (WriteBackViewModel vm) => vm.Command, mode: BindingMode.TwoWay);

		// Assert
		Assert.That(button.Command, Is.SameAs(viewModel.Command));
	}

	[TestCase(BindingMode.OneWay)]
	[TestCase(BindingMode.OneTime)]
	public void ModeThatOnlyReadsDoesNotThrowOrWriteBack(BindingMode mode)
	{
		// Arrange
		var viewModel = new WriteBackViewModel { Email = "original" };
		var entry = new Entry { BindingContext = viewModel };
		var readOnlyEntry = new Entry { BindingContext = viewModel };

		// Act
		entry.Bind(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Email, mode: mode);
		readOnlyEntry.Bind(Entry.TextProperty, static (WriteBackViewModel vm) => vm.ReadOnly, mode: mode);
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Email, Is.EqualTo("original"));
	}

	[Test]
	public void ExplicitSetterWinsOverTheGetterMember()
	{
		// Arrange
		var viewModel = new WriteBackViewModel { Email = "original" };
		var entry = new Entry { BindingContext = viewModel }
			.Bind(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Email, static (vm, text) => vm.Field = text);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Email, Is.EqualTo("original"));
			Assert.That(viewModel.Field, Is.EqualTo("edited"));
		});
	}

	[Test]
	public void ValueConverterWhoseConvertBackIsNotSupportedSkipsTheWrite()
	{
		// Arrange
		var viewModel = new WriteBackViewModel { Email = "original" };
		var entry = new Entry { BindingContext = viewModel }
			.Bind<Entry, WriteBackViewModel, string?, string>(Entry.TextProperty, static vm => vm.Email, converter: new ThrowingNotSupportedConverter());

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Email, Is.EqualTo("original"));
	}

	[Test]
	public void BindTwoWay_ConvertAndConvertBack_WritesBack()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(
			Entry.TextProperty,
			static (WriteBackViewModel vm) => vm.SelectedIndex,
			convert: static (int index) => $"#{index}",
			convertBack: static (string? text) => int.Parse(text.AsSpan(1), CultureInfo.InvariantCulture));

		// Act
		entry.Text = "#7";

		// Assert
		Assert.That(viewModel.SelectedIndex, Is.EqualTo(7));
	}

	[Test]
	public void BindTwoWay_Source_IsWrittenBack()
	{
		// Arrange
		var source = new WriteBackViewModel();
		var entry = new Entry().BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Email, source: source);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(source.Email, Is.EqualTo("edited"));
	}

	[Test]
	public void ExceptionFromTheMemberSetterDoesNotReachTheControl()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var failures = new List<string>();
		EventHandler<BindingBaseErrorEventArgs> recordFailure = (_, args) => failures.Add(string.Format(CultureInfo.InvariantCulture, args.Message, args.MessageArgs));
		// .NET MAUI reports binding failures only when diagnostics are on.
		AppContext.SetSwitch(mauiDiagnosticsSwitch, true);
		BindingDiagnostics.BindingFailed += recordFailure;
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Rejecting);

		try
		{
			// Act & Assert
			Assert.DoesNotThrow(() => entry.Text = "rejected");
			Assert.That(failures, Has.Some.Contains("Rejected"));
		}
		finally
		{
			BindingDiagnostics.BindingFailed -= recordFailure;
			AppContext.SetSwitch(mauiDiagnosticsSwitch, false);
		}
	}

	[Test]
	public void PickerWithItsOwnList_NullForAChoiceThatCanNotBeNull_IsStillReported()
	{
		// Arrange
		var viewModel = new WriteBackViewModel { Index = 2 };
		var failures = new List<BindableProperty?>();
		EventHandler<BindingBaseErrorEventArgs> recordFailure = (_, args) => failures.Add((args as BindingErrorEventArgs)?.TargetProperty);
		// .NET MAUI reports binding failures only when diagnostics are on.
		AppContext.SetSwitch(mauiDiagnosticsSwitch, true);
		BindingDiagnostics.BindingFailed += recordFailure;
		var picker = new Picker { BindingContext = viewModel, ItemsSource = new[] { 1, 2, 3 } }.BindTwoWay(Picker.SelectedItemProperty, static (WriteBackViewModel vm) => vm.Index);

		try
		{
			// Act
			picker.SelectedItem = null;

			// Assert
			Assert.That((viewModel.Index, failures), Is.EqualTo((2, new List<BindableProperty?> { Picker.SelectedItemProperty })));
		}
		finally
		{
			BindingDiagnostics.BindingFailed -= recordFailure;
			AppContext.SetSwitch(mauiDiagnosticsSwitch, false);
		}
	}

	[Test]
	public void ConvertBackThatIsNotImplementedStillThrowsWithASetter()
	{
		// Arrange
		var viewModel = new WriteBackViewModel { Email = "original" };
		var entry = new Entry { BindingContext = viewModel }
			.Bind<Entry, WriteBackViewModel, string?, string>(Entry.TextProperty, static vm => vm.Email, static (vm, text) => vm.Email = text, converter: new ThrowingNotImplementedConverter());

		// Act & Assert
		Assert.Throws<NotImplementedException>(() => entry.Text = "edited");
	}

	[Test]
	public void GestureBindingsWithoutASetterOnlyRead()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var label = new Label { BindingContext = viewModel };
		label.BindTapGesture(
			static (WriteBackViewModel vm) => vm.Command,
			parameterGetter: static (WriteBackViewModel vm) => vm.Email,
			parameterBindingMode: BindingMode.TwoWay);
		label.BindSwipeGesture(
			static (WriteBackViewModel vm) => vm.Command,
			parameterGetter: static (WriteBackViewModel vm) => vm.Field,
			parameterBindingMode: BindingMode.TwoWay);

		// Act
		((TapGestureRecognizer)label.GestureRecognizers[0]).CommandParameter = "tapped";
		((SwipeGestureRecognizer)label.GestureRecognizers[1]).CommandParameter = "swiped";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Email, Is.Not.EqualTo("tapped"));
			Assert.That(viewModel.Field, Is.Not.EqualTo("swiped"));
		});
	}

	[Test]
	public void GestureCommandBindingsWithoutASetterOnlyRead()
	{
		// Arrange
		var viewModel = new CommandsViewModel();
		var label = new Label { BindingContext = viewModel };
		var command = new Command(static () => { });
		label.BindTapGesture(static (CommandsViewModel vm) => vm.Tapped);
		label.BindSwipeGesture(static (CommandsViewModel vm) => vm.Swiped);

		// Act
		((TapGestureRecognizer)label.GestureRecognizers[0]).Command = command;
		((SwipeGestureRecognizer)label.GestureRecognizers[1]).Command = command;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Tapped, Is.Not.SameAs(command));
			Assert.That(viewModel.Swiped, Is.Not.SameAs(command));
		});
	}

	[TestCase(BindingMode.TwoWay)]
	[TestCase(BindingMode.OneWayToSource)]
	public void GestureBindingThatCannotBeWrittenAddsTheGestureWithoutThrowing(BindingMode mode)
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var label = new Label { BindingContext = viewModel };
		var expectedCommand = mode is BindingMode.TwoWay ? viewModel.Command : null;
		var expectedParameter = mode is BindingMode.TwoWay ? viewModel.ReadOnly : null;

		// Act
		label.BindTapGesture(
			static (WriteBackViewModel vm) => vm.Command,
			commandBindingMode: mode,
			parameterGetter: static (WriteBackViewModel vm) => vm.ReadOnly,
			parameterBindingMode: mode);
		label.BindSwipeGesture(
			static (WriteBackViewModel vm) => vm.Command,
			commandBindingMode: mode,
			parameterGetter: static (WriteBackViewModel vm) => vm.ReadOnly,
			parameterBindingMode: mode);

		// Assert
		var tapGesture = (TapGestureRecognizer)label.GestureRecognizers[0];
		var swipeGesture = (SwipeGestureRecognizer)label.GestureRecognizers[1];
		Assert.Multiple(() =>
		{
			Assert.That(tapGesture.Command, Is.SameAs(expectedCommand));
			Assert.That(tapGesture.CommandParameter, Is.EqualTo(expectedParameter));
			Assert.That(swipeGesture.Command, Is.SameAs(expectedCommand));
			Assert.That(swipeGesture.CommandParameter, Is.EqualTo(expectedParameter));
		});
	}

	[TestCase(BindingMode.Default)]
	[TestCase(BindingMode.OneWay)]
	[TestCase(BindingMode.TwoWay)]
	public void SingleCommandGesturesThrowForAnIdentityCommandGetterInEveryMode(BindingMode mode)
	{
		// Arrange
		var label = new Label();

		// Act & Assert
		Assert.Multiple(() =>
		{
			Assert.Throws<InvalidOperationException>(() => label.BindTapGesture(static (ICommand command) => command, mode: mode));
			Assert.Throws<InvalidOperationException>(() => label.BindSwipeGesture(static (ICommand command) => command, mode: mode));
		});
	}

	[Test]
	public void ShowingADecimalInANumberControlLeavesTheViewModelAlone()
	{
		// Arrange
		var viewModel = new WriteBackViewModel { Price = 19.99m };

		// Act
		var stepper = new Stepper(0, 100, 0, 0.01) { BindingContext = viewModel }.BindTwoWay(Stepper.ValueProperty, static (WriteBackViewModel vm) => vm.Price);
		var slider = new Slider(0, 100, 0) { BindingContext = viewModel }.Bind(Slider.ValueProperty, static (WriteBackViewModel vm) => vm.Price, static (vm, price) => vm.Price = price);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(stepper.Value, Is.EqualTo(19.99));
			Assert.That(slider.Value, Is.EqualTo(19.99));
			Assert.That(viewModel.Price, Is.EqualTo(19.99m));
		});

		// Act
		stepper.Value = 20.5;

		// Assert
		Assert.That(viewModel.Price, Is.EqualTo(20.5m));
	}

	[TestCase("tr-TR", "3,5")]
	[TestCase("tr-TR", "3.5")]
	[TestCase("tr-TR", "1.234,5")]
	[TestCase("de-DE", "3,5")]
	[TestCase("de-DE", "1.234")]
	[TestCase("en-US", "3.5")]
	[TestCase("en-US", "1,234.5")]
	[TestCase("en-US", "text")]
	public void NumberTypedIntoEntryIsStoredAsMauiSetBindingStoresIt(string cultureName, string typedText)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
		var markupViewModel = new WriteBackViewModel { Volume = 1.5, SelectedIndex = 2 };
		var mauiViewModel = new WriteBackViewModel { Volume = 1.5, SelectedIndex = 2 };
		var markupVolume = new Entry { BindingContext = markupViewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Volume);
		var markupIndex = new Entry { BindingContext = markupViewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.SelectedIndex);
		var mauiVolume = new Entry { BindingContext = mauiViewModel };
		var mauiIndex = new Entry { BindingContext = mauiViewModel };
		mauiVolume.SetBinding(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Volume);
		mauiIndex.SetBinding(Entry.TextProperty, static (WriteBackViewModel vm) => vm.SelectedIndex);

		// Act
		markupVolume.Text = mauiVolume.Text = typedText;
		markupIndex.Text = mauiIndex.Text = typedText;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(markupViewModel.Volume, Is.EqualTo(mauiViewModel.Volume));
			Assert.That(markupViewModel.SelectedIndex, Is.EqualTo(mauiViewModel.SelectedIndex));
		});
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public void MembersWithDottedAndDotlessICandidatesAreWrittenUnderTurkishCulture()
	{
		// Arrange
		var viewModel = new WriteBackViewModel();
		var id = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Id);
		var index = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (WriteBackViewModel vm) => vm.Index);
		var isInitialized = new Switch { BindingContext = viewModel }.BindTwoWay(Switch.IsToggledProperty, static (WriteBackViewModel vm) => vm.IsInitialized);

		// Act
		id.Text = "1";
		index.Text = "2";
		isInitialized.IsToggled = true;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Id, Is.EqualTo(1));
			Assert.That(viewModel.Index, Is.EqualTo(2));
			Assert.That(viewModel.IsInitialized, Is.True);
		});
	}

	internal class ReadingViewModel(string name) : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string Name => name;

		public void RaiseNameChanged() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
	}

	sealed class OneDirectionConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => $"#{value}";

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
	}

	internal struct Coordinate
	{
		public double Latitude { get; set; }

		public double Longitude { get; set; }
	}

	internal struct MapArea
	{
		public Coordinate Center { get; set; }

#pragma warning disable CA1051 // A field is the point: a struct field on the path must be written back
		public double Zoom;
#pragma warning restore CA1051
	}

	sealed class CommandsViewModel
	{
		public System.Windows.Input.ICommand Tapped { get; set; } = new Command(static () => { });

		public System.Windows.Input.ICommand Swiped { get; set; } = new Command(static () => { });
	}

	internal class WriteBackViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public static string Shared { get; set; } = "shared";

#pragma warning disable CA1051 // Fields are the point: expression getters must also bind fields
		public string? Field;
		public readonly string ReadOnlyField = "read-only field";
#pragma warning restore CA1051

		public string? Email { get; set => SetProperty(ref field, value); }

		public bool IsToggled { get; set; }

		public bool IsChecked { get; set; }

		public bool IsInitialized { get; set; }

		public int Id { get; set; }

		public int Index { get; set; }

		public int SelectedIndex { get; set; }

		public double Volume { get; set; }

		public int? OptionalQuantity { get; set; }

		public decimal Price { get; set; }

		public WriteBackViewModel? Child { get; set => SetProperty(ref field, value); }

		public Coordinate Location { get; set => SetProperty(ref field, value); }

		public Coordinate ReadOnlyLocation { get; }

		public MapArea Area { get; set => SetProperty(ref field, value); }

		public System.Windows.Input.ICommand Command { get; } = new Command(static () => { });

		public string ReadOnly { get; } = "read-only";

		public string Computed => $"{Email}";

		public string InitOnly { get; init; } = "init";

		public string PrivateSet { get; private set; } = "private";

		public string ProtectedSet { get; protected set; } = "protected";

		public string PrivateProtectedSet { get; private protected set; } = "private protected";

		public string? InternalSet { get; internal set; }

		public string? ProtectedInternalSet { get; protected internal set; }

		public string GetValues()
			=> string.Join('|', Email, Field, ReadOnlyField, SelectedIndex, Volume, OptionalQuantity, ReadOnly, InitOnly, PrivateSet, ProtectedSet, PrivateProtectedSet, ReadOnlyLocation.Latitude, Shared);

		public string Rejecting
		{
			get => Email ?? "unchanged";
			set => throw new ArgumentException("Rejected", nameof(value));
		}

		void SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
		{
			backingStore = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}
	}

	sealed class ThrowingNotSupportedConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
	}

	sealed class ThrowingNotImplementedConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
	}
}