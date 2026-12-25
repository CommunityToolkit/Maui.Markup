using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class FormattedStringExtensionsTests : BaseMarkupTestFixture<FormattedString>
{
	[Test]
	public void Spans_AddsThemAfterTheOnesAlreadyThere()
	{
		// Arrange
		Span first = new(), second = new();
		Bindable.Spans.Add(first);

		// Act
		Bindable.Spans(second);

		// Assert
		Assert.That(Bindable.Spans, Is.EqualTo(new[] { first, second }));
	}

	[Test]
	public void Spans_NullSpan_IsSkipped()
	{
		// Arrange
		var span = new Span();

		// Act
		Bindable.Spans(null, span, null);

		// Assert
		Assert.That(Bindable.Spans, Is.EqualTo(new[] { span }));
	}

	[Test]
	public void Spans_DerivedFormattedString_ReturnsTheSameFormattedString()
	{
		// Arrange
		var formattedString = new DerivedFromFormattedString();

		// Act
		DerivedFromFormattedString result = formattedString.Spans(new Span());

		// Assert
		Assert.That(result, Is.SameAs(formattedString));
	}

	class DerivedFromFormattedString : FormattedString { }
}