using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

// Look-alikes of Syncfusion's ButtonBase, SfButton and SfChip: SfButton declares CornerRadius and TextColor again, with its own BindableProperty
class HiddenBasePropertyTests : BaseMarkupTestFixture
{
	[Test]
	public void ProposalSample_SetsTheControlsOwnProperties()
	{
		// Act
		SfButton button = new SfButton()
			.Text("Go")
			.CornerRadius(8)
			.Row(1)
			.Margin(8);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(button.Text, Is.EqualTo("Go"));
			Assert.That(button.GetValue(SfButton.CornerRadiusProperty), Is.EqualTo(8d));
			Assert.That(button.GetValue(ButtonBase.CornerRadiusProperty), Is.EqualTo(0d));
			Assert.That(Grid.GetRow(button), Is.EqualTo(1));
			Assert.That(button.Margin, Is.EqualTo(new Thickness(8)));
		}
	}

	[Test]
	public void DerivedFromTheHidingControl_SetsItsProperty()
	{
		// Act
		DerivedFromSfButton button = new DerivedFromSfButton()
			.TextColor(Colors.Red);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(button.GetValue(SfButton.TextColorProperty), Is.EqualTo(Colors.Red));
			Assert.That(button.GetValue(ButtonBase.TextColorProperty), Is.Null);
		}
	}

	[Test]
	public void SiblingControl_SetsTheBaseProperty()
	{
		// Act
		SfChip chip = new SfChip()
			.CornerRadius(8)
			.TextColor(Colors.Red);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(chip.GetValue(ButtonBase.CornerRadiusProperty), Is.EqualTo(8d));
			Assert.That(chip.GetValue(ButtonBase.TextColorProperty), Is.EqualTo(Colors.Red));
		}
	}

	[Test]
	public void LightAndDark_SetTheControlsOwnProperty()
	{
		// Arrange
		ButtonBase buttonTypedAsBase = new SfButton();

		// Act
		SfButton button = new SfButton()
			.TextColor(light: Colors.Red, dark: Colors.Blue);
		SfChip chip = new SfChip()
			.TextColor(light: Colors.Red, dark: Colors.Blue);
		buttonTypedAsBase
			.TextColor(light: Colors.Red, dark: Colors.Blue);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(button.GetValue(SfButton.TextColorProperty), Is.EqualTo(Colors.Red));
			Assert.That(button.GetValue(ButtonBase.TextColorProperty), Is.Null);
			Assert.That(chip.GetValue(ButtonBase.TextColorProperty), Is.EqualTo(Colors.Red));
			Assert.That(buttonTypedAsBase.GetValue(SfButton.TextColorProperty), Is.EqualTo(Colors.Red));
			Assert.That(buttonTypedAsBase.GetValue(ButtonBase.TextColorProperty), Is.Null);
		}
	}

	class DerivedFromSfButton : SfButton;
}

class ButtonBase : View
{
	public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(ButtonBase), string.Empty);
	public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(ButtonBase));
	public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(ButtonBase), 0d);

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	public Color? TextColor
	{
		get => (Color?)GetValue(TextColorProperty);
		set => SetValue(TextColorProperty, value);
	}

	public double CornerRadius
	{
		get => (double)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}
}

[GenerateMarkupExtensions]
class SfButton : ButtonBase
{
	public static new readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(SfButton));
	public static new readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(SfButton), 0d);

	public new Color? TextColor
	{
		get => (Color?)GetValue(TextColorProperty);
		set => SetValue(TextColorProperty, value);
	}

	public new double CornerRadius
	{
		get => (double)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}
}

[GenerateMarkupExtensions]
class SfChip : ButtonBase;