using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

class LabelExtensionsTests : BaseMarkupTestFixture<Label>
{
	[Test]
	public void FormattedTextSingleSpan()
	{
		Bindable.FormattedText = null;
		Bindable.FormattedText(
			new Span { BackgroundColor = Colors.Blue }
		);

		var spans = Bindable.FormattedText?.Spans;
		Assert.That(spans?.Count == 1 && spans[0].BackgroundColor == Colors.Blue);
	}

	[Test]
	public void FormattedTextMultipleSpans()
	{
		Bindable.FormattedText = null;
		Bindable.FormattedText(
			new Span { BackgroundColor = Colors.Blue },
			new Span { BackgroundColor = Colors.Green }
		);

		var spans = Bindable.FormattedText?.Spans;
		Assert.That(spans?.Count == 2 && spans[0].BackgroundColor == Colors.Blue && spans[1].BackgroundColor == Colors.Green);
	}

	[Test]
	public void SupportDerivedFromBindable()
	{
		Assert.That(new DerivedFromLabel()
					.TextStart()
					.TextCenterHorizontal()
					.TextEnd()
					.TextTop()
					.TextCenterVertical()
					.TextBottom()
					.TextCenter()
					.FontSize(8.0)
					.Bold()
					.Italic()
					.FormattedText(),
					Is.InstanceOf<DerivedFromLabel>());
	}

	[Test]
	public void AddSpans_NoFormattedText_CreatesItWithTheSpans()
	{
		// Arrange
		var span = new Span();

		// Act
		Bindable.AddSpans(span);

		// Assert
		Assert.That(Bindable.FormattedText?.Spans, Is.EqualTo(new[] { span }));
	}

	[Test]
	public void AddSpans_CalledTwice_AppendsToTheSameFormattedString()
	{
		// Arrange
		Span first = new(), second = new(), third = new();
		Bindable.AddSpans(first);
		var formattedString = Bindable.FormattedText;

		// Act
		Bindable.AddSpans(second, third);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.FormattedText, Is.SameAs(formattedString));
			Assert.That(Bindable.FormattedText?.Spans, Is.EqualTo(new[] { first, second, third }));
		}
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AddSpans_ConditionalList_AddsTheSpanOnlyWhenTheConditionIsTrue(bool isNew)
	{
		// Arrange
		Span name = new(), badge = new();
		Bindable.FormattedText(name);

		// Act
		Bindable.AddSpans(isNew ? [badge] : []);

		// Assert
		Assert.That(Bindable.FormattedText?.Spans, Is.EqualTo(isNew ? new[] { name, badge } : new[] { name }));
	}

	[Test]
	public void AddSpans_NullSpan_ThrowsLikeMaui()
	{
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.AddSpans(new Span(), null!));
	}

	[Test]
	public void AddSpans_NothingToAdd_KeepsText()
	{
		// Arrange
		Bindable.Text = "No items";

		// Act
		Bindable.AddSpans().AddSpans([]);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Text, Is.EqualTo("No items"));
			Assert.That(Bindable.FormattedText, Is.Null);
		}
	}

	[Test]
	public void Underline_AddsUnderline()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Underline(), (Label.TextDecorationsProperty, TextDecorations.None, TextDecorations.Underline));
	}

	[Test]
	public void Underline_WithStrikethrough_KeepsBoth()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Underline(), (Label.TextDecorationsProperty, TextDecorations.Strikethrough, TextDecorations.Underline | TextDecorations.Strikethrough));
	}

	[Test]
	public void Strikethrough_AddsStrikethrough()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Strikethrough(), (Label.TextDecorationsProperty, TextDecorations.None, TextDecorations.Strikethrough));
	}

	[Test]
	public void Strikethrough_WithUnderline_KeepsBoth()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Strikethrough(), (Label.TextDecorationsProperty, TextDecorations.Underline, TextDecorations.Underline | TextDecorations.Strikethrough));
	}

	[Test]
	public void Uppercase_SetsUppercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Uppercase(), (Label.TextTransformProperty, TextTransform.None, TextTransform.Uppercase));
	}

	[Test]
	public void Lowercase_SetsLowercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Lowercase(), (Label.TextTransformProperty, TextTransform.None, TextTransform.Lowercase));
	}

	[Test]
	public void TextMethods_DerivedLabel_ReturnTheSameLabel()
	{
		// Arrange
		var label = new DerivedFromLabel();

		// Act
		DerivedFromLabel result = label
			.Text("Text")
			.FontFamily("OpenSans")
			.CharacterSpacing(1)
			.LineBreakMode(LineBreakMode.TailTruncation)
			.MaxLines(2)
			.AddSpans(new Span())
			.Underline()
			.Strikethrough()
			.Uppercase()
			.Lowercase()
			.Hyperlink(new Uri("https://example.com/"));

		// Assert
		Assert.That(result, Is.SameAs(label));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	public void CharacterSpacingAndLineHeight_CommaDecimalCulture_KeepTheirValues(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);

		// Act
		Bindable.CharacterSpacing(1.5).LineHeight(1.4);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.CharacterSpacing, Is.EqualTo(1.5));
			Assert.That(Bindable.LineHeight, Is.EqualTo(1.4));
		}
	}

	class DerivedFromLabel : Label { }
}