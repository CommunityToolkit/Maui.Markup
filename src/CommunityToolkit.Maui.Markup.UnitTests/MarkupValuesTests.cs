using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.MarkupValues;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// DeviceInfo.Current is one object for the whole process
[NonParallelizable]
class MarkupValuesTests : BaseMarkupTestFixture
{
	static readonly DevicePlatform[] platforms = [DevicePlatform.Android, DevicePlatform.iOS, DevicePlatform.MacCatalyst, DevicePlatform.WinUI, DevicePlatform.Tizen, DevicePlatform.Unknown];
	static readonly DeviceIdiom[] idioms = [DeviceIdiom.Phone, DeviceIdiom.Tablet, DeviceIdiom.Desktop, DeviceIdiom.TV, DeviceIdiom.Watch, DeviceIdiom.Unknown];

	IDeviceInfo? originalDeviceInfo;

	[SetUp]
	public override void Setup()
	{
		base.Setup();
		originalDeviceInfo = DeviceInfo.Current;
	}

	[TearDown]
	public override void TearDown()
	{
		MockDeviceInfo.SetCurrent(null, originalDeviceInfo);
		base.TearDown();
	}

	[TestCaseSource(nameof(platforms))]
	public void OnPlatform_ValueForEachPlatform_ReturnsTheOneOfTheCurrentPlatform(DevicePlatform platform)
	{
		// Arrange
		RunOn(platform);
		var (expectedSize, expectedText) = platform.ToString() switch
		{
			"Android" => (1.0, "android"),
			"iOS" => (2.0, "iOS"),
			"MacCatalyst" => (3.0, "macCatalyst"),
			"WinUI" => (4.0, "windows"),
			_ => (15.0, "default")
		};

		// Act
		var size = OnPlatform(15.0, android: 1, iOS: 2, macCatalyst: 3, windows: 4);
		var text = OnPlatform("default", android: "android", iOS: "iOS", macCatalyst: "macCatalyst", windows: "windows");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.EqualTo(expectedSize));
			Assert.That(text, Is.EqualTo(expectedText));
		}
	}

	[TestCaseSource(nameof(platforms))]
	public void OnPlatform_NoValueForThePlatform_ReturnsTheDefault(DevicePlatform platform)
	{
		// Arrange
		RunOn(platform);

		// Act
		var size = OnPlatform(15.0);
		var text = OnPlatform("default");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.EqualTo(15.0));
			Assert.That(text, Is.EqualTo("default"));
		}
	}

	[Test]
	public void OnPlatform_OnlyAnIosValueOnMacCatalyst_ReturnsTheDefault()
	{
		// Arrange
		RunOn(DevicePlatform.MacCatalyst);

		// Act
		var size = OnPlatform(15.0, iOS: 14);

		// Assert
		Assert.That(size, Is.EqualTo(15.0));
	}

	[Test]
	public void OnPlatform_ZeroFalseOrEmptyValue_IsNotReplacedByTheDefault()
	{
		// Arrange
		RunOn(DevicePlatform.Android);

		// Act
		var size = OnPlatform(15.0, android: 0);
		var isVisible = OnPlatform(true, android: false);
		var padding = OnPlatform(new Thickness(8), android: Thickness.Zero);
		var text = OnPlatform("default", android: "");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.Zero);
			Assert.That(isVisible, Is.False);
			Assert.That(padding, Is.EqualTo(Thickness.Zero));
			Assert.That(text, Is.Empty);
		}
	}

	[Test]
	public void OnPlatform_ValuesThatConvertToTheTypeOfTheDefault_AreConverted()
	{
		// Arrange
		RunOn(DevicePlatform.iOS);

		// Act
		var padding = OnPlatform(new Thickness(8), iOS: 16);
		var image = OnPlatform<ImageSource?>(null, iOS: "back.png");
		var background = OnPlatform<Brush>(Colors.White, iOS: Colors.Red);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(padding, Is.EqualTo(new Thickness(16)));
			Assert.That(image, Is.InstanceOf<FileImageSource>());
			Assert.That(background, Is.EqualTo(new SolidColorBrush(Colors.Red)));
		}
	}

	[Test]
	public void OnPlatform_NullOrDefaultForThePlatform_ReturnsTheDefaultAndPairsReturnNull()
	{
		// Arrange
		RunOn(DevicePlatform.Android);
		var cardShadow = new Shadow();

		// Act
		var shadow = OnPlatform(cardShadow, android: null);
		var padding = OnPlatform(new Thickness(8), android: default);
		var shadowFromPairs = OnPlatform(cardShadow, (DevicePlatform.Android, null));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(shadow, Is.SameAs(cardShadow));
			Assert.That(padding, Is.EqualTo(new Thickness(8)));
			Assert.That(shadowFromPairs, Is.Null);
		}
	}

	[Test]
	public void OnPlatform_Pairs_ReturnsTheFirstForThePlatformOrTheDefault()
	{
		// Arrange
		RunOn(DevicePlatform.Tizen);

		// Act
		var size = OnPlatform(15.0, (DevicePlatform.Android, 1), (DevicePlatform.Tizen, 2), (DevicePlatform.Tizen, 3));
		var otherSize = OnPlatform(15.0, (DevicePlatform.Android, 1), (DevicePlatform.Create("Web"), 2));
		var text = OnPlatform("default", (DevicePlatform.Tizen, "tizen"));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.EqualTo(2.0));
			Assert.That(otherSize, Is.EqualTo(15.0));
			Assert.That(text, Is.EqualTo("tizen"));
		}
	}

	[TestCaseSource(nameof(idioms))]
	public void OnIdiom_ValueForEachIdiom_ReturnsTheOneOfTheCurrentIdiom(DeviceIdiom idiom)
	{
		// Arrange
		RunOn(idiom);
		var (expectedSize, expectedText) = idiom.ToString() switch
		{
			"Phone" => (1.0, "phone"),
			"Tablet" => (2.0, "tablet"),
			"Desktop" => (3.0, "desktop"),
			"TV" => (4.0, "tv"),
			"Watch" => (5.0, "watch"),
			_ => (15.0, "default")
		};

		// Act
		var size = OnIdiom(15.0, phone: 1, tablet: 2, desktop: 3, tv: 4, watch: 5);
		var text = OnIdiom("default", phone: "phone", tablet: "tablet", desktop: "desktop", tv: "tv", watch: "watch");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.EqualTo(expectedSize));
			Assert.That(text, Is.EqualTo(expectedText));
		}
	}

	[TestCaseSource(nameof(idioms))]
	public void OnIdiom_NoValueForTheIdiom_ReturnsTheDefault(DeviceIdiom idiom)
	{
		// Arrange
		RunOn(idiom);

		// Act
		var padding = OnIdiom(new Thickness(8));
		var text = OnIdiom("default");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(padding, Is.EqualTo(new Thickness(8)));
			Assert.That(text, Is.EqualTo("default"));
		}
	}

	[Test]
	public void OnIdiom_NullAsTheDefault_IsUsedForTheIdiomThatIsNotNamed()
	{
		// Arrange
		var cardShadow = new Shadow();

		// Act
		RunOn(DeviceIdiom.Phone);
		var phoneShadow = OnIdiom<Shadow?>(null, tablet: cardShadow, desktop: cardShadow);
		RunOn(DeviceIdiom.Tablet);
		var tabletShadow = OnIdiom<Shadow?>(null, tablet: cardShadow, desktop: cardShadow);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(phoneShadow, Is.Null);
			Assert.That(tabletShadow, Is.SameAs(cardShadow));
		}
	}

	[Test]
	public void OnIdiom_ZeroOrFalseValue_IsNotReplacedByTheDefault()
	{
		// Arrange
		RunOn(DeviceIdiom.Tablet);

		// Act
		var size = OnIdiom(15.0, tablet: 0);
		var isVisible = OnIdiom(true, tablet: false);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.Zero);
			Assert.That(isVisible, Is.False);
		}
	}

	[TestCase("en-US")]
	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	public void OnPlatformAndOnIdiom_AnyCulture_FindTheValue(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(cultureName);
		MockDeviceInfo.SetCurrent(null, new MockDeviceInfo(DevicePlatform.Create("WinUI"), DeviceIdiom.Create("Desktop")));

		// Act
		var size = OnPlatform(1.5, windows: 2.5);
		var padding = OnIdiom(new Thickness(1.5), desktop: new Thickness(2.5));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.EqualTo(2.5));
			Assert.That(padding, Is.EqualTo(new Thickness(2.5)));
		}
	}

	[Test]
	public void Values_InSettersSetAndStyle_SetTheProperty()
	{
		// Arrange
		MockDeviceInfo.SetCurrent(null, new MockDeviceInfo(DevicePlatform.iOS, DeviceIdiom.Tablet));

		// Act
		var label = new Label()
			.FontSize(OnPlatform(15, iOS: 14))
			.TextColor(OnPlatform(Colors.Black, iOS: Colors.Gray))
			.Background(OnPlatform(Colors.White, iOS: Colors.Red))
			.Set(Label.LineHeightProperty, OnIdiom(1.0, tablet: 1.5))
			.Style(new Style<Label>()
				.Add(Label.CharacterSpacingProperty, OnPlatform(1.0, iOS: 2))
				.Add(Label.HorizontalTextAlignmentProperty, OnIdiom(TextAlignment.Start, tablet: TextAlignment.Center)));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.FontSize, Is.EqualTo(14));
			Assert.That(label.TextColor, Is.EqualTo(Colors.Gray));
			Assert.That(label.Background, Is.EqualTo(new SolidColorBrush(Colors.Red)));
			Assert.That(label.LineHeight, Is.EqualTo(1.5));
			Assert.That(label.CharacterSpacing, Is.EqualTo(2));
			Assert.That(label.HorizontalTextAlignment, Is.EqualTo(TextAlignment.Center));
		}
	}

	static void RunOn(DevicePlatform platform) => MockDeviceInfo.SetCurrent(null, new MockDeviceInfo(platform, DeviceIdiom.Unknown));

	static void RunOn(DeviceIdiom idiom) => MockDeviceInfo.SetCurrent(null, new MockDeviceInfo(DevicePlatform.Unknown, idiom));
}
