using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class ApplicationExtensionsTests : BaseTestFixture
{
	[TestCase(AppTheme.Dark)]
	[TestCase(AppTheme.Light)]
	public void UserAppTheme_Theme_SetsTheTheme(AppTheme appTheme)
	{
		// Arrange
		var application = new Application();

		// Act
		application.UserAppTheme(appTheme);

		// Assert
		Assert.That(application.UserAppTheme, Is.EqualTo(appTheme));
	}

	[Test]
	public void UserAppTheme_DerivedApplication_ReturnsTheDerivedType()
	{
		// Arrange
		var application = new DerivedApplication();

		// Act
		DerivedApplication actual = application.UserAppTheme(AppTheme.Dark).UserAppTheme(AppTheme.Unspecified);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(application));
			Assert.That(actual.UserAppTheme, Is.EqualTo(AppTheme.Unspecified));
		}
	}

	sealed class DerivedApplication : Application;
}