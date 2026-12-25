using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class AutomationPropertiesExtensionsTests : BaseMarkupTestFixture<Label>
{
	[Test]
	public void AutomationExcludedWithChildrenShouldCorrectlyAssignValue()
	{
		const bool isExcluded = true;
		Bindable.AutomationExcludedWithChildren(isExcluded);

		Assert.That(AutomationProperties.GetExcludedWithChildren(Bindable), Is.EqualTo(isExcluded));
	}

	[Test]
	public void SemanticHintShouldCorrectlyAssignValue()
	{
		const bool isInTree = false;
		Bindable.AutomationIsInAccessibleTree(isInTree);

		Assert.That(AutomationProperties.GetIsInAccessibleTree(Bindable), Is.EqualTo(isInTree));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void HideFromScreenReader_HidesTheElementAndItsChildrenAsAsked(bool includeChildren)
	{
		// Act
		var result = Bindable.HideFromScreenReader(includeChildren);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(Bindable));
			Assert.That(AutomationProperties.GetIsInAccessibleTree(Bindable), Is.False);
			Assert.That(AutomationProperties.GetExcludedWithChildren(Bindable), Is.EqualTo(includeChildren));
		}
	}

	[Test]
	public void HideFromScreenReader_HidesTheChildrenByDefault()
	{
		// Act
		Bindable.HideFromScreenReader();

		// Assert
		Assert.That(AutomationProperties.GetExcludedWithChildren(Bindable), Is.True);
	}

	[Test]
	public void SupportDerivedFromLabel_HideFromScreenReader()
	{
		// Act & Assert
		Assert.That(new DerivedFromLabel().HideFromScreenReader(), Is.InstanceOf<DerivedFromLabel>());
	}

	class DerivedFromLabel : Label;
}