using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(Shadow))]
[TestFixture(typeof(DerivedOffsetShadow))]
class ShadowExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : Shadow, new()
{
	[Test]
	public void Offset_XAndY_SetsThePoint()
	{
		// Arrange
		TControl? actual = null;

		// Act & Assert
		TestPropertiesSet(control => actual = control.Offset(3, 4), (Shadow.OffsetProperty, new Point(3, 4)));
		Assert.That(actual, Is.SameAs(Bindable));
	}
}

class ShadowExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromShadow()
	{
		// Arrange
		var control = new DerivedOffsetShadow();

		// Act
		DerivedOffsetShadow actual = control.Offset(3, 4);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.Offset, Is.EqualTo(new Point(3, 4)));
		}
	}
}

class DerivedOffsetShadow : Shadow;
