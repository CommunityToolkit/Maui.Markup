using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Views;
using NUnit.Framework;

[assembly: GenerateMarkupExtensions(typeof(AvatarView))]

namespace CommunityToolkit.Maui.Markup.UnitTests;

static class AccentedControlState
{
	public static bool IsAppRunning { get; set; }

	public static bool IsInitialized { get; set; }
}

class MarkupPropertyRegistryTests : BaseMarkupTestFixture
{
	[Test]
	public void AvatarView_TextTextColorAndFontSetters_SetItsOwnProperties()
	{
		// Act
		var textAvatar = new AvatarView().Text("AB").TextColor(Colors.Red).FontSize(30).Bold();
		var italicAvatar = new AvatarView().Italic();
		var fontAvatar = new AvatarView().Font("Family", 12, bold: true, italic: true);
		var textAndColorAvatar = new AvatarView().Text("CD", Colors.Blue);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(textAvatar.Text, Is.EqualTo("AB"));
			Assert.That(textAvatar.TextColor, Is.EqualTo(Colors.Red));
			Assert.That(textAvatar.FontSize, Is.EqualTo(30));
			Assert.That(textAvatar.FontAttributes, Is.EqualTo(FontAttributes.Bold));
			Assert.That(italicAvatar.FontAttributes, Is.EqualTo(FontAttributes.Italic));
			Assert.That(fontAvatar.FontFamily, Is.EqualTo("Family"));
			Assert.That(fontAvatar.FontSize, Is.EqualTo(12));
			Assert.That(fontAvatar.FontAttributes, Is.EqualTo(FontAttributes.Bold | FontAttributes.Italic));
			Assert.That(textAndColorAvatar.Text, Is.EqualTo("CD"));
			Assert.That(textAndColorAvatar.TextColor, Is.EqualTo(Colors.Blue));
		}
	}

	[Test]
	public void DerivedAvatarView_UsesTheRegistration()
	{
		// Act
		DerivedAvatarView avatar = new DerivedAvatarView().Text("AB").TextColor(Colors.Red);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(avatar.Text, Is.EqualTo("AB"));
			Assert.That(avatar.TextColor, Is.EqualTo(Colors.Red));
		}
	}

	// Markup has no text color for MAUI's own MenuItem, but a subclass can declare one
	[Test]
	public void ToolbarItemWithItsOwnTextColor_TextColorAndText_SetIt()
	{
		// Act
		var coloredItem = new ColoredToolbarItem().TextColor(Colors.Red);
		var textAndColorItem = new ColoredToolbarItem().Text("AB", Colors.Blue);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(coloredItem.TextColor, Is.EqualTo(Colors.Red));
			Assert.That(textAndColorItem.Text, Is.EqualTo("AB"));
			Assert.That(textAndColorItem.TextColor, Is.EqualTo(Colors.Blue));
		}
	}

	// Source sets IconImageSource on MAUI's own ToolbarItem, but a subclass can declare a Source of its own
	[Test]
	public void ToolbarItemWithItsOwnSource_Source_SetsIt()
	{
		// Act
		var toolbarItem = new ToolbarItemWithSource().Source("add.png");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((toolbarItem.Source as FileImageSource)?.File, Is.EqualTo("add.png"));
			Assert.That(toolbarItem.IconImageSource, Is.Null);
		}
	}

	// Source sets ImageSource on MAUI's own Button, but a subclass can declare a Source of its own
	[Test]
	public void ButtonWithItsOwnSource_Source_SetsIt()
	{
		// Act
		var button = new ButtonWithSource().Source("icon.png");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((button.Source as FileImageSource)?.File, Is.EqualTo("icon.png"));
			Assert.That(button.ImageSource, Is.Null);
		}
	}

	[Test]
	public void ControlWithItsOwnPadding_PaddingAndPaddings_SetIt()
	{
		// Act
		var uniform = new PaddedControl().Padding(new Thickness(8));
		var symmetric = new PaddedControl().Padding(1, 2);
		var sides = new PaddedControl().Paddings(1, 2, 3, 4);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(uniform.Padding, Is.EqualTo(new Thickness(8)));
			Assert.That(symmetric.Padding, Is.EqualTo(new Thickness(1, 2)));
			Assert.That(sides.Padding, Is.EqualTo(new Thickness(1, 2, 3, 4)));
		}
	}

	[Test]
	public void ControlThatHidesARegisteredPadding_SetsItsOwn()
	{
		// Act
		var control = new HidingPaddedControl().Padding(new Thickness(8));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(control.Padding, Is.EqualTo(new Thickness(8)));
			Assert.That(((PaddedControl)control).Padding, Is.EqualTo(Thickness.Zero));
		}
	}

	[Test]
	public void ControlWithItsOwnPlaceholderAndImageProperties_SettersSetThem()
	{
		// Arrange
		var imageSource = ImageSource.FromFile("image.png");

		// Act
		var control = new SearchImage()
			.Placeholder("Search", Colors.Gray)
			.Source(imageSource)
			.Aspect(Aspect.Fill)
			.IsOpaque(true);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(control.Placeholder, Is.EqualTo("Search"));
			Assert.That(control.PlaceholderColor, Is.EqualTo(Colors.Gray));
			Assert.That(control.Source, Is.SameAs(imageSource));
			Assert.That(control.Aspect, Is.EqualTo(Aspect.Fill));
			Assert.That(control.IsOpaque, Is.True);
		}
	}

	[Test]
	public void UnregisteredControl_StillThrows()
	{
		// Arrange
		var control = new UnregisteredLabel();

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.Throws<NotSupportedException>(() => control.Text("AB"));
			Assert.Throws<NotSupportedException>(() => control.TextColor(Colors.Red));
			Assert.Throws<NotSupportedException>(() => control.FontSize(12));
		}
	}

	[Test]
	public void MauiControls_AreNotAffected()
	{
		// Arrange
		MarkupPropertyRegistry.Register(static (controlType, propertyName) => controlType == typeof(Label) && propertyName is "Text" or "TextColor" ? TwoTextsControl.SecondTextProperty : null);

		// Act
		var label = new Label().Text("AB").TextColor(Colors.Red);
		var derivedLabel = new DerivedLabel().Text("CD").TextColor(Colors.Blue);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.Text, Is.EqualTo("AB"));
			Assert.That(label.TextColor, Is.EqualTo(Colors.Red));
			Assert.That(derivedLabel.Text, Is.EqualTo("CD"));
			Assert.That(derivedLabel.TextColor, Is.EqualTo(Colors.Blue));
		}
	}

	[Test]
	public void Register_NullFunction_ThrowsArgumentNullException()
	{
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => MarkupPropertyRegistry.Register(null!));
	}

	// A UI library and the app can both opt in the same control
	[Test]
	public void ControlOfTwoAssemblies_SetsItsProperty()
	{
		// Arrange
		MarkupPropertyRegistry.Register(FindTextOfTwoTextsControl);
		MarkupPropertyRegistry.Register(FindTextOfTwoTextsControl);

		// Act
		var control = new TwoTextsControl().Text("AB");

		// Assert
		Assert.That(control.GetValue(TwoTextsControl.FirstTextProperty), Is.EqualTo("AB"));
	}

	// A UI library that opts in another control with the same base type doesn't know that this one hides the property
	[Test]
	public void AssemblyThatKnowsOnlyTheBaseType_LeavesTheControlItsOwnProperty()
	{
		// Arrange
		MarkupPropertyRegistry.Register(static (controlType, propertyName) => controlType == typeof(PaddedControl) && propertyName is "Padding" ? PaddedControl.PaddingProperty : null);

		// Act
		var control = new HidingPaddedControl().Padding(new Thickness(8));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(control.Padding, Is.EqualTo(new Thickness(8)));
			Assert.That(((PaddedControl)control).Padding, Is.EqualTo(Thickness.Zero));
		}
	}

	[Test]
	public void ControlWhoseStaticFieldsNeedTheRunningApp_InitializesWithItsFirstInstance()
	{
		// Arrange
		var wasInitializedAtLaunch = AccentedControlState.IsInitialized;
		AccentedControlState.IsAppRunning = true;

		// Act
		var control = new AccentedControl().Padding(new Thickness(8));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(wasInitializedAtLaunch, Is.False);
			Assert.That(control.Padding, Is.EqualTo(new Thickness(8)));
		}
	}

	[Test]
	public void RegistrationsFromManyThreads_AreAllKept()
	{
		// Arrange
		const string countedName = "CountedProperty";
		const int threadCount = 8;
		const int registrationsPerThread = 10_000;
		var keptRegistrations = 0;
		var findCountedProperty = BindableProperty? (Type controlType, string propertyName) =>
		{
			if (controlType == typeof(TwoTextsControl) && propertyName is countedName)
			{
				keptRegistrations++;
			}

			return null;
		};
		using var allThreadsStarted = new Barrier(threadCount);
		var threads = Enumerable.Range(0, threadCount).Select(_ => new Thread(() =>
		{
			allThreadsStarted.SignalAndWait();
			for (var index = 0; index < registrationsPerThread; index++)
			{
				MarkupPropertyRegistry.Register(findCountedProperty);
			}
		})).ToList();

		// Act
		threads.ForEach(static thread => thread.Start());
		threads.ForEach(static thread => thread.Join());
		MarkupPropertyRegistry.Find(new TwoTextsControl(), countedName);

		// Assert
		Assert.That(keptRegistrations, Is.EqualTo(threadCount * registrationsPerThread));
	}

	static BindableProperty? FindTextOfTwoTextsControl(Type controlType, string propertyName) =>
		controlType == typeof(TwoTextsControl) && propertyName is "Text" ? TwoTextsControl.FirstTextProperty : null;

	class DerivedAvatarView : AvatarView;

	class DerivedLabel : Label;

	class TwoTextsControl : View, IText
	{
		public static readonly BindableProperty FirstTextProperty = BindableProperty.Create("FirstText", typeof(string), typeof(TwoTextsControl));
		public static readonly BindableProperty SecondTextProperty = BindableProperty.Create("SecondText", typeof(string), typeof(TwoTextsControl));

		string IText.Text => "";

		Color ITextStyle.TextColor => Colors.Black;

		Microsoft.Maui.Font ITextStyle.Font => default;

		double ITextStyle.CharacterSpacing => 0;
	}
}

