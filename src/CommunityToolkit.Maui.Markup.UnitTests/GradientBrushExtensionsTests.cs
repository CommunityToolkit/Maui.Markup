using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(LinearGradientBrush))]
[TestFixture(typeof(RadialGradientBrush))]
[TestFixture(typeof(DerivedStopsBrush))]
class GradientBrushExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : GradientBrush, new()
{
	[Test]
	public void GradientStops_Stops_ReplacesTheOldOnes()
	{
		// Arrange
		Bindable.GradientStops = [new GradientStop(Colors.Black, 0)];
		var first = new GradientStop(Colors.Red, 0);
		var second = new GradientStop(Colors.Blue, 1);

		// Act
		var actual = Bindable.GradientStops(first, second);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.GradientStops, Is.EqualTo(new[] { first, second }));
		}
	}

	[Test]
	public void GradientStops_Null_SetsAnEmptyCollection()
	{
		// Arrange
		Bindable.GradientStops = [new GradientStop(Colors.Black, 0)];

		// Act
		Bindable.GradientStops(null);

		// Assert
		Assert.That(Bindable.GradientStops, Is.Not.Null.And.Empty);
	}

	[Test]
	public void GradientStop_ColorAndOffset_AddsAStop()
	{
		// Arrange
		var first = new GradientStop(Colors.Black, 0);
		Bindable.GradientStops = [first];

		// Act
		var actual = Bindable.GradientStop(Colors.Red, 0.25);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.GradientStops, Has.Count.EqualTo(2));
			Assert.That(Bindable.GradientStops[0], Is.SameAs(first));
			Assert.That(Bindable.GradientStops[1].Color, Is.EqualTo(Colors.Red));
			Assert.That(Bindable.GradientStops[1].Offset, Is.EqualTo(0.25f));
		}
	}

	[Test]
	public void GradientStop_NullColor_ThrowsAndAddsNothing()
	{
		// Arrange
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.GradientStop(null!, 0.5));
		Assert.That(Bindable.GradientStops, Is.Empty);
	}
}

class GradientBrushExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromGradientBrush()
	{
		// Arrange
		var control = new DerivedStopsBrush();

		// Act
		DerivedStopsBrush actual = control.GradientStops(new GradientStop(Colors.Red, 0)).GradientStop(Colors.Blue, 1);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.GradientStops, Has.Count.EqualTo(2));
		}
	}
}

class DerivedStopsBrush : LinearGradientBrush;
