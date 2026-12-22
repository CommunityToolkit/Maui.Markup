using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// Syncfusion's SfButton declares CornerRadius again with `new`, over the one of its base ButtonBase
[TestFixture]
class HiddenBasePropertyTests
{
	const string buttonBase =
		"""
		public class ButtonBase : ContentView
		{
			public double CornerRadius { get; set; }

			public ICommand? Command { get; set; }

			public object? CommandParameter { get; set; }
		}

		[GenerateMarkupExtensions]
		public class SfChip : ButtonBase { }

		""";

	[Test]
	public void SameType_BaseMethodTestsForTheControl()
	{
		// Arrange
		var source = AppModeHost.App(buttonBase +
			"""
			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase
			{
				public new double CornerRadius { get; set; }
			}
			""");

		// Act & Assert
		Snapshot.AssertMatches("AppMode/SameType_BaseMethodTestsForTheControl.txt", AppModeHost.Generate(source));
		AppModeHost.AssertCalls(source + "public class MyChip : SfChip { } public class MyButton : SfButton { }",
			("new SfChip().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfChip().Command(null)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfChip().Command(null, 1)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfChip().CommandParameter(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfButton().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfButton().Command(null)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfButton().Command(null, 1)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfButton().CommandParameter(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyChip().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyChip().Command(null)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyChip().Command(null, 1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyChip().CommandParameter(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyButton().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyButton().Command(null)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyButton().Command(null, 1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyButton().CommandParameter(1)", "Demo_ButtonBase_MarkupExtensions"));
	}

	[Test]
	public void TwoLevels_TheMostDerivedIsTestedFirst()
	{
		// Arrange
		var source = AppModeHost.App(buttonBase +
			"""
			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase
			{
				public new double CornerRadius { get; set; }
			}

			[GenerateMarkupExtensions]
			public class MyButton : SfButton
			{
				public new double CornerRadius { get; set; }
			}

			public class MyLeaf : MyButton { }
			""");

		// Act
		var generated = AppModeHost.Generate(source);

		// Assert
		Assert.That(generated.Split('\n').Where(static line => line.Contains("case ", StringComparison.Ordinal)).Select(static line => line.Trim()), Is.EqualTo(new[]
		{
			"case global::Demo.MyButton hidingControl:",
			"case global::Demo.SfButton hidingControl:"
		}));
		AppModeHost.AssertCalls(source,
			("new SfChip().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfButton().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyButton().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"),
			("new MyLeaf().CornerRadius(1)", "Demo_ButtonBase_MarkupExtensions"));
	}

	[Test]
	public void AnotherType_BlocksTheBaseMethod()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class Base1 : ContentView
			{
				public object? Header { get; set; }
			}

			[GenerateMarkupExtensions]
			public class Derived1 : Base1
			{
				public new View? Header { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Derived1().Header(new Label())", "Demo_Derived1_MarkupExtensions"),
			("new Derived1().Header(\"text\")", null),
			("new Base1().Header(\"text\")", null));
	}

	[Test]
	public void ReadOnlyProperty_BlocksTheBaseMethod()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class Base1 : ContentView
			{
				public double Gap { get; set; }

				public int Kept { get; set; }
			}

			[GenerateMarkupExtensions]
			public class Derived1 : Base1
			{
				public new double Gap { get; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Derived1().Gap(3)", null),
			("new Base1().Gap(3)", null),
			("new Derived1().Kept(3)", "Demo_Base1_MarkupExtensions"));
	}

	[Test]
	public void BlockedForOneOfTwoControls_IsDroppedForBoth()
	{
		// Arrange
		var source = AppModeHost.App(buttonBase +
			"""
			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase
			{
				public new int CornerRadius { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new SfChip().CornerRadius(8d)", null),
			("new SfButton().CornerRadius(8d)", null),
			("new SfButton().CornerRadius(8)", "Demo_SfButton_MarkupExtensions"));
	}

	[Test]
	public void HiddenCommandParameter_ThePairTestsForTheControl()
	{
		// Arrange
		var source = AppModeHost.App(buttonBase +
			"""
			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase
			{
				public new object? CommandParameter { get; set; }
			}
			""");

		// Act
		var generated = AppModeHost.Generate(source);

		// Assert
		Assert.That(generated, Does.Contain(
			"""
					switch (buttonBase)
					{
						case global::Demo.SfButton hidingControl:
							hidingControl.CommandParameter = commandParameter;
							hidingControl.Command = command;
							break;
			""".ReplaceLineEndings("\n")));
		AppModeHost.AssertCalls(source,
			("new SfButton().Command(null, 1)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfButton().CommandParameter(1)", "Demo_ButtonBase_MarkupExtensions"));
	}

	[Test]
	public void CommandParameterOfAnotherType_BlocksThePair()
	{
		// Arrange
		var source = AppModeHost.App(buttonBase +
			"""
			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase
			{
				public new string? CommandParameter { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new SfButton().Command(null, \"a\")", null),
			("new SfChip().Command(null, 1)", null),
			("new SfChip().Command(null)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfButton().CommandParameter(\"a\")", "Demo_SfButton_MarkupExtensions"),
			("new SfChip().CommandParameter(1)", null));
	}
}