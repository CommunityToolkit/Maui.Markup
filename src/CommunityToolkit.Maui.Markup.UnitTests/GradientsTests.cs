using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class GradientsTests : BaseTestFixture
{
	static readonly object[] horizontalCases =
	[
		new object[] { Array.Empty<Color>(), Array.Empty<Color>(), Array.Empty<float>() },
		new object[] { new[] { Colors.Red }, new[] { Colors.Red, Colors.Red }, new[] { 0f, 1f } },
		new object[] { new[] { Colors.Red, Colors.Green }, new[] { Colors.Red, Colors.Green }, new[] { 0f, 1f } },
		new object[] { new[] { Colors.Red, Colors.Green, Colors.Blue }, new[] { Colors.Red, Colors.Green, Colors.Blue }, new[] { 0f, 0.5f, 1f } }
	];

	[TestCaseSource(nameof(horizontalCases))]
	public void Horizontal_Colors_AreEvenlySpaced(Color[] colors, Color[] expectedColors, float[] expectedOffsets)
	{
		// Arrange
		// Act
		var brush = Gradients.Horizontal(colors);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(brush.GradientStops.Select(static stop => stop.Color), Is.EqualTo(expectedColors));
			Assert.That(brush.GradientStops.Select(static stop => stop.Offset), Is.EqualTo(expectedOffsets));
		}
	}

	[Test]
	public void Horizontal_Vertical_Linear_SetStartAndEndPoint()
	{
		// Arrange
		// Act
		var horizontal = Gradients.Horizontal(Colors.Red, Colors.Blue);
		var vertical = Gradients.Vertical(Colors.Red, Colors.Blue);
		var linear = Gradients.Linear(new Point(0.1, 0.2), new Point(0.3, 0.4), Colors.Red, Colors.Blue);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(horizontal.StartPoint, Is.EqualTo(new Point(0, 0)));
			Assert.That(horizontal.EndPoint, Is.EqualTo(new Point(1, 0)));
			Assert.That(vertical.StartPoint, Is.EqualTo(new Point(0, 0)));
			Assert.That(vertical.EndPoint, Is.EqualTo(new Point(0, 1)));
			Assert.That(linear.StartPoint, Is.EqualTo(new Point(0.1, 0.2)));
			Assert.That(linear.EndPoint, Is.EqualTo(new Point(0.3, 0.4)));
			Assert.That(vertical.GradientStops.Select(static stop => stop.Color), Is.EqualTo(new[] { Colors.Red, Colors.Blue }));
			Assert.That(linear.GradientStops.Select(static stop => stop.Color), Is.EqualTo(new[] { Colors.Red, Colors.Blue }));
		}
	}

	[Test]
	public void Radial_ColorsOnly_UsesTheDefaultsOfMaui()
	{
		// Arrange
		var mauiDefaults = new RadialGradientBrush();

		// Act
		var brush = Gradients.Radial(Colors.Red, Colors.Blue);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(brush.Center, Is.EqualTo(mauiDefaults.Center));
			Assert.That(brush.Radius, Is.EqualTo(mauiDefaults.Radius));
			Assert.That(brush.GradientStops.Select(static stop => stop.Color), Is.EqualTo(new[] { Colors.Red, Colors.Blue }));
		}
	}

	[Test]
	public void Radial_CenterAndRadius_SetsBoth()
	{
		// Arrange
		// Act
		var brush = Gradients.Radial(new Point(0.2, 0.3), 0.7, Colors.Red, Colors.Blue);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(brush.Center, Is.EqualTo(new Point(0.2, 0.3)));
			Assert.That(brush.Radius, Is.EqualTo(0.7));
			Assert.That(brush.GradientStops.Select(static stop => stop.Color), Is.EqualTo(new[] { Colors.Red, Colors.Blue }));
		}
	}

	[Test]
	public void Horizontal_NullColor_ThrowsArgumentNullException()
	{
		// Arrange
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Gradients.Horizontal(Colors.Red, null!));
	}
}
