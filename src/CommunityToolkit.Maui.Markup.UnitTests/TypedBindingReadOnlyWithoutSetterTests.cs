#pragma warning disable MCTM010 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using Switch = Microsoft.Maui.Controls.Switch;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TypedBindingReadOnlyWithoutSetterTests : BaseMarkupTestFixture
{
	[Test]
	public void BindWithoutSetterDoesNotWriteFromATwoWayProperty()
	{
		// Arrange
		var viewModel = new ReadViewModel();
		var entry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ReadViewModel vm) => vm.Name);
		var toggle = new Switch { BindingContext = viewModel }.Bind(static (ReadViewModel vm) => vm.IsOn);
		var picker = new Picker { ItemsSource = new[] { "A", "B" }, BindingContext = viewModel }.Bind(static (ReadViewModel vm) => vm.SelectedIndex);
		var streetEntry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ReadViewModel vm) => vm.Address.Street);

		// Act
		entry.Text = "edited";
		toggle.IsToggled = true;
		picker.SelectedIndex = 1;
		streetEntry.Text = "edited";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Name, Is.EqualTo("name"));
			Assert.That(viewModel.IsOn, Is.False);
			Assert.That(viewModel.SelectedIndex, Is.Zero);
			Assert.That(viewModel.Address.Street, Is.EqualTo("street"));
			BindingHelpers.AssertTypedBindingExists(entry, Entry.TextProperty, BindingMode.OneWay, viewModel);
		});
	}

	[Test]
	public void SliderBoundWithoutSetterKeepsTheValueThatTheUserPicked()
	{
		// Arrange
		var viewModel = new ReadViewModel { Level = 0.25 };
		var slider = new Slider { BindingContext = viewModel }.Bind(Slider.ValueProperty, static (ReadViewModel vm) => vm.Level);

		// Act
		((ISlider)slider).Value = 0.5;
		viewModel.Level = 0.75;

		// Assert
		Assert.That(slider.Value, Is.EqualTo(0.5));
	}

	[Test]
	public void BindCommandWithTwoWayModeAndNoSetterDoesNotWriteTheCommandParameter()
	{
		// Arrange
		var viewModel = new ReadViewModel();
		var button = new Button { BindingContext = viewModel }.BindCommand(
			static (ReadViewModel vm) => vm.Command,
			parameterGetter: static (ReadViewModel vm) => vm.Name,
			parameterBindingMode: BindingMode.TwoWay);

		// Act
		button.CommandParameter = "edited";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("name"));
	}

	sealed class ReadViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public System.Windows.Input.ICommand Command { get; } = new Command(static () => { });

		public string Name { get; set; } = "name";

		public bool IsOn { get; set; }

		public int SelectedIndex { get; set; }

		public ReadAddress Address { get; } = new();

		public double Level
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Level)));
			}
		}
	}

	sealed class ReadAddress
	{
		public string Street { get; set; } = "street";
	}
}