using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(BoxView))]
[TestFixture(typeof(DerivedCornerBoxView))]
class BoxViewExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : BoxView, new()
{
	[Test]
	public void CornerRadius_OneRadius_SetsEveryCorner()
	{
		// Arrange
		// Act
		var actual = Bindable.CornerRadius(12);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.CornerRadius.TopLeft, Is.EqualTo(12));
			Assert.That(Bindable.CornerRadius.TopRight, Is.EqualTo(12));
			Assert.That(Bindable.CornerRadius.BottomLeft, Is.EqualTo(12));
			Assert.That(Bindable.CornerRadius.BottomRight, Is.EqualTo(12));
		}
	}

	[Test]
	public void CornerRadius_FourRadii_KeepsTheOrder()
	{
		// Arrange
		// Act
		var actual = Bindable.CornerRadius(1, 2, 3, 4);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.CornerRadius.TopLeft, Is.EqualTo(1));
			Assert.That(Bindable.CornerRadius.TopRight, Is.EqualTo(2));
			Assert.That(Bindable.CornerRadius.BottomLeft, Is.EqualTo(3));
			Assert.That(Bindable.CornerRadius.BottomRight, Is.EqualTo(4));
		}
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
}

class BoxViewExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromBoxView()
	{
		// Arrange
		var control = new DerivedCornerBoxView();

		// Act
		DerivedCornerBoxView actual = control.CornerRadius(1, 2, 3, 4);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.CornerRadius, Is.EqualTo(new CornerRadius(1, 2, 3, 4)));
		}
	}
}

class DerivedCornerBoxView : BoxView;