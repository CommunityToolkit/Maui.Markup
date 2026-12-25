using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(Border))]
[TestFixture(typeof(DerivedBorder))]
class BorderExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : Border, new()
{
	[Test]
	public void Content_View_SetsContent()
	{
		// Arrange
		var content = new Label();
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Content(content), (Border.ContentProperty, content));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void Content_Null_ClearsContent()
	{
		// Arrange
		var content = new Label();

		// Act & Assert
		TestPropertiesSet(control => control.Content(null), (Border.ContentProperty, content, (Label?)null));
	}

	[Test]
	public void RoundRectangle_OneRadius_SetsStrokeShape()
	{
		// Arrange
		// Act
		var actual = Bindable.RoundRectangle(12);

		// Assert
		var strokeShape = Bindable.StrokeShape as RoundRectangle;
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(strokeShape?.CornerRadius, Is.EqualTo(new CornerRadius(12, 12, 12, 12)));
		}
	}

	[Test]
	public void RoundRectangle_FourRadii_KeepsTheOrder()
	{
		// Arrange
		// Act
		Bindable.RoundRectangle(new CornerRadius(1, 2, 3, 4));

		// Assert
		var cornerRadius = (Bindable.StrokeShape as RoundRectangle)?.CornerRadius ?? default;
		using (Assert.EnterMultipleScope())
		{
			Assert.That(cornerRadius.TopLeft, Is.EqualTo(1));
			Assert.That(cornerRadius.TopRight, Is.EqualTo(2));
			Assert.That(cornerRadius.BottomLeft, Is.EqualTo(3));
			Assert.That(cornerRadius.BottomRight, Is.EqualTo(4));
		}
	}

	[Test]
	public void RoundRectangle_FourNumbers_KeepsTheOrder()
	{
		// Arrange
		// Act
		var actual = Bindable.RoundRectangle(1, 2, 3, 4);

		// Assert
		var cornerRadius = (Bindable.StrokeShape as RoundRectangle)?.CornerRadius ?? default;
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(cornerRadius.TopLeft, Is.EqualTo(1));
			Assert.That(cornerRadius.TopRight, Is.EqualTo(2));
			Assert.That(cornerRadius.BottomLeft, Is.EqualTo(3));
			Assert.That(cornerRadius.BottomRight, Is.EqualTo(4));
		}
	}

	[Test]
	public void StrokeDashArray_Numbers_SetsThem()
	{
		// Arrange
		// Act & Assert
		TestPropertiesSet(control => control.StrokeDashArray(4, 2), (Border.StrokeDashArrayProperty, new DoubleCollection([4, 2])));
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
	public void StrokeDashArray_NullCollection_ClearsTheDashes()
	{
		// Arrange
		Bindable.StrokeDashArray(4, 2);

		// Act
		Bindable.StrokeDashArray((DoubleCollection?)null);

		// Assert
		Assert.That(Bindable.StrokeDashArray, Is.Null);
	}

	[Test]
	public void Stroke_Null_ClearsTheStroke()
	{
		// Arrange
		Bindable.Stroke = Colors.Red;

		// Act
		Bindable.Stroke(null);

		// Assert
		Assert.That(Bindable.Stroke, Is.Null);
	}
}

class BorderExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void Content_DerivedBorder_ReturnsTheDerivedType()
	{
		// Arrange
		var control = new DerivedBorder();
		var content = new Label();

		// Act
		DerivedBorder actual = control.Content(new Button()).Content(content);

		// Assert
		Assert.That(actual, Is.SameAs(control));
		Assert.That(actual.Content, Is.SameAs(content));
	}

	[Test]
	public void SupportDerivedFromBorder()
	{
		// Arrange
		var control = new DerivedBorder();

		// Act
		DerivedBorder actual = control.RoundRectangle(1, 2, 3, 4).RoundRectangle(12).StrokeDashArray(4, 2);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.StrokeShape, Is.TypeOf<RoundRectangle>());
			Assert.That(actual.StrokeDashArray, Is.EqualTo(new double[] { 4, 2 }));
		}
	}
}

class DerivedBorder : Border;