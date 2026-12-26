#pragma warning disable MCTM010, MCTM012 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The line is written once per process for a control property and a source member, so every test binds members that no other test binds
class TypedBindingMissingSetterTraceTests : BaseMarkupTestFixture
{
	[Test]
	public void BindWithoutSetterOnAnAppPropertyThatIsTwoWayWritesOneLine()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var viewModel = new TraceViewModel();

		// Act
		foreach (var control in new[] { new AppControl(), new AppControl(), new AppControl() })
		{
			control.BindingContext = viewModel;
			control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.Name);
		}

		// Assert
		Assert.That(warnings.Messages, Is.EqualTo(new[]
		{
			$"{typeof(AppControl)}.Text writes back to its source by default, but its Bind has no setter, so a change in the control never reaches 'Name'. Use BindTwoWay, pass a setter, or only read with mode: BindingMode.OneWay."
		}));
	}

	[Test]
	public void EveryControlPropertyAndSourceMemberWritesItsOwnLine()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var control = new AppControl();

		// Act
		control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.First);
		control.Bind(AppControl.OtherTextProperty, static (TraceViewModel vm) => vm.First);
		control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.Second);

		// Assert
		Assert.That(warnings.Messages, Has.Count.EqualTo(3));
	}

	[Test]
	public void BindWithConvertWithoutSetterWritesALine()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.Number, convert: static (int number) => $"{number}");

		// Assert
		Assert.That(warnings.Messages, Has.Count.EqualTo(1));
	}

	[Test]
	public void Bind_ValueConverterWithoutSetterOnATwoWayAppProperty_WritesALine()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind<AppControl, TraceViewModel, string, string>(AppControl.TextProperty, static vm => vm.Converted, converter: new PassingConverter());

		// Assert
		Assert.That(warnings.Messages, Has.Count.EqualTo(1));
	}

	[Test]
	public void Bind_GetterWithACastWithoutSetter_NamesTheMemberInTheLine()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.TextProperty, static (TraceViewModel vm) => (object)vm.Casted);

		// Assert
		Assert.That(warnings.Messages, Has.Count.EqualTo(1).And.Some.Contains("never reaches 'Casted'"));
	}

	[Test]
	public void OneWayToSourceByDefaultWritesALine()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.SourceOnlyProperty, static (TraceViewModel vm) => vm.SourceOnly);

		// Assert
		Assert.That(warnings.Messages, Has.Count.EqualTo(1));
	}

	[Test]
	public void MauiPropertyDeclaredByAnInterfaceOfTheMauiAssemblyWritesNoLine()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new VerticalStackLayout().Bind(RadioButtonGroup.SelectedValueProperty, static (TraceViewModel vm) => vm.Selection);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(RadioButtonGroup.SelectedValueProperty.DeclaringType.Assembly.GetName().Name, Is.EqualTo("Microsoft.Maui"));
			Assert.That(warnings.Messages, Is.Empty);
		});
	}

	[TestCase(BindingMode.OneWay)]
	[TestCase(BindingMode.OneTime)]
	[TestCase(BindingMode.TwoWay)]
	[TestCase(BindingMode.OneWayToSource)]
	public void ExplicitModeWritesNoLine(BindingMode mode)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.Explicit, mode: mode);

		// Assert
		Assert.That(warnings.Messages, Is.Empty);
	}

	[Test]
	public void BindingThatNeedsNoLineWritesNone()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var control = new AppControl();

		// Act
		control.Bind(AppControl.OneWayTextProperty, static (TraceViewModel vm) => vm.Quiet);
		control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.Quiet, static (vm, text) => vm.Quiet = text ?? string.Empty);
		control.Bind(AppControl.TextProperty, static (string text) => text);
		control.Bind<AppControl, TraceViewModel, string, string>(AppControl.TextProperty, static vm => vm.Quiet, [(static vm => vm, nameof(TraceViewModel.Quiet))], converter: null);
		control.BindTwoWay(AppControl.TextProperty, static (TraceViewModel vm) => vm.ReadOnly);
		new Entry().Bind(Entry.TextProperty, static (TraceViewModel vm) => vm.Quiet);
		new AppEntry().Bind(Entry.TextProperty, static (TraceViewModel vm) => vm.Quiet);

		// Assert
		Assert.That(warnings.Messages, Is.Empty);
	}

	[Test]
	public void CalculatedGetterOnATwoWayAppPropertyStillThrowsInvalidOperationException()
	{
		// Arrange
		var control = new AppControl();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.Quiet + "!"));
	}

	internal sealed class AppEntry : Entry;

	sealed class PassingConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
	}

	internal sealed class AppControl : View
	{
		public static readonly BindableProperty TextProperty = BindableProperty.Create("Text", typeof(string), typeof(AppControl), null, BindingMode.TwoWay);
		public static readonly BindableProperty OtherTextProperty = BindableProperty.Create("OtherText", typeof(string), typeof(AppControl), null, BindingMode.TwoWay);
		public static readonly BindableProperty OneWayTextProperty = BindableProperty.Create("OneWayText", typeof(string), typeof(AppControl), null);
		public static readonly BindableProperty SourceOnlyProperty = BindableProperty.Create("SourceOnly", typeof(string), typeof(AppControl), null, BindingMode.OneWayToSource);
	}

	[TestCase(nameof(TraceViewModel.Computed))]
	[TestCase(nameof(TraceViewModel.InitOnly))]
	[TestCase(nameof(TraceViewModel.ReadOnlyField))]
	public void Bind_SourceThatNothingCanSet_AdvisesOnlyOneWay(string member)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var control = new AppControl { BindingContext = new TraceViewModel() };

		// Act
		switch (member)
		{
			case nameof(TraceViewModel.Computed):
				control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.Computed);
				break;
			case nameof(TraceViewModel.InitOnly):
				control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.InitOnly);
				break;
			default:
				control.Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.ReadOnlyField);
				break;
		}

		// Assert
		Assert.That(warnings.Messages, Is.EqualTo(new[]
		{
			$"{typeof(AppControl)}.Text writes back to its source by default, but its Bind has no setter, so a change in the control never reaches '{member}'. '{member}' can't be set, so only read with mode: BindingMode.OneWay."
		}));
	}

	[Test]
	public void Bind_SourceWithAPrivateSetter_StillAdvisesASetter()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.TextProperty, static (TraceViewModel vm) => vm.PrivatelySet);

		// Assert
		Assert.That(warnings.Messages, Has.Exactly(1).EndsWith("Use BindTwoWay, pass a setter, or only read with mode: BindingMode.OneWay."));
	}

	internal sealed class TraceViewModel
	{
		public string Name { get; set; } = "name";

		public string First { get; set; } = "first";

		public string Second { get; set; } = "second";

		public string SourceOnly { get; set; } = "source only";

		public string Explicit { get; set; } = "explicit";

		public string Quiet { get; set; } = "quiet";

		public string ReadOnly { get; } = "read-only";

		public object Selection { get; set; } = "selection";

		public int Number { get; set; }

		public string Converted { get; set; } = "converted";

		public string Casted { get; set; } = "casted";

		public string Computed => Casted;

		public string InitOnly { get; init; } = "init only";

		public readonly string ReadOnlyField = "read-only field";

		public string PrivatelySet { get; private set; } = "privately set";
	}
}