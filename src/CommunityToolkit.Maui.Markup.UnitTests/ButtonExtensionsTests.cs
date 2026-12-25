using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using static Microsoft.Maui.Controls.Button.ButtonContentLayout;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class ButtonExtensionsTests : BaseMarkupTestFixture<Button>
{
	[TestCase(ImagePosition.Left)]
	[TestCase(ImagePosition.Top)]
	[TestCase(ImagePosition.Right)]
	[TestCase(ImagePosition.Bottom)]
	public void ContentLayout_PositionAndSpacing_SetsContentLayout(ImagePosition position)
	{
		// Act
		var actual = Bindable.ContentLayout(position, 12);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.ContentLayout.Position, Is.EqualTo(position));
			Assert.That(Bindable.ContentLayout.Spacing, Is.EqualTo(12));
		}
	}

	[Test]
	public void ContentLayout_PositionOnly_UsesSpacingOfTen()
	{
		// Arrange
		Bindable.ContentLayout = new Button.ButtonContentLayout(ImagePosition.Left, 3);

		// Act
		Bindable.ContentLayout(ImagePosition.Top);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.ContentLayout.Position, Is.EqualTo(ImagePosition.Top));
			Assert.That(Bindable.ContentLayout.Spacing, Is.EqualTo(10));
		}
	}

	[Test]
	public void ContentLayout_Value_SetsThatValue()
	{
		// Arrange
		var contentLayout = new Button.ButtonContentLayout(ImagePosition.Right, 4);

		// Act & Assert
		TestPropertiesSet(button => button.ContentLayout(contentLayout), (Button.ContentLayoutProperty, contentLayout));
	}

	[Test]
	public void ContentLayout_Null_ThrowsArgumentNullException()
	{
		// Arrange
		Button.ButtonContentLayout? noContentLayout = null;

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.ContentLayout(noContentLayout!));
	}

	[Test]
	public void SupportDerivedFromButton()
	{
		// Act
		DerivedFromButton button = new DerivedFromButton()
			.ContentLayout(ImagePosition.Bottom)
			.ContentLayout(new Button.ButtonContentLayout(ImagePosition.Right, 4))
			.CornerRadius(8)
			.BorderWidth(2)
			.ImageSource("save.png");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(button.ContentLayout.Position, Is.EqualTo(ImagePosition.Right));
			Assert.That(button.CornerRadius, Is.EqualTo(8));
		}
	}

	[TestCase(true)]
	[TestCase(false)]
	public void Command_WithParameterOnButton_AsksCanExecuteWithTheParameter(bool canExecute)
	{
		// Arrange
		var parameter = new object();
		List<object?> askedParameters = [];
		var command = new Command<object?>(static _ => { }, askedParameter =>
		{
			askedParameters.Add(askedParameter);
			return canExecute;
		});

		// Act
		Bindable.Command(command, parameter);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(askedParameters, Is.Not.Empty.And.All.SameAs(parameter));
			Assert.That(Bindable.IsEnabled, Is.EqualTo(canExecute));
		}
	}

	[TestCase(true)]
	[TestCase(false)]
	public void Command_WithParameterOnImageButton_AsksCanExecuteWithTheParameter(bool canExecute)
	{
		// Arrange
		var imageButton = new ImageButton();
		var parameter = new object();
		List<object?> askedParameters = [];
		var command = new Command<object?>(static _ => { }, askedParameter =>
		{
			askedParameters.Add(askedParameter);
			return canExecute;
		});

		// Act
		imageButton.Command(command, parameter);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(askedParameters, Is.Not.Empty.And.All.SameAs(parameter));
			Assert.That(imageButton.IsEnabled, Is.EqualTo(canExecute));
		}
	}

	[Test]
	public void ImageSource_FileName_SetsFileImageSource()
	{
		// Act
		Bindable.ImageSource("save.png");

		// Assert
		Assert.That((Bindable.ImageSource as FileImageSource)?.File, Is.EqualTo("save.png"));
	}

	[Test]
	public void ImageSource_Null_ClearsTheImage()
	{
		// Arrange
		Bindable.ImageSource = "save.png";

		// Act
		Bindable.ImageSource(null);

		// Assert
		Assert.That(Bindable.ImageSource, Is.Null);
	}

	[Test]
	public void BorderColor_Null_ClearsTheColor()
	{
		// Arrange
		Bindable.BorderColor = Colors.Red;

		// Act
		Bindable.BorderColor(null);

		// Assert
		Assert.That(Bindable.BorderColor, Is.Null);
	}

	[Test]
	public void Command_Null_ClearsTheCommand()
	{
		// Arrange
		Bindable.Command = new Command(static () => { });

		// Act
		Bindable.Command(null);

		// Assert
		Assert.That(Bindable.Command, Is.Null);
	}

	sealed class DerivedFromButton : Button;
}