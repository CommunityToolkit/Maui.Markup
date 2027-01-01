using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class SwitchExtensionsTests : BaseMarkupTestFixture<Switch>
{
	[Test]
	public void OnColor_Null_ClearsTheColor()
	{
		// Arrange
		Bindable.OnColor(Colors.Red);

		// Act
		Bindable.OnColor(null);

		// Assert
		Assert.That(Bindable.OnColor, Is.Null);
	}
}