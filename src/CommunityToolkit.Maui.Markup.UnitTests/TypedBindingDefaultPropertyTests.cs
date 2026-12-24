#pragma warning disable MCTM008 // These tests run the calls that the analyzer reports, to prove that they throw
using System.ComponentModel;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;
using Switch = Microsoft.Maui.Controls.Switch;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TypedBindingDefaultPropertyTests : BaseMarkupTestFixture
{
	[Test]
	public void BindShowsTheValueInTheDefaultProperty()
	{
		// Arrange
		var viewModel = new DefaultViewModel();

		// Act
		var progressBar = new ProgressBar { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.Progress);
		var activityIndicator = new ActivityIndicator { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.IsBusy);
		var rectangle = new Microsoft.Maui.Controls.Shapes.Rectangle { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.Fill);
		var tab = new Tab { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.Text);
		var titleBar = new TitleBar { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.Text);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(progressBar.Progress, Is.EqualTo(0.5));
			Assert.That(activityIndicator.IsRunning, Is.True);
			Assert.That(rectangle.Fill, Is.SameAs(viewModel.Fill));
			Assert.That(tab.Title, Is.EqualTo("text"));
			Assert.That(titleBar.Title, Is.EqualTo("text"));
		});
	}

	[Test]
	public void Bind_DefaultPropertyWithSource_ReadsTheSource()
	{
		// Arrange
		var source = new DefaultViewModel { Text = "source" };

		// Act
		var label = new Label { BindingContext = 5 }.Bind(static (DefaultViewModel vm) => vm.Text, source: source);
		var converted = new Label { BindingContext = 5 }.Bind(static (DefaultViewModel vm) => vm.Text, convert: static (string? text) => $"{text}!", source: source);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(label.Text, Is.EqualTo("source"));
			Assert.That(converted.Text, Is.EqualTo("source!"));
		});
	}

	[Test]
	public void BindTwoWayWritesBackFromADefaultProperty()
	{
		// Arrange
		var viewModel = new DefaultViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(static (DefaultViewModel vm) => vm.Text);
		var checkBox = new CheckBox { BindingContext = viewModel }.BindTwoWay(static (DefaultViewModel vm) => vm.IsBusy);
		var toggle = new Switch().BindTwoWay(static (DefaultViewModel vm) => vm.IsToggled, source: viewModel);

		// Act
		entry.Text = "edited";
		checkBox.IsChecked = false;
		toggle.IsToggled = true;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Text, Is.EqualTo("edited"));
			Assert.That(viewModel.IsBusy, Is.False);
			Assert.That(viewModel.IsToggled, Is.True);
		});
	}

	[Test]
	public void BindUsesTheDefaultPropertyOfARegisteredAppControl()
	{
		// Arrange
		DefaultBindableProperties.Register<AppControl>(AppControl.ValueProperty);
		var viewModel = new DefaultViewModel();

		try
		{
			// Act
			var control = new AppControl { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.Text);

			// Assert
			Assert.That(control.GetValue(AppControl.ValueProperty), Is.EqualTo("text"));
		}
		finally
		{
			DefaultBindableProperties.ClearRegistrations();
		}
	}

	[Test]
	public void BindOnATypeWithoutADefaultPropertyThrowsArgumentException()
	{
		// Arrange
		var control = new AppControl();

		// Act & Assert
		var exception = Assert.Throws<ArgumentException>(() => control.Bind(static (DefaultViewModel vm) => vm.Text));

		Assert.That(exception?.Message, Does.Contain(nameof(AppControl)).And.Contain("pass the property to bind as the targetProperty"));
	}

	static IEnumerable<TestCaseData> BindsThatGiveACommandPropertyAnotherValue()
	{
		yield return Case("RefreshView", "Command", static () => new RefreshView().Bind(static (DefaultViewModel vm) => vm.IsBusy));
		yield return Case("SearchBar", "SearchCommand", static () => new SearchBar().Bind(static (DefaultViewModel vm) => vm.Text));
		yield return Case("ConvertToText", "Command", static () => new Button().Bind(static (DefaultViewModel vm) => vm.Progress, convert: static (double progress) => $"{progress}"));
		yield return Case("ViewModelAsSource", "Command", static () => new RefreshView().Bind(static (DefaultViewModel vm) => vm.IsBusy, source: new DefaultViewModel()));
		yield return Case("RelativeSource", "SearchCommand", static () => new SearchBar().Bind(static (DefaultViewModel vm) => vm.Text, source: Relative.AncestorBindingContext<DefaultViewModel>()));
		yield return Case("ConvertThroughARelativeSource", "Command", static () => new Button().Bind(static (DefaultViewModel vm) => vm.Progress, convert: static (double progress) => $"{progress}", source: Relative.AncestorBindingContext<DefaultViewModel>()));

		static TestCaseData Case(string name, string propertyName, Action bind) => new TestCaseData(propertyName, bind).SetArgDisplayNames(name);
	}

	[TestCaseSource(nameof(BindsThatGiveACommandPropertyAnotherValue))]
	public void BindAValueThatIsNoCommandToADefaultCommandPropertyThrowsArgumentException(string propertyName, Action bind)
	{
		// Act
		var exception = Assert.Throws<ArgumentException>(() => bind());

		// Assert
		Assert.That(exception.Message, Does.Contain($"is {propertyName}, which takes a command"));
	}

	[Test]
	public void BindACommandToADefaultCommandPropertyShowsIt()
	{
		// Arrange
		var command = new Command(static () => { });
		var viewModel = new CommandViewModel(command, command, command);

		// Act
		var fromCommand = new RefreshView { BindingContext = viewModel }.Bind(static (CommandViewModel vm) => vm.Command);
		var fromInterface = new Button { BindingContext = viewModel }.Bind(static (CommandViewModel vm) => vm.Interface);
		var fromObject = new SearchBar { BindingContext = viewModel }.Bind(static (CommandViewModel vm) => vm.Anything);
		var converted = new Button { BindingContext = viewModel }.Bind(static (CommandViewModel vm) => vm.Name, convert: _ => command);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(fromCommand.Command, Is.SameAs(command));
			Assert.That(fromInterface.Command, Is.SameAs(command));
			Assert.That(fromObject.SearchCommand, Is.SameAs(command));
			Assert.That(converted.Command, Is.SameAs(command));
		});
	}

	[Test]
	public void SupportDerivedFromEntry()
	{
		// Arrange
		var viewModel = new DefaultViewModel();

		// Act
		BorderlessEntry entry = new BorderlessEntry { BindingContext = viewModel }
			.Bind(static (DefaultViewModel vm) => vm.IsBusy, convert: static (bool isBusy) => $"{isBusy}")
			.BindTwoWay(static (DefaultViewModel vm) => vm.Text);
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Text, Is.EqualTo("edited"));
	}

	[Test]
	public void BindWithASetterWritesBackThroughIt()
	{
		// Arrange
		var viewModel = new DefaultViewModel();
		var entry = new Entry { BindingContext = viewModel }
			.Bind(static (DefaultViewModel vm) => vm.Text, static (vm, text) => vm.Other = text ?? string.Empty);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Text, Is.EqualTo("text"));
			Assert.That(viewModel.Other, Is.EqualTo("edited"));
		});
	}

	[Test]
	public void BindWithModeOneWayDoesNotWriteBack()
	{
		// Arrange
		var viewModel = new DefaultViewModel();
		var entry = new Entry { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.Text, mode: BindingMode.OneWay);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Text, Is.EqualTo("text"));
	}

	[TestCase("en-US", "0.5")]
	[TestCase("tr-TR", "0,5")]
	[TestCase("de-DE", "0,5")]
	public void BindWithConvertAndConvertBackUsesTheDefaultProperty(string cultureName, string expectedText)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(cultureName);
		var viewModel = new DefaultViewModel();

		// Act
		var entry = new Entry { BindingContext = viewModel }.Bind(
			static (DefaultViewModel vm) => vm.Progress,
			static (vm, progress) => vm.Progress = progress,
			convert: static (double progress) => progress.ToString(System.Globalization.CultureInfo.CurrentCulture),
			convertBack: static (string? text) => double.Parse(text ?? string.Empty, System.Globalization.CultureInfo.CurrentCulture));
		var shownText = entry.Text;
		entry.Text = expectedText.Replace('5', '7');

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(shownText, Is.EqualTo(expectedText));
			Assert.That(viewModel.Progress, Is.EqualTo(0.7));
		});
	}

	[Test]
	public void BindWithStringFormatFormatsTheDefaultProperty()
	{
		// Arrange
		var viewModel = new DefaultViewModel();

		// Act
		var label = new Label { BindingContext = viewModel }.Bind(static (DefaultViewModel vm) => vm.Text, stringFormat: "[{0}]");

		// Assert
		Assert.That(label.Text, Is.EqualTo("[text]"));
	}

	[Test]
	public void BindWithConvertWritesBackThroughAnExplicitSetter()
	{
		// Arrange
		var viewModel = new DefaultViewModel();
		var entry = new Entry { BindingContext = viewModel }.Bind(
			static (DefaultViewModel vm) => vm.Text,
			static (vm, text) => vm.Other = text ?? string.Empty,
			convert: static (string? text) => (text ?? string.Empty).ToUpperInvariant(),
			convertBack: static (string? text) => $"back-{text}");

		// Act
		entry.Text = "edited";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Text, Is.EqualTo("text"));
			Assert.That(viewModel.Other, Is.EqualTo("back-edited"));
		});
	}

	[Test]
	public void BindWithConvertAndModeOneWayDoesNotWriteBack()
	{
		// Arrange
		var viewModel = new DefaultViewModel();
		var entry = new Entry { BindingContext = viewModel }.Bind(
			static (DefaultViewModel vm) => vm.Text,
			mode: BindingMode.OneWay,
			convert: static (string? text) => text ?? string.Empty,
			convertBack: static (string? text) => text ?? string.Empty);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Text, Is.EqualTo("text"));
	}

	[Test]
	public void BindTwoWayWithConvertReadsAndWritesTheSource()
	{
		// Arrange
		var source = new DefaultViewModel { Text = "source" };
		var entry = new Entry().BindTwoWay(
			Entry.TextProperty,
			static (DefaultViewModel vm) => vm.Text,
			convert: static (string? text) => text ?? string.Empty,
			convertBack: static (string? text) => text ?? string.Empty,
			source: source);
		var shownText = entry.Text;

		// Act
		entry.Text = "edited";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(shownText, Is.EqualTo("source"));
			Assert.That(source.Text, Is.EqualTo("edited"));
		});
	}

	[Test]
	public void BindWithConvertAppliesTheStringFormat()
	{
		// Arrange
		var viewModel = new DefaultViewModel();

		// Act
		var label = new Label { BindingContext = viewModel }.Bind(
			static (DefaultViewModel vm) => vm.Text,
			convert: static (string? text) => (text ?? string.Empty).ToUpperInvariant(),
			stringFormat: "[{0}]");

		// Assert
		Assert.That(label.Text, Is.EqualTo("[TEXT]"));
	}

	[Test]
	public void BindWithConvertShowsTargetNullValueForNullAndFallbackValueForAMissingOwner()
	{
		// Arrange
		var viewModel = new DefaultViewModel();

		// Act
		var nullLabel = new Label { BindingContext = viewModel }.Bind<Label, DefaultViewModel, string?, string?>(
			static (DefaultViewModel vm) => vm.Missing,
			convert: static string? (string? text) => text,
			targetNullValue: "null value",
			fallbackValue: "fallback value");
		var missingOwnerLabel = new Label { BindingContext = viewModel }.Bind<Label, DefaultViewModel, string?, string?>(
			static (DefaultViewModel vm) => vm.Child!.Text,
			convert: static string? (string? text) => text,
			targetNullValue: "null value",
			fallbackValue: "fallback value");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(nullLabel.Text, Is.EqualTo("null value"));
			Assert.That(missingOwnerLabel.Text, Is.EqualTo("fallback value"));
		});
	}

	sealed class BorderlessEntry : Entry;

	sealed record CommandViewModel(Command Command, System.Windows.Input.ICommand Interface, object Anything, string Name = "name");

	sealed class AppControl : View
	{
		public static readonly BindableProperty ValueProperty = BindableProperty.Create("Value", typeof(string), typeof(AppControl), null);
	}

	sealed class DefaultViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged
		{
			add { }
			remove { }
		}

		public string Text { get; set; } = "text";

		public string Other { get; set; } = "other";

		public double Progress { get; set; } = 0.5;

		public bool IsBusy { get; set; } = true;

		public bool IsToggled { get; set; }

		public Brush Fill { get; } = new SolidColorBrush(Colors.Red);

		public string? Missing { get; }

		public DefaultViewModel? Child { get; }
	}
}