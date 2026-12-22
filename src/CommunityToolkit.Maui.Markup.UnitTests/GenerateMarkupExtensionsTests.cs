using System.Windows.Input;
using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Views;
using NUnit.Framework;

[assembly: GenerateMarkupExtensions(typeof(Expander))]
[assembly: GenerateMarkupExtensions(typeof(DrawingView))]

namespace CommunityToolkit.Maui.Markup.UnitTests;

class GenerateMarkupExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void AssemblyAttribute_IsNotCompiledIntoTheApp()
	{
		// Act
		var attributes = typeof(GenerateMarkupExtensionsTests).Assembly.GetCustomAttributesData();

		// Assert
		Assert.That(attributes.Select(static attribute => attribute.AttributeType), Does.Not.Contain(typeof(GenerateMarkupExtensionsAttribute)));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void Expander_IsExpanded_SetsTheValue(bool isExpanded)
	{
		// Arrange
		var expander = new Expander { IsExpanded = !isExpanded };

		// Act
		expander.IsExpanded(isExpanded);

		// Assert
		Assert.That(expander.IsExpanded, Is.EqualTo(isExpanded));
	}

	[Test]
	public void Expander_CommandWithParameter_SetsBoth()
	{
		// Arrange
		var command = new Command(static () => { });

		// Act
		var expander = new Expander().Command(command, "parameter");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(expander.Command, Is.SameAs(command));
			Assert.That(expander.CommandParameter, Is.EqualTo("parameter"));
		}
	}

	[Test]
	public void CommandWithParameter_SetsTheParameterFirst()
	{
		// Act
		var control = new ControlWithCommand().Command(new Command(static () => { }), "parameter");

		// Assert
		Assert.That(control.ParameterWhenCommandWasSet, Is.EqualTo("parameter"));
	}

	[Test]
	public void DerivedControl_KeepsItsType()
	{
		// Act
		DerivedFromExpander expander = new DerivedFromExpander()
			.IsExpanded(true)
			.Direction(Core.ExpandDirection.Up);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(expander.IsExpanded, Is.True);
			Assert.That(expander.Direction, Is.EqualTo(Core.ExpandDirection.Up));
		}
	}

	[Test]
	public void DrawingView_LineWidth_CastsToFloat()
	{
		// Act
		var drawingView = new DrawingView().LineWidth(2.5);

		// Assert
		Assert.That(drawingView.LineWidth, Is.EqualTo(2.5f));
	}

	[Test]
	public void GenericBase_SetsThePropertyOfTheClosedType()
	{
		// Act
		StringList list = new StringList()
			.SelectedRow("second")
			.RowHeight(20);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(list.SelectedRow, Is.EqualTo("second"));
			Assert.That(list.RowHeight, Is.EqualTo(20));
		}
	}

	class DerivedFromExpander : Expander;
}

[GenerateMarkupExtensions]
class ControlWithCommand : View
{
	ICommand? command;

	public ICommand? Command
	{
		get => command;
		set
		{
			command = value;
			ParameterWhenCommandWasSet = CommandParameter;
		}
	}

	public object? CommandParameter { get; set; }

	public object? ParameterWhenCommandWasSet { get; private set; }
}

class ListBase<TRow> : View
{
	public TRow? SelectedRow { get; set; }

	public double RowHeight { get; set; }
}

[GenerateMarkupExtensions]
class StringList : ListBase<string>;