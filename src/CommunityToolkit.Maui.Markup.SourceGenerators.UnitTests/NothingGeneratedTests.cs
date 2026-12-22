using System.Globalization;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class NothingGeneratedTests
{
	const string notAClass = "it isn't a class";
	const string mauiControl = "Markup itself provides the methods for MAUI's controls";
	const string openGenericType = "it has type parameters, so opt in a class that derives from it or a closed type such as typeof(MyControl<string>)";
	const string inaccessibleType = "generated code can't access it, so make it public or internal";
	const string noSettableProperty = "its source declares no settable property that needs a method";

	const string hidesMauiProperties = "its properties hide those of MAUI, so use .Set(property, value)";

	const string settableProperty = "public int Depth { get; set; }";

	[TestCase("typeof(Button)", "Button", mauiControl)]
	[TestCase("typeof(BindableObject)", "BindableObject", mauiControl)]
	[TestCase("typeof(object)", "Object", mauiControl)]
	[TestCase("typeof(Thickness)", "Thickness", notAClass)]
	[TestCase("typeof(int[])", "int[]", notAClass)]
	[TestCase("typeof(ISided)", "ISided", notAClass)]
	[TestCase("typeof(System.DayOfWeek)", "DayOfWeek", notAClass)]
	[TestCase("typeof(System.Action)", "Action", notAClass)]
	[TestCase("typeof(DataGridBase<>)", "DataGridBase", openGenericType)]
	public void AssemblyAttribute_ReportsWhyNothingWasGenerated(string type, string controlName, string reason)
	{
		// Arrange
		var source = AppModeHost.App(
			$"public interface ISided {{ int Sides {{ get; set; }} }}\npublic class DataGridBase<TRow> : ContentView {{ {settableProperty} }}",
			$"using Demo;\n[assembly: GenerateMarkupExtensions({type})]");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { NothingGenerated(controlName, reason) }));
	}

	[TestCase("[GenerateMarkupExtensions] public class Tag<T> : ContentView { " + settableProperty + " }", openGenericType)]
	[TestCase("public class Outer<T> { [GenerateMarkupExtensions] public class Tag : ContentView { " + settableProperty + " } }", openGenericType)]
	[TestCase("public class Outer { [GenerateMarkupExtensions] private class Tag : ContentView { " + settableProperty + " } }", inaccessibleType)]
	[TestCase("public class Outer { [GenerateMarkupExtensions] protected class Tag : ContentView { " + settableProperty + " } }", inaccessibleType)]
	[TestCase("[GenerateMarkupExtensions] file class Tag : ContentView { " + settableProperty + " }", inaccessibleType)]
	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { }", noSettableProperty)]
	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { public int Depth { get; private set; } }", noSettableProperty)]
	[TestCase("[GenerateMarkupExtensions] public class Tag : Label { }", noSettableProperty)]
	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { public static new readonly BindableProperty ContentProperty = null!; public new View? Content { get; set; } }", hidesMauiProperties)]
	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { public static new readonly BindableProperty HorizontalOptionsProperty = null!; public new LayoutOptions HorizontalOptions { get; set; } }", hidesMauiProperties)]
	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { public new string BindingContext { get => (string)base.BindingContext; set => base.BindingContext = value; } }", noSettableProperty)]
	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { public new Thickness Margin { get => base.Margin; set => base.Margin = value; } }", noSettableProperty)]
	[TestCase("public class TagBase : ContentView { " + settableProperty + " } [GenerateMarkupExtensions] public class Tag : TagBase { public new int Depth { get; private set; } }", noSettableProperty)]
	public void ClassAttribute_ReportsWhyNothingWasGenerated(string declaration, string reason)
	{
		// Arrange
		var source = AppModeHost.App(declaration);

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { NothingGenerated("Tag", reason) }));
	}

	[Test]
	public void AssemblyAttributeWithoutAControl_AsksForIt()
	{
		// Arrange
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions]");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { NothingGenerated("App", "name the control, as in [assembly: GenerateMarkupExtensions(typeof(MyControl))]") }));
	}

	// The message about the hidden property doesn't show in a build's output
	[Test]
	public void OnlyAHiddenProperty_ReportsIt()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Tag : ContentView { public static new readonly BindableProperty HeightRequestProperty = null!; public new double HeightRequest { get; set; } }");

		// Act
		var diagnostics = AppModeHost.Diagnose(AppModeHost.Compile(source));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(diagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { MarkupDiagnosticIds.HiddenMemberSkipped, MarkupDiagnosticIds.NothingGenerated }));
			Assert.That(diagnostics[1].GetMessage(CultureInfo.InvariantCulture), Is.EqualTo("No methods were generated for 'Tag': its properties hide those of MAUI, so use .Set(property, value)"));
		}
	}

	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { " + settableProperty + " }")]
	[TestCase("public class TagBase : ContentView { " + settableProperty + " } [GenerateMarkupExtensions] public class Tag : TagBase { }")]
	[TestCase("[GenerateMarkupExtensions] public class Tag : ContentView { public static readonly BindableProperty TextProperty = null!; public string Text { get; set; } = \"\"; }")]
	public void ControlThatGetsSomething_ReportsNothing(string declaration)
	{
		// Arrange
		var source = AppModeHost.App(declaration);

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// Markup's Text() sets the property, so the attribute did what it's for without a new method
	[Test]
	public void ControlWithOnlyARegisteredProperty_ReportsNothing()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Tag : View, IText
			{
				public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(Tag));
				public string Text { get; set; } = "";
				Color ITextStyle.TextColor => Colors.Black;
				Microsoft.Maui.Font ITextStyle.Font => default;
				double ITextStyle.CharacterSpacing => 0;
			}
			""");

		// Act
		var (_, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(AppModeHost.GetMarkupFiles(result).Select(static file => file.HintName), Is.EqualTo(new[] { "MarkupPropertyRegistrations.g.cs" }));
		}
	}

	// Markup's Row() applies to the control, and the warning about that already says what to do
	[Test]
	public void ControlWithAWarningAboutItsOnlyProperty_ReportsNothingElse()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Tag : ContentView { public int Row { get; set; } }");

		// Act
		var diagnostics = AppModeHost.Diagnose(AppModeHost.Compile(source));

		// Assert
		Assert.That(diagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty }));
	}

	[TestCase("typeof(Missing)")]
	[TestCase("typeof(Missing<>)")]
	[TestCase("typeof(System.Collections.Generic.List<Missing>)")]
	public void TypeThatDoesNotExist_LeavesTheErrorToTheCompiler(string type)
	{
		// Arrange
		var compilation = AppModeHost.Compile(AppModeHost.App("", $"[assembly: GenerateMarkupExtensions({type})]"));

		// Act
		var (_, result) = GeneratorTestHost.Run(compilation);

		// Assert
		Assert.That(result.Diagnostics, Is.Empty);
	}

	[Test]
	public void ControlThatALibraryOptedIn_ReportsNothing()
	{
		// Arrange
		var library = AppModeHost.CompileLibrary("UiLibrary", AppModeHost.App("[GenerateMarkupExtensions] public class Tag : ContentView { " + settableProperty + " }", "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"App\")]"));
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(Demo.Tag))]");

		// Act
		var diagnostics = AppModeHost.Diagnose(AppModeHost.Compile(source, [library]));

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	[Test]
	public void PragmaAroundTheAttribute_SuppressesIt()
	{
		// Arrange
		var source = AppModeHost.App("", $"#pragma warning disable {MarkupDiagnosticIds.NothingGenerated}\n[assembly: GenerateMarkupExtensions(typeof(Button))]\n#pragma warning restore {MarkupDiagnosticIds.NothingGenerated}");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	static IEnumerable<string> Diagnose(string source) =>
		AppModeHost.Diagnose(AppModeHost.Compile(source)).Select(static diagnostic => $"{diagnostic.Severity} {diagnostic.Id}: {diagnostic.GetMessage(CultureInfo.InvariantCulture)}");

	static string NothingGenerated(string controlName, string reason) => $"Warning {MarkupDiagnosticIds.NothingGenerated}: No methods were generated for '{controlName}': {reason}";
}