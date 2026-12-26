using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class CheckBoxExtensionsTests : BaseMarkupTestFixture<CheckBox>
{
	// Command<T> can't take null, so a command set before its parameter would disable the check box
	[Test]
	public void Command_WithParameter_NeverAsksCanExecuteWithoutIt()
	{
		// Arrange
		List<object?> parameters = [];
		var command = new Command(
			static _ => { },
			parameter =>
			{
				parameters.Add(parameter);
				return true;
			});

		// Act
		Bindable.Command(command, "terms");

		// Assert
		Assert.That(parameters, Is.Not.Empty.And.All.EqualTo("terms"));
	}

	[Test]
	public void Command_Null_ClearsTheCommand()
	{
		// Arrange
		Bindable.Command(new Command(static () => { }));

		// Act
		Bindable.Command(null);

		// Assert
		Assert.That(Bindable.Command, Is.Null);
	}

	[Test]
	public void Color_Null_ClearsTheColor()
	{
		// Arrange
		Bindable.Color(Colors.Red);

		// Act
		Bindable.Color(null);

		// Assert
		Assert.That(Bindable.Color, Is.Null);
	}
}