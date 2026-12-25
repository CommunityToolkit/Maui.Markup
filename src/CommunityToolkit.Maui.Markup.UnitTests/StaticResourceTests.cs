using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.MarkupValues;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// DeviceInfo.Current is one object for the whole process
[NonParallelizable]
class StaticResourceTests : BaseMarkupTestFixture
{
	// Off with NativeAOT and TrimMode=full: .NET MAUI then converts values only with type converters
	const string reflectionCastSwitch = "Microsoft.Maui.RuntimeFeature.IsImplicitCastOperatorsUsageViaReflectionSupported";

	IDeviceInfo? originalDeviceInfo;

	static ResourceDictionary AppResources => Application.Current?.Resources ?? throw new InvalidOperationException("Setup creates the app");

	[SetUp]
	public override void Setup()
	{
		base.Setup();
		originalDeviceInfo = DeviceInfo.Current;
	}

	[TearDown]
	public override void TearDown()
	{
		AppContext.SetSwitch(reflectionCastSwitch, true);
		MockDeviceInfo.SetCurrent(null, originalDeviceInfo);
		base.TearDown();
	}

	[Test]
	public void StaticResource_KeyInTheApp_ReturnsTheResource()
	{
		// Arrange
		var headline = new Style(typeof(Label));
		AppResources.Add("Primary", Colors.Teal);
		AppResources.Add("BodySize", 14.0);
		AppResources.Add("Headline", headline);
		AppResources.MergedDictionaries.Add(new ResourceDictionary { { "Merged", new Thickness(8) } });

		// Act
		var primary = StaticResource<Color>("Primary");
		var bodySize = StaticResource<double>("BodySize");
		var style = StaticResource<Style>("Headline");
		var padding = StaticResource<Thickness>("Merged");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(primary, Is.EqualTo(Colors.Teal));
			Assert.That(bodySize, Is.EqualTo(14.0));
			Assert.That(style, Is.SameAs(headline));
			Assert.That(padding, Is.EqualTo(new Thickness(8)));
		}
	}

	[Test]
	public void StaticResource_MissingKey_ThrowsWithTheKey()
	{
		// Arrange
		const string expectedMessage = "StaticResource not found for key Primary. Add it to the app's Resources before this code runs: a dictionary that is still being built isn't in them yet. The resources of a page or another parent aren't searched: call DynamicResource on the element for those.";
		var label = new Label();
		var style = new Style<Label>();

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => StaticResource<Color>("Primary"), Throws.TypeOf<KeyNotFoundException>().With.Message.EqualTo(expectedMessage));
			Assert.That(() => label.StaticResource(Label.TextColorProperty, "Primary"), Throws.TypeOf<KeyNotFoundException>().With.Message.EqualTo(expectedMessage));
			Assert.That(() => style.StaticResource(Label.TextColorProperty, "Primary"), Throws.TypeOf<KeyNotFoundException>().With.Message.EqualTo(expectedMessage));
		}
	}

	[Test]
	public void StaticResource_ResourceOfAnotherType_ThrowsWithTheKeyAndBothTypes()
	{
		// Arrange
		// As object, so that MCTM021 doesn't report the mistake that this test makes on purpose
		object teal = Colors.Teal;
		AppResources.Add("Primary", teal);

		// Act & Assert
		Assert.That(() => StaticResource<Brush>("Primary"), Throws.TypeOf<InvalidCastException>().With.Message.EqualTo("The resource for key Primary is Microsoft.Maui.Graphics.Color, not Microsoft.Maui.Controls.Brush."));
	}

	[Test]
	public void StaticResource_BeforeTheAppExists_ThrowsWithTheKey()
	{
		// Arrange
		const string expectedMessage = "StaticResource can't look up key Primary, because the app doesn't exist yet (Application.Current is null). Create the page in the app's CreateWindow, or call DynamicResource on the element.";
		var label = new Label();
		var style = new Style<Label>();
		Application.Current = null;

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => StaticResource<Color>("Primary"), Throws.InvalidOperationException.With.Message.EqualTo(expectedMessage));
			Assert.That(() => label.StaticResource(Label.TextColorProperty, "Primary"), Throws.InvalidOperationException.With.Message.EqualTo(expectedMessage));
			Assert.That(() => style.StaticResource(Label.TextColorProperty, "Primary"), Throws.InvalidOperationException.With.Message.EqualTo(expectedMessage));
		}
	}

	[Test]
	public void StaticResource_NullKeyOrProperty_ThrowsArgumentNullException()
	{
		// Arrange
		var label = new Label();
		var style = new Style<Label>();
		var resources = new ResourceDictionary();

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
			Assert.That(() => StaticResource<Color>(null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("key"));
			Assert.That(() => label.StaticResource(Label.TextColorProperty, null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("key"));
			Assert.That(() => label.StaticResource(null, "Primary"), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("property"));
			Assert.That(() => style.StaticResource(Label.TextColorProperty, null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("key"));
			Assert.That(() => style.StaticResource(null, "Primary"), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("property"));
			Assert.That(() => resources.TryGetValue(null, out Color? _), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("key"));
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.
		}
	}

	[TestCase(false)]
	[TestCase(true)]
	public void ElementStaticResource_KeyInTheApp_SetsTheProperty(bool isAppTrimmed)
	{
		// Arrange
		AppContext.SetSwitch(reflectionCastSwitch, !isAppTrimmed);
		AppResources.Add("Primary", Colors.Teal);
		AppResources.Add("Headline", new Style<Label>(Label.FontSizeProperty, 32.0).MauiStyle);
		var label = new Label();

		// Act
		var returnedLabel = label
			.StaticResource(Label.TextColorProperty, "Primary")
			.StaticResource(VisualElement.BackgroundProperty, "Primary")
			.StaticResource(VisualElement.StyleProperty, "Headline");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(returnedLabel, Is.SameAs(label));
			Assert.That(label.TextColor, Is.EqualTo(Colors.Teal));
			Assert.That(label.Background, Is.EqualTo(new SolidColorBrush(Colors.Teal)));
			Assert.That(label.FontSize, Is.EqualTo(32));
		}
	}

	[Test]
	public void ElementStaticResource_KeyInTheElementAndTheApp_UsesTheElement()
	{
		// Arrange
		AppResources.Add("Primary", Colors.Teal);
		AppResources.Add("Secondary", Colors.Red);
		var label = new Label { Resources = new ResourceDictionary { { "Primary", Colors.Orange } } };

		// Act
		label.StaticResource(Label.TextColorProperty, "Primary")
			.StaticResource(VisualElement.BackgroundColorProperty, "Secondary");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.TextColor, Is.EqualTo(Colors.Orange));
			Assert.That(label.BackgroundColor, Is.EqualTo(Colors.Red));
		}
	}

	[Test]
	public void ElementStaticResource_ObjectWithoutResources_UsesTheApp()
	{
		// Arrange
		AppResources.Add("Primary", Colors.Teal);

		// Act
		var span = new Span().StaticResource(Span.TextColorProperty, "Primary");

		// Assert
		Assert.That(span.TextColor, Is.EqualTo(Colors.Teal));
	}

	[Test]
	public void ElementStaticResource_ResourceOfAnotherType_KeepsTheValueLikeSet()
	{
		// Arrange
		// As object, so that MCTM021 doesn't report the mistake that this test makes on purpose
		object brush = new SolidColorBrush(Colors.Teal);
		AppResources.Add("PrimaryBrush", brush);
		var label = new Label().TextColor(Colors.Red);
		var setLabel = new Label().TextColor(Colors.Red);

		// Act
		label.StaticResource(Label.TextColorProperty, "PrimaryBrush");
		setLabel.Set(Label.TextColorProperty, AppResources["PrimaryBrush"]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.TextColor, Is.EqualTo(Colors.Red));
			Assert.That(setLabel.TextColor, Is.EqualTo(Colors.Red));
		}
	}

	[Test]
	public void ElementStaticResource_ResourceChangesLater_KeepsTheValue()
	{
		// Arrange
		AppResources["Primary"] = Colors.Teal;
		var label = new Label().StaticResource(Label.TextColorProperty, "Primary");

		// Act
		AppResources["Primary"] = Colors.Red;

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Teal));
	}

	[Test]
	public void SupportDerivedFromLabel()
	{
		// Arrange
		AppResources.Add("Primary", Colors.Teal);

		// Act
		DerivedFromLabel label = new DerivedFromLabel()
			.StaticResource(Label.TextColorProperty, "Primary")
			.StaticResource(VisualElement.BackgroundColorProperty, "Primary");

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Teal));
	}

	[TestCase(false)]
	[TestCase(true)]
	public void StyleStaticResource_KeyInTheApp_AddsASetter(bool isAppTrimmed)
	{
		// Arrange
		AppContext.SetSwitch(reflectionCastSwitch, !isAppTrimmed);
		AppResources.Add("Primary", Colors.Teal);
		var style = new Style<Label>();

		// Act
		var returnedStyle = style
			.StaticResource(Label.TextColorProperty, "Primary")
			.StaticResource(VisualElement.BackgroundProperty, "Primary");
		var label = new Label().Style(style);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(returnedStyle, Is.SameAs(style));
			Assert.That(label.TextColor, Is.EqualTo(Colors.Teal));
			Assert.That(label.Background, Is.EqualTo(new SolidColorBrush(Colors.Teal)));
		}
	}

	[TestCase(false)]
	[TestCase(true)]
	public void MarkupStyleUnderAKey_EveryWayToUseIt_AppliesTheStyle(bool isAppTrimmed)
	{
		// Arrange
		AppContext.SetSwitch(reflectionCastSwitch, !isAppTrimmed);
		AppResources.Add("Headline", new Style<Label>(Label.FontSizeProperty, 32.0));

		// Act
		var style = StaticResource<Style>("Headline");
		var markupStyle = StaticResource<Style<Label>>("Headline");
		var wasFound = AppResources.TryGetValue("Headline", out Style? foundStyle);
		var staticLabel = new Label().StaticResource(VisualElement.StyleProperty, "Headline");
		var dynamicLabel = new Label().DynamicResource(VisualElement.StyleProperty, "Headline");
		dynamicLabel.Parent = Application.Current;
		var setLabel = new Label().Set(VisualElement.StyleProperty, AppResources["Headline"]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(style, Is.SameAs(markupStyle.MauiStyle));
			Assert.That(wasFound, Is.True);
			Assert.That(foundStyle, Is.SameAs(style));
			Assert.That(staticLabel.FontSize, Is.EqualTo(32));
			Assert.That(dynamicLabel.FontSize, Is.EqualTo(32));
			Assert.That(setLabel.FontSize, Is.EqualTo(32));
		}
	}

	[Test]
	public void StyleStaticResource_ColorsMergedBeforeTheStylesAreCreated_FindsTheColor()
	{
		// Arrange
		AppResources.MergedDictionaries.Add(new AppColors());

		// Act
		AppResources.MergedDictionaries.Add(new AppLabelStyles());
		var label = new Label().StaticResource(VisualElement.StyleProperty, "Headline");

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Teal));
	}

	[TestCase("Phone", 14.0)]
	[TestCase("Tablet", 20.0)]
	[TestCase("Desktop", 16.0)]
	public void OnIdiomResource_EveryLookup_FindsTheValueOfTheIdiom(string idiom, double expectedSize)
	{
		// Arrange
		MockDeviceInfo.SetCurrent(null, new MockDeviceInfo(DevicePlatform.Unknown, DeviceIdiom.Create(idiom)));
		AppResources.Add("BodySize", new OnIdiom<double> { Default = 16, Phone = 14, Tablet = 20 });

		// Act
		var size = StaticResource<double>("BodySize");
		var wasFound = AppResources.TryGetValue("BodySize", out double foundSize);
		var label = new Label().StaticResource(Label.FontSizeProperty, "BodySize");
		var styledLabel = new Label().Style(new Style<Label>().StaticResource(Label.FontSizeProperty, "BodySize"));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.EqualTo(expectedSize));
			Assert.That(wasFound, Is.True);
			Assert.That(foundSize, Is.EqualTo(expectedSize));
			Assert.That(label.FontSize, Is.EqualTo(expectedSize));
			Assert.That(styledLabel.FontSize, Is.EqualTo(expectedSize));
		}
	}

	[TestCase("Android", 14.0)]
	[TestCase("WinUI", 16.0)]
	public void OnPlatformResource_EveryLookup_FindsTheValueOfThePlatform(string platform, double expectedSize)
	{
		// Arrange
		MockDeviceInfo.SetCurrent(null, new MockDeviceInfo(DevicePlatform.Create(platform), DeviceIdiom.Unknown));
		AppResources.Add("BodySize", new OnPlatform<double> { Default = 16, Platforms = { new On { Platform = ["Android"], Value = 14.0 } } });

		// Act
		var size = StaticResource<double>("BodySize");
		var wasFound = AppResources.TryGetValue("BodySize", out double foundSize);
		var label = new Label().StaticResource(Label.FontSizeProperty, "BodySize");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(size, Is.EqualTo(expectedSize));
			Assert.That(wasFound, Is.True);
			Assert.That(foundSize, Is.EqualTo(expectedSize));
			Assert.That(label.FontSize, Is.EqualTo(expectedSize));
		}
	}

	[Test]
	public void OnPlatformResource_NoValueForThePlatform_IsNullOrZero()
	{
		// Arrange
		MockDeviceInfo.SetCurrent(null, new MockDeviceInfo(DevicePlatform.WinUI, DeviceIdiom.Unknown));
		AppResources.Add("BodyFont", new OnPlatform<string> { Platforms = { new On { Platform = ["Android"], Value = "Roboto" } } });
		AppResources.Add("BodySize", new OnPlatform<double> { Platforms = { new On { Platform = ["Android"], Value = 14.0 } } });

		// Act
		var fontFamily = StaticResource<string>("BodyFont");
		var wasFontFamilyFound = AppResources.TryGetValue("BodyFont", out string? foundFontFamily);
		var size = StaticResource<double>("BodySize");
		var wasSizeFound = AppResources.TryGetValue("BodySize", out double foundSize);
		var label = new Label()
			.StaticResource(Label.FontFamilyProperty, "BodyFont")
			.StaticResource(Label.FontSizeProperty, "BodySize");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(fontFamily, Is.Null);
			Assert.That(wasFontFamilyFound, Is.False);
			Assert.That(foundFontFamily, Is.Null);
			Assert.That(label.FontFamily, Is.Null);
			Assert.That(size, Is.Zero);
			Assert.That(wasSizeFound, Is.True);
			Assert.That(foundSize, Is.Zero);
			Assert.That(label.FontSize, Is.Zero);
		}
	}

	[Test]
	public void TryGetValue_MissingKeyOrAnotherType_ReturnsFalse()
	{
		// Arrange
		var resources = new ResourceDictionary { { "Primary", Colors.Teal } };

		// Act
		var foundMissingKey = resources.TryGetValue("Secondary", out Color? secondary);
		var foundAnotherType = resources.TryGetValue("Primary", out double size);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(foundMissingKey, Is.False);
			Assert.That(secondary, Is.Null);
			Assert.That(foundAnotherType, Is.False);
			Assert.That(size, Is.Zero);
		}
	}

	[Test]
	public void TryGetValue_KeyInTheDictionaryOrAMergedOne_ReturnsTheResource()
	{
		// Arrange
		var resources = new ResourceDictionary { { "Primary", Colors.Teal } };
		resources.MergedDictionaries.Add(new ResourceDictionary { { "BodySize", 14.0 } });

		// Act
		var foundPrimary = resources.TryGetValue("Primary", out Color? primary);
		var foundSize = resources.TryGetValue<double>("BodySize", out var size);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(foundPrimary, Is.True);
			Assert.That(primary, Is.EqualTo(Colors.Teal));
			Assert.That(foundSize, Is.True);
			Assert.That(size, Is.EqualTo(14.0));
		}
	}

	[TestCase("en-US")]
	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public void Lookups_KeysThatDifferOnlyInCaseOrDot_FindTheirOwnResource(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(cultureName);
		string[] keys = ["TITLE", "title", "Title", "I", "i", "İ", "ı"];
		foreach (var key in keys)
		{
			AppResources.Add(key, $"value of {key}");
		}

		// Act
		var values = keys.Select(static key => StaticResource<string>(key)).ToList();
		var texts = keys.Select(static key => new Label().StaticResource(Label.TextProperty, key).Text).ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(values, Is.EqualTo(keys.Select(static key => $"value of {key}")));
			Assert.That(texts, Is.EqualTo(values));
		}
	}

	class DerivedFromLabel : Label;

	class AppColors : ResourceDictionary
	{
		public AppColors() => Add("Primary", Colors.Teal);
	}

	class AppLabelStyles : ResourceDictionary
	{
		public AppLabelStyles() => Add("Headline", new Style<Label>().StaticResource(Label.TextColorProperty, "Primary"));
	}
}