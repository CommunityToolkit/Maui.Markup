using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class BackButtonBehaviorExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void IsEnabled_False_StaysDisabledWithACommandThatCanRun([Values] bool isCommandSetFirst)
	{
		// Arrange
		var command = new Command(static () => { });
		var backButtonBehavior = new BackButtonBehavior();

		// Act
		if (isCommandSetFirst)
		{
			backButtonBehavior.Command(command).IsEnabled(false);
		}
		else
		{
			backButtonBehavior.IsEnabled(false).Command(command);
		}

		var isEnabledBeforeTheCommandChanges = backButtonBehavior.IsEnabled;
		command.ChangeCanExecute();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(isEnabledBeforeTheCommandChanges, Is.False);
			Assert.That(backButtonBehavior.IsEnabled, Is.False);
		}
	}
}