// An ILabel like AvatarView, which is not a Label, so the setters only find its properties once it is opted in.
class UnregisteredLabel : View, ILabel
{
	string IText.Text => "";

	Microsoft.Maui.Font ITextStyle.Font => default;

	double ITextStyle.CharacterSpacing => 0;

	// Public and settable, because Markup's and CommunityToolkit.Maui's generators write to these on every such class
	public Color TextColor { get; set; } = Colors.Black;

	public TextAlignment HorizontalTextAlignment { get; set; }

	public TextAlignment VerticalTextAlignment { get; set; }

	TextDecorations ILabel.TextDecorations => TextDecorations.None;

	double ILabel.LineHeight => 1;

	Thickness IPadding.Padding => default;
}

[GenerateMarkupExtensions]
class ColoredToolbarItem : ToolbarItem
{
	public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(ColoredToolbarItem), Colors.Black);

	public Color TextColor
	{
		get => (Color)GetValue(TextColorProperty);
		set => SetValue(TextColorProperty, value);
	}
}

[GenerateMarkupExtensions]
class ToolbarItemWithSource : ToolbarItem
{
	public static readonly BindableProperty SourceProperty = BindableProperty.Create(nameof(Source), typeof(ImageSource), typeof(ToolbarItemWithSource));

	public ImageSource? Source
	{
		get => (ImageSource?)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}
}

