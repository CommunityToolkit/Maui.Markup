using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ImageSourceExtensionsTests : BaseMarkupTestFixture
{
	static readonly Uri address = new("https://example.com/image.png");

	[Test]
	public void FontImageSource_Chain_SetsEveryProperty()
	{
		// Arrange
		var fontImageSource = new FontImageSource();

		// Act & Assert
		TestPropertiesSet<FontImageSource, object?>(
			fontImageSource,
			static source => source.Glyph("g").FontFamily("Icons").Size(24).Color(Colors.Red).FontAutoScalingEnabled(true),
			(FontImageSource.GlyphProperty, "g"),
			(FontImageSource.FontFamilyProperty, "Icons"),
			(FontImageSource.SizeProperty, 24d),
			(FontImageSource.ColorProperty, Colors.Red),
			(FontImageSource.FontAutoScalingEnabledProperty, true));
	}

	[Test]
	public void UriImageSource_Chain_SetsEveryProperty()
	{
		// Arrange
		var uriImageSource = new UriImageSource();

		// Act & Assert
		TestPropertiesSet<UriImageSource, object?>(
			uriImageSource,
			static source => source.Uri(address).CacheValidity(TimeSpan.FromHours(1)).CachingEnabled(false),
			(UriImageSource.UriProperty, address),
			(UriImageSource.CacheValidityProperty, TimeSpan.FromHours(1)),
			(UriImageSource.CachingEnabledProperty, false));
	}

	[Test]
	public void FileImageSource_File_SetsFile()
	{
		// Arrange
		var fileImageSource = new FileImageSource();

		// Act & Assert
		TestPropertiesSet<FileImageSource, object?>(fileImageSource, static source => source.File("image.png"), (FileImageSource.FileProperty, "image.png"));
	}

	[Test]
	public void ImageSourceMethods_Null_ClearTheValue()
	{
		// Arrange
		var fontImageSource = new FontImageSource { Color = Colors.Red, Glyph = "g", FontFamily = "Icons" };
		var uriImageSource = new UriImageSource { Uri = address };
		var fileImageSource = new FileImageSource { File = "image.png" };

		// Act
		fontImageSource.Color(null).Glyph(null).FontFamily(null);
		uriImageSource.Uri(null);
		fileImageSource.File(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(fontImageSource.Color, Is.Null);
			Assert.That(fontImageSource.Glyph, Is.Null);
			Assert.That(fontImageSource.FontFamily, Is.Null);
			Assert.That(uriImageSource.Uri, Is.Null);
			Assert.That(fileImageSource.File, Is.Null);
		}
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public void Glyph_TurkishCulture_KeepsCharactersUnchanged()
	{
		// Act
		var fontImageSource = new FontImageSource().Glyph("iIıİ");

		// Assert
		Assert.That(fontImageSource.Glyph, Is.EqualTo("iIıİ"));
	}

	[Test]
	public void SupportDerivedFromFontImageSource()
	{
		// Arrange
		var fontImageSource = new DerivedFontImageSource();

		// Act
		DerivedFontImageSource returned = fontImageSource.Glyph("g").FontFamily("Icons").Size(24).Color(Colors.Red).FontAutoScalingEnabled(true);

		// Assert
		Assert.That(returned, Is.SameAs(fontImageSource));
	}

	[Test]
	public void Source_ChainedImageSource_SetsImageSource()
	{
		// Arrange
		var fontImageSource = new FontImageSource();

		// Act
		var image = new Image().Source(fontImageSource.Glyph("g"));

		// Assert
		Assert.That(image.Source, Is.SameAs(fontImageSource));
	}

	[Test]
	public void IsAnimationPlaying_AfterSource_SetsBoth()
	{
		// Act
		var image = new Image().Source("animation.gif").IsAnimationPlaying(true);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((FileImageSource)image.Source).File, Is.EqualTo("animation.gif"));
			Assert.That(image.IsAnimationPlaying, Is.True);
		}
	}

	sealed class DerivedFontImageSource : FontImageSource;
}