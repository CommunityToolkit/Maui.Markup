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

	[TestCase(true)]
	[TestCase(false)]
	public void Spans_ConditionalList_AddsTheSpanOnlyWhenTheConditionIsTrue(bool isAdmin)
	{
		// Arrange
		Span name = new(), badge = new();

		// Act
		Bindable.Spans(isAdmin ? [name, badge] : [name]);

		// Assert
		Assert.That(Bindable.Spans, Is.EqualTo(isAdmin ? new[] { name, badge } : new[] { name }));
	}

	[Test]
	public void Spans_NullSpan_ThrowsLikeMaui()
	{
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.Spans(new Span(), null!));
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