[GenerateMarkupExtensions]
class ButtonWithSource : Button
{
	public static readonly BindableProperty SourceProperty = BindableProperty.Create(nameof(Source), typeof(ImageSource), typeof(ButtonWithSource));

	public ImageSource? Source
	{
		get => (ImageSource?)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}
}

[GenerateMarkupExtensions]
class PaddedControl : View, IPadding
{
	public static readonly BindableProperty PaddingProperty = BindableProperty.Create(nameof(Padding), typeof(Thickness), typeof(PaddedControl), Thickness.Zero);

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}
}

[GenerateMarkupExtensions]
class HidingPaddedControl : PaddedControl
{
	public static new readonly BindableProperty PaddingProperty = BindableProperty.Create(nameof(Padding), typeof(Thickness), typeof(HidingPaddedControl), Thickness.Zero);

	public new Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}
}

[GenerateMarkupExtensions]
class SearchImage : View, IPlaceholder, Microsoft.Maui.IImage
{
	public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(SearchImage), "");
	public static readonly BindableProperty PlaceholderColorProperty = BindableProperty.Create(nameof(PlaceholderColor), typeof(Color), typeof(SearchImage), Colors.Black);
	public static readonly BindableProperty SourceProperty = BindableProperty.Create(nameof(Source), typeof(ImageSource), typeof(SearchImage));
	public static readonly BindableProperty AspectProperty = BindableProperty.Create(nameof(Aspect), typeof(Aspect), typeof(SearchImage), Aspect.AspectFit);
	public static readonly BindableProperty IsOpaqueProperty = BindableProperty.Create(nameof(IsOpaque), typeof(bool), typeof(SearchImage), false);

	public string Placeholder
	{
		get => (string)GetValue(PlaceholderProperty);
		set => SetValue(PlaceholderProperty, value);
	}

	public Color PlaceholderColor
	{
		get => (Color)GetValue(PlaceholderColorProperty);
		set => SetValue(PlaceholderColorProperty, value);
	}

	public ImageSource? Source
	{
		get => (ImageSource?)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public Aspect Aspect
	{
		get => (Aspect)GetValue(AspectProperty);
		set => SetValue(AspectProperty, value);
	}

	public bool IsOpaque
	{
		get => (bool)GetValue(IsOpaqueProperty);
		set => SetValue(IsOpaqueProperty, value);
	}

	IImageSource? IImageSourcePart.Source => Source;

	bool IImageSourcePart.IsAnimationPlaying => false;

	void IImageSourcePart.UpdateIsLoading(bool isLoading)
	{
	}
}

// Its static fields read the running app, so anything that touches them while the app launches crashes it
[GenerateMarkupExtensions]
class AccentedControl : View, IPadding
{
	public static readonly BindableProperty PaddingProperty = CreatePaddingProperty();

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	static BindableProperty CreatePaddingProperty()
	{
		AccentedControlState.IsInitialized = true;

		return AccentedControlState.IsAppRunning
			? BindableProperty.Create(nameof(Padding), typeof(Thickness), typeof(AccentedControl), Thickness.Zero)
			: throw new InvalidOperationException("The app isn't running yet.");
	}
}