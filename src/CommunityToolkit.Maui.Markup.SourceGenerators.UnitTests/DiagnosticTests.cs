using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class DiagnosticTests
{
	const string invoke = ".Invoke(...)";

	// Explicit, so that only the property that a test declares looks like the control's own
	const string textInterface = "Color ITextStyle.TextColor => Colors.Black; Microsoft.Maui.Font ITextStyle.Font => default; double ITextStyle.CharacterSpacing => 0; string IText.Text => \"\";";

	const string textField = "public static readonly BindableProperty TextProperty = BindableProperty.Create(\"Text\", typeof(string), typeof(Tag));";

	const string rowControl =
		"""
		public class Tag : ContentView { public int Row { get; set; } }
		""";

	[Test]
	public void NonPublicTextField_ReportsDoesNotSet()
	{
		// Arrange
		var source = Control("Tag : View, IText", textInterface + " static readonly BindableProperty TextProperty = null!; public new string Text { get; set; } = \"\";");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Text", "Tag", "Text", invoke) }));
	}

	[Test]
	public void NonBindableText_ReportsDoesNotSet()
	{
		// Arrange
		var source = Control("Tag : View, IText", textInterface + " public string Text { get; set; } = \"\";");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Text", "Tag", "Text", invoke) }));
	}

	// FontFamily and FontAttributes have no method of their own name, so the message names the one that looks them up
	[TestCase("string", "FontFamily", "Font")]
	[TestCase("FontAttributes", "FontAttributes", "Bold")]
	[TestCase("double", "FontSize", "FontSize")]
	public void FontProperty_NamesTheSetterThatLooksItUp(string type, string name, string setterName)
	{
		// Arrange
		var source = Control("Tag : View, ITextStyle", $"Color ITextStyle.TextColor => Colors.Black; Microsoft.Maui.Font ITextStyle.Font => default; double ITextStyle.CharacterSpacing => 0; public {type} {name} {{ get; set; }} = default!;");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet(setterName, "Tag", name, invoke) }));
	}

	// The registry holds a double, so FontSize() still doesn't reach a float
	[Test]
	public void RegisteredNameOfAnotherType_ReportsDoesNotSet()
	{
		// Arrange
		var source = Control("Tag : View, ITextStyle", "Color ITextStyle.TextColor => Colors.Black; Microsoft.Maui.Font ITextStyle.Font => default; double ITextStyle.CharacterSpacing => 0; public float FontSize { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("FontSize", "Tag", "FontSize", invoke) }));
	}

	[TestCase("System.Collections.IEnumerable")]
	[TestCase("object")]
	public void ItemsSourceOnALayoutControl_ReportsDoesNotSet(string type)
	{
		// Arrange
		var source = Control("Tag : Grid", $"public {type}? ItemsSource {{ get; set; }}");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("ItemsSource", "Tag", "ItemsSource", invoke) }));
	}

	[Test]
	public void RowAndSize_ReportDoesNotSet()
	{
		// Arrange
		var source = Control("Tag : ContentView", "public int Row { get; set; } public double Size { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Row", "Tag", "Row", invoke), DoesNotSet("Size", "Tag", "Size", invoke) }));
	}

	[Test]
	public void Message_NamesSetWhenThereIsAPublicField()
	{
		// Arrange
		var source = Control("Tag : ContentView", "public static readonly BindableProperty RowProperty = null!; public int Row { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Row", "Tag", "Row", ".Set(Tag.RowProperty, value)") }));
	}

	// The property is on the base type, which is where the warning points
	[Test]
	public void PropertyOfABaseType_NamesThatType()
	{
		// Arrange
		var source = AppModeHost.App("public class TagBase : ContentView { public int Row { get; set; } }\n[GenerateMarkupExtensions] public class Tag : TagBase { }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Row", "TagBase", "Row", invoke) }));
	}

	[Test]
	public void PropertyDeclaredTwice_NamesTheMostDerivedType()
	{
		// Arrange
		var source = AppModeHost.App("public class TagBase : ContentView { public int Row { get; set; } }\n[GenerateMarkupExtensions] public class Tag : TagBase { public new int Row { get; set; } }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Row", "Tag", "Row", invoke) }));
	}

	// `tag.Row(1)` calls the control's method, so Markup's Row() can't mislead anyone
	[Test]
	public void ControlWithItsOwnMethodOfThatName_ReportsNothing()
	{
		// Arrange
		var source = AppModeHost.App("public class TagBase : ContentView { public int Row { get; set; } }\n[GenerateMarkupExtensions] public class Tag : TagBase { public new void Row(int row) { } public int Depth { get; set; } }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// FontAttributes is looked up by Bold(), Italic() and Font(), so the message names the first one that reaches Markup
	[Test]
	public void ControlWithItsOwnBoldMethod_NamesItalic()
	{
		// Arrange
		var source = Control("Tag : View, ITextStyle", "Color ITextStyle.TextColor => Colors.Black; Microsoft.Maui.Font ITextStyle.Font => default; double ITextStyle.CharacterSpacing => 0; public FontAttributes FontAttributes { get; set; } public void Bold() { }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Italic", "Tag", "FontAttributes", invoke) }));
	}

	[Test]
	public void RegisteredProperty_ReportsNothing()
	{
		// Arrange
		var source = Control("Tag : View, IText", textInterface + textField + " public string Text { get; set; } = \"\";");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// It shares the base type's bindable property, so the registered setter reaches it
	[Test]
	public void WrapperOfARegisteredProperty_ReportsNothing()
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			public class TagBase : View, IText
			{
				{{textInterface}}
				public static readonly BindableProperty TextProperty = BindableProperty.Create("Text", typeof(string), typeof(TagBase));
				public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
			}

			[GenerateMarkupExtensions]
			public class Tag : TagBase
			{
				public new string Text { get => base.Text; set => base.Text = value; }
			}
			""");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	[Test]
	public void NoShippedSetterApplies_ReportsNothing()
	{
		// Arrange
		var source = Control("Tag : ContentView", "public string Text { get; set; } = \"\"; public double FontSize { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	[Test]
	public void NarrowerItemsSource_ReportsNothing()
	{
		// Arrange
		var source = Control("Tag : Grid", "public IList<string>? ItemsSource { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// No method could set these, so there is nothing to say
	[TestCase("[System.Obsolete] public int Row { get; set; }")]
	[TestCase("[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)] public int Row { get; set; }")]
	[TestCase("public int Row { get; private set; }")]
	public void PropertyWithoutASetterMethod_ReportsNothing(string members)
	{
		// Arrange
		var source = Control("Tag : ContentView", members);

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	[Test]
	public void PopupMargin_ReportsHiddenMember()
	{
		// Arrange
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(CommunityToolkit.Maui.Views.Popup))]");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { HiddenMember("Popup", "Margin", "View", "Margin") }));
	}

	[Test]
	public void HiddenHeightRequest_NamesMarkupsHeight()
	{
		// Arrange
		var source = Control("Tag : ContentView", "public static new readonly BindableProperty HeightRequestProperty = null!; public new double HeightRequest { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { HiddenMember("Tag", "HeightRequest", "VisualElement", "Height") }));
	}

	[Test]
	public void HiddenRegisteredName_NamesTheSetterThatLooksItUp()
	{
		// Arrange
		var source = Control("Tag : Label", "public static new readonly BindableProperty FontAttributesProperty = null!; public new FontAttributes FontAttributes { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { HiddenMember("Tag", "FontAttributes", "Label", "Bold") }));
	}

	[TestCase("public class PickerBase<T> : ContentView { public static readonly BindableProperty SizeProperty = null!; public double Size { get; set; } } [GenerateMarkupExtensions] public class NamePicker : PickerBase<string> { }", "PickerBase<string>")]
	[TestCase("public class Outer { [GenerateMarkupExtensions] public class Badge : ContentView { public static readonly BindableProperty SizeProperty = null!; public double Size { get; set; } } }", "Outer.Badge")]
	public void GenericOrNestedType_IsNamedSoThatTheAdviceCompiles(string declaration, string typeName)
	{
		// Arrange
		var source = AppModeHost.App(declaration);

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.EqualTo(new[] { DoesNotSet("Size", typeName, "Size", $".Set({typeName}.SizeProperty, value)") }));
	}

	// Popup.Padding has no bindable property of its own, so Markup's Padding() still works
	[Test]
	public void PopupPadding_ReportsNothing()
	{
		// Arrange
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(CommunityToolkit.Maui.Views.Popup))]");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Has.None.Contains("Popup.Padding"));
	}

	[Test]
	public void HiddenPropertyOutsideMaui_ReportsNothing()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class TagBase : View
			{
				public static readonly BindableProperty CornerRadiusProperty = null!;
				public double CornerRadius { get; set; }
			}

			[GenerateMarkupExtensions]
			public class Tag : TagBase
			{
				public static new readonly BindableProperty CornerRadiusProperty = null!;
				public new double CornerRadius { get; set; }
			}
			""");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// Markup has no method for ContentView.Content yet, so no call can set the wrong one
	[Test]
	public void HiddenMemberNoMarkupMethodBindsTo_ReportsNothing()
	{
		// Arrange
		var source = Control("Tag : ContentView", "public static new readonly BindableProperty ContentProperty = null!; public new View? Content { get; set; }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// `tag.Height(1)` calls the control's method, not Markup's
	[Test]
	public void HiddenMemberWithTheControlsOwnMethod_ReportsNothing()
	{
		// Arrange
		var source = Control("Tag : ContentView", "public static new readonly BindableProperty HeightRequestProperty = null!; public new double HeightRequest { get; set; } public new void Height(double height) { }");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// `.Set()` couldn't set it either
	[TestCase("public new double HeightRequest { get; private set; }")]
	[TestCase("[System.Obsolete] public new double HeightRequest { get; set; }")]
	public void HiddenPropertyWithoutASetter_ReportsNothing(string property)
	{
		// Arrange
		var source = Control("Tag : ContentView", "public static new readonly BindableProperty HeightRequestProperty = null!; " + property);

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	// A developer can't change a control from another library, only the line that opts it in
	[Test]
	public void Location_IsTheAttribute()
	{
		// Arrange
		var source = AppModeHost.App(
			rowControl + "\npublic class Quiet : ContentView { public int Depth { get; set; } }",
			"[assembly: GenerateMarkupExtensions(typeof(Demo.Quiet))]\n[assembly: GenerateMarkupExtensions(typeof(Demo.Tag))]");

		// Act
		var location = AppModeHost.Diagnose(AppModeHost.Compile(source)).Single().Location;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(location.SourceTree?.FilePath, Is.EqualTo("App.cs"));
			Assert.That(source.Substring(location.SourceSpan.Start, location.SourceSpan.Length), Is.EqualTo("GenerateMarkupExtensions(typeof(Demo.Tag))"));
		}
	}

	[Test]
	public void PragmaAroundTheAttribute_SuppressesIt()
	{
		// Arrange
		var source = AppModeHost.App(rowControl, $"#pragma warning disable {MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty}\n[assembly: GenerateMarkupExtensions(typeof(Demo.Tag))]\n#pragma warning restore {MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty}");

		// Act
		var diagnostics = Diagnose(source);

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	[Test]
	public void EditorConfigSeverityNone_SuppressesIt()
	{
		// Arrange
		var compilation = AppModeHost.Compile(AppModeHost.App(rowControl, "[assembly: GenerateMarkupExtensions(typeof(Demo.Tag))]"));
		var options = compilation.Options.WithSyntaxTreeOptionsProvider(new SuppressedIdProvider(MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty));

		// Act
		var diagnostics = AppModeHost.Diagnose(compilation.WithOptions(options));

		// Assert
		Assert.That(diagnostics, Is.Empty);
	}

	[Test]
	public void EditAboveTheControl_MovesTheDiagnosticWithoutRegenerating()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Tag : ContentView { public int Row { get; set; } public int Depth { get; set; } }");
		var compilation = AppModeHost.Compile(source);
		var editedSource = source.Replace("[GenerateMarkupExtensions]", "// A comment that moves the class down\n[GenerateMarkupExtensions]", StringComparison.Ordinal);
		var driver = GeneratorTestHost.CreateDriver().RunGenerators(compilation);
		var firstLine = GetLine(driver.GetRunResult());

		// Act
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(compilation.SyntaxTrees.Single(), GeneratorTestHost.Parse(editedSource, "App.cs")));

		// Assert
		var result = driver.GetRunResult();
		var classReasons = result.Results.Single(static generatorResult => generatorResult.Generator.GetGeneratorType() == typeof(GenerateMarkupExtensionsGenerator))
			.TrackedSteps["Classes"].SelectMany(static step => step.Outputs).Select(static output => output.Reason);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetLine(result), Is.EqualTo(firstLine + 1));
			Assert.That(classReasons, Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	// Height() comes from a row, which the generator reads before its method exists
	[Test]
	public void LibraryMode_HiddenMembersOfAWholeType_ReportInfo()
	{
		// Arrange
		var source = LibraryModeHost.Source(
			"""
			public class Tile : View
			{
				public static new readonly BindableProperty HeightRequestProperty = null!;
				public static new readonly BindableProperty BackgroundColorProperty = null!;

				public new double HeightRequest { get; set; }

				public new Microsoft.Maui.Graphics.Color? BackgroundColor { get; set; }

				public new double WidthRequest { get; set; }

				public static new readonly BindableProperty IsVisibleProperty = null!;

				public new bool IsVisible { get; set; }
			}
			""",
			"""
			[assembly: GenerateMarkupExtensions(typeof(Tile))]
			[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.HeightRequest), MethodName = "Height")]
			[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.WidthRequest), MethodName = "Width")]
			[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.IsVisible))]
			""") +
			"""

			namespace CommunityToolkit.Maui.Markup
			{
				public static class HandWrittenExtensions
				{
					public static T BackgroundColor<T>(this T element, Microsoft.Maui.Graphics.Color color) where T : VisualElement => element;
				}
			}
			""";

		// Act
		var (output, result) = LibraryModeHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(result.Diagnostics.Select(Describe), Is.EqualTo(new[]
			{
				HiddenMember("Tile", "HeightRequest", "VisualElement", "Height"),
				HiddenMember("Tile", "BackgroundColor", "VisualElement", "BackgroundColor"),
				HiddenMember("Tile", "IsVisible", "VisualElement", "IsVisible")
			}));
		}
	}

	static int GetLine(GeneratorDriverRunResult result) => result.Diagnostics.Single().Location.GetLineSpan().StartLinePosition.Line;

	// Depth gets a method, because a control for which nothing is generated has a warning of its own
	static string Control(string declaration, string members) => AppModeHost.App($"[GenerateMarkupExtensions] public class {declaration} {{ {members} public int Depth {{ get; set; }} }}");

	static IEnumerable<string> Diagnose(string source) => AppModeHost.Diagnose(AppModeHost.Compile(source)).Select(Describe);

	static string Describe(Diagnostic diagnostic) => $"{diagnostic.Severity} {diagnostic.Id}: {diagnostic.GetMessage(CultureInfo.InvariantCulture)}";

	static string DoesNotSet(string methodName, string typeName, string propertyName, string alternative) =>
		$"Warning {MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty}: Markup's {methodName}() doesn't set '{typeName}.{propertyName}'. Set the property directly or use {alternative}.";

	static string HiddenMember(string typeName, string propertyName, string mauiTypeName, string methodName) =>
		$"Info {MarkupDiagnosticIds.HiddenMemberSkipped}: No method was generated for '{typeName}.{propertyName}', because it hides '{mauiTypeName}.{propertyName}' and Markup's {methodName}() sets the hidden property. Use .Set({typeName}.{propertyName}Property, value).";

	// Stands for the severity that a .editorconfig file sets
	sealed class SuppressedIdProvider(string suppressedId) : SyntaxTreeOptionsProvider
	{
		public override GeneratedKind IsGenerated(SyntaxTree tree, CancellationToken cancellationToken) => GeneratedKind.Unknown;

		public override bool TryGetDiagnosticValue(SyntaxTree tree, string diagnosticId, CancellationToken cancellationToken, out ReportDiagnostic severity)
		{
			severity = ReportDiagnostic.Suppress;
			return diagnosticId == suppressedId;
		}

		public override bool TryGetGlobalDiagnosticValue(string diagnosticId, CancellationToken cancellationToken, out ReportDiagnostic severity)
		{
			severity = ReportDiagnostic.Default;
			return false;
		}
	}
}