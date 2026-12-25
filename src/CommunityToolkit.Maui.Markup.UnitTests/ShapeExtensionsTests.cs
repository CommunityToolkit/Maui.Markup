using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(Line))]
[TestFixture(typeof(DerivedDashedShape))]
class ShapeExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : Shape, new()
{
	[Test]
	public void StrokeDashArray_Numbers_SetsThem()
	{
		// Arrange
		// Act & Assert
		TestPropertiesSet(control => control.StrokeDashArray(4, 2), (Shape.StrokeDashArrayProperty, new DoubleCollection([4, 2])));
	}

	[Test]
	public void StrokeDashArray_NoNumbers_SetsAnEmptyCollection()
	{
		// Arrange
		Bindable.StrokeDashArray = new DoubleCollection([4, 2]);

		// Act
		Bindable.StrokeDashArray();

		// Assert
		Assert.That(Bindable.StrokeDashArray, Is.Not.Null.And.Empty);
	}

	[TestCase(new double[] { 4 }, new double[] { 4, 4 })]
	[TestCase(new double[] { 4, 2, 1 }, new double[] { 4, 2, 1, 4, 2, 1 })]
	public void StrokeDashArray_OddNumberOfLengths_WritesThemTwice(double[] lengths, double[] expected)
	{
		// Arrange
		// Act
		Bindable.StrokeDashArray(lengths);

		// Assert
		Assert.That(Bindable.StrokeDashArray, Is.EqualTo(expected));
	}

	[Test]
	public void StrokeDashArray_NullArray_ThrowsArgumentNullException()
	{
		// Arrange
		Bindable.StrokeDashArray(4, 2);

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.StrokeDashArray((double[])null!));
		Assert.That(Bindable.StrokeDashArray, Is.EqualTo(new double[] { 4, 2 }));
	}

	[Test]
	public void Fill_Null_ClearsTheBrush()
	{
		// Arrange
		Bindable.Fill = Colors.Red;

		// Act
		Bindable.Fill(null);

		// Assert
		Assert.That(Bindable.Fill, Is.Null);
	}

	[Test]
	public void Stroke_Null_ClearsTheBrush()
	{
		// Arrange
		Bindable.Stroke = Colors.Red;

		// Act
		Bindable.Stroke(null);

		// Assert
		Assert.That(Bindable.Stroke, Is.Null);
	}

	[Test]
	public void Fill_BrushAndLayoutFill_SetDifferentProperties()
	{
		// Arrange
		Bindable.HorizontalOptions = LayoutOptions.Start;
		Bindable.VerticalOptions = LayoutOptions.Start;
		var brush = new SolidColorBrush(Colors.Red);

		// Act
		Bindable.Fill().Fill(brush);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.HorizontalOptions, Is.EqualTo(LayoutOptions.Fill));
			Assert.That(Bindable.VerticalOptions, Is.EqualTo(LayoutOptions.Fill));
			Assert.That(Bindable.Fill, Is.SameAs(brush));
		}
	}
}

class ShapeExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromShape()
	{
		// Arrange
		var control = new DerivedDashedShape();

		// Act
		DerivedDashedShape actual = control.StrokeDashArray(4, 2);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.StrokeDashArray, Is.EqualTo(new double[] { 4, 2 }));
		}
	}
}

class DerivedDashedShape : Shape
{
	public override PathF GetPath() => new();
}