using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class ToolTipPropertiesExtensionsTests : BaseMarkupTestFixture<Label>
{
	[Test]
	public void ToolTipText_SetsTheAttachedText()
	{
		// Act & Assert
		TestPropertiesSet(label => label.ToolTipText("Open product"), (ToolTipProperties.TextProperty, "Open product"));
	}

	[Test]
	public void ToolTipTextNull_RemovesTheToolTip()
	{
		// Arrange
		Bindable.ToolTipText("Open product");

		// Act
		Bindable.ToolTipText(null);

		// Assert
		Assert.That(Bindable.GetValue(ToolTipProperties.TextProperty), Is.Null);
	}

	[Test]
	public void SupportDerivedFromLabel()
	{
		// Act & Assert
		Assert.That(new DerivedFromLabel().ToolTipText("text"), Is.InstanceOf<DerivedFromLabel>());
	}

	class DerivedFromLabel : Label;
}