using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class SliderExtensionsTests : BaseMarkupTestFixture<Slider>
{
	[Test]
	public void Range_NewBounds_SetsMinimumAndMaximum()
	{
		// Arrange
		Slider? actual = null;

		// Act & Assert
		TestPropertiesSet(slider => actual = slider.Range(2, 8),
			(Slider.MinimumProperty, 2d),
			(Slider.MaximumProperty, 8d));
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
	public void SupportDerivedFromSlider()
	{
		// Arrange
		var slider = new DerivedSlider();

		// Act
		DerivedSlider actual = slider.Range(1, 10).Value(5);

		// Assert
		Assert.That(actual, Is.SameAs(slider));
		Assert.That(actual.Value, Is.EqualTo(5));
	}

	[Test]
	public void ThumbImageSource_FileName_ConvertsToAFileImageSource()
	{
		// Act
		Bindable.ThumbImageSource("thumb.png");

		// Assert
		Assert.That(Bindable.ThumbImageSource, Is.InstanceOf<FileImageSource>().With.Property(nameof(FileImageSource.File)).EqualTo("thumb.png"));
	}

	[Test]
	public void ThumbImageSource_Null_ClearsTheImage()
	{
		// Arrange
		Bindable.ThumbImageSource("thumb.png");

		// Act
		Bindable.ThumbImageSource(null);

		// Assert
		Assert.That(Bindable.ThumbImageSource, Is.Null);
	}

	[Test]
	public void OnValueChanged_RoundsToStepsOfFive_LeavesSliderAndViewModelRounded()
	{
		// Arrange
		var viewModel = new VolumeViewModel();
		var slider = new Slider()
			.Range(0, 100)
			.Bind(Slider.ValueProperty, static (VolumeViewModel vm) => vm.Volume, static (vm, volume) => vm.Volume = volume)
			.OnValueChanged((changedSlider, e) => changedSlider.Value = Math.Round(e.NewValue / 5) * 5);
		slider.BindingContext = viewModel;

		// Act
		slider.Value = 12;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(slider.Value, Is.EqualTo(10));
			Assert.That(viewModel.Volume, Is.EqualTo(10));
			Assert.That(viewModel.WrittenVolumes, Is.EqualTo(new double[] { 12, 10 }));
		}
	}

	class VolumeViewModel
	{
		public List<double> WrittenVolumes { get; } = [];

		public double Volume
		{
			get;
			set
			{
				field = value;
				WrittenVolumes.Add(value);
			}
		}
	}

	class DerivedSlider : Slider;
}