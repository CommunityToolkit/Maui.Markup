using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SpanExtensionsTests : BaseMarkupTestFixture<Span>
{
	[Test]
	public void Text_SetsText()
	{
		// Act & Assert
		TestPropertiesSet(span => span.Text("Text"), (Span.TextProperty, "Text"));
	}

	[Test]
	public void TextAndTextColor_SetsBoth()
	{
		// Act & Assert
		TestPropertiesSet(span => span.Text("Text", Colors.Red), (Span.TextProperty, (object?)"Text"), (Span.TextColorProperty, Colors.Red));
	}

	[Test]
	public void Style_MauiStyle_SetsStyle()
	{
		// Arrange
		var style = new Style(typeof(Span));

		// Act & Assert
		TestPropertiesSet(span => span.Style(style), (Span.StyleProperty, style));
	}

	[Test]
	public void Style_TypedStyle_SetsItsMauiStyle()
	{
		// Arrange
		var style = new Style<Span>((Span.TextColorProperty, Colors.Red));

		// Act
		Bindable.Style(style);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Style, Is.SameAs(style.MauiStyle));
			Assert.That(Bindable.TextColor, Is.EqualTo(Colors.Red));
		}
	}

	[Test]
	public void Style_Null_RemovesStyle()
	{
		// Arrange
		Bindable.Style(new Style<Span>((Span.TextColorProperty, Colors.Red)));

		// Act
		Bindable.Style(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Style, Is.Null);
			Assert.That(Bindable.TextColor, Is.Null);
		}
	}

	[Test]
	public void Style_StyleOfSpanOnADerivedSpan_AppliesItsSetters()
	{
		// Act
		var span = new DerivedFromSpan().Style(new Style<Span>((Span.TextColorProperty, Colors.Red)));

		// Assert
		Assert.That(span.TextColor, Is.EqualTo(Colors.Red));
	}

	[Test]
	public void Underline_AddsUnderline()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Underline(), (Span.TextDecorationsProperty, TextDecorations.None, TextDecorations.Underline));
	}

	[Test]
	public void Underline_WithStrikethrough_KeepsBoth()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Underline(), (Span.TextDecorationsProperty, TextDecorations.Strikethrough, TextDecorations.Underline | TextDecorations.Strikethrough));
	}

	[Test]
	public void Strikethrough_AddsStrikethrough()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Strikethrough(), (Span.TextDecorationsProperty, TextDecorations.None, TextDecorations.Strikethrough));
	}

	[Test]
	public void Strikethrough_WithUnderline_KeepsBoth()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Strikethrough(), (Span.TextDecorationsProperty, TextDecorations.Underline, TextDecorations.Underline | TextDecorations.Strikethrough));
	}

	[Test]
	public void Uppercase_SetsUppercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Uppercase(), (Span.TextTransformProperty, TextTransform.None, TextTransform.Uppercase));
	}

	[Test]
	public void Lowercase_SetsLowercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Lowercase(), (Span.TextTransformProperty, TextTransform.None, TextTransform.Lowercase));
	}

	[Test]
	public void TextMethods_DerivedSpan_ReturnTheSameSpan()
	{
		// Arrange
		var span = new DerivedFromSpan();

		// Act
		DerivedFromSpan result = span
			.Text("Text")
			.Text("Text", Colors.Red)
			.TextColor(Colors.Red)
			.BackgroundColor(Colors.Blue)
			.Style(new Style<DerivedFromSpan>())
			.Underline()
			.Strikethrough()
			.Uppercase()
			.Lowercase()
			.Hyperlink(new Uri("https://example.com/"));

		// Assert
		Assert.That(result, Is.SameAs(span));
	}

	class DerivedFromSpan : Span { }
}