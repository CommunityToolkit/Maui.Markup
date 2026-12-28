using System.Text;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class ObjectInitializerFixAllTests
{
	[Test]
	public async Task FixAll_ObjectsInTwoFiles_ConvertsBothAndReportsNothingAfter()
	{
		// Arrange
		const string first = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class First { View A() => new Border { Content = new Label { Text = \"a\" } }; }";
		const string second = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class Second { View A() => new Entry { Placeholder = \"b\" }; }";
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From(first), SourceText.From(second));

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		// Assert
		var project = workspace.CurrentSolution.Projects.Single();
		var fixedTexts = await ReadTextsAsync(project);
		var remainingDiagnostics = await ObjectInitializerWorkspace.GetObjectInitializerDiagnosticsAsync(project);
		Assert.Multiple(() =>
		{
			Assert.That(fixedTexts, Is.EqualTo(new[]
			{
				"using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class First { View A() => new Border().Content(new Label().Text(\"a\")); }",
				"using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class Second { View A() => new Entry().Placeholder(\"b\"); }"
			}));
			Assert.That(remainingDiagnostics, Is.Empty);
		});
	}

	[Test]
	public async Task FixAll_FileWithByteOrderMarkAndSpaces_KeepsThem()
	{
		// Arrange
		var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
		const string code = "using CommunityToolkit.Maui.Markup;\r\nusing Microsoft.Maui.Controls;\r\nclass V\r\n{\r\n    View A() => new Label\r\n    {\r\n        Text = \"a\",\r\n        FontSize = 4\r\n    };\r\n}\r\n";
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From(code, encoding));

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		// Assert
		var text = await workspace.CurrentSolution.Projects.Single().Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken);
		Assert.Multiple(() =>
		{
			Assert.That(text.ToString(), Is.EqualTo("using CommunityToolkit.Maui.Markup;\r\nusing Microsoft.Maui.Controls;\r\nclass V\r\n{\r\n    View A() => new Label()\r\n        .Text(\"a\")\r\n        .FontSize(4);\r\n}\r\n"));
			Assert.That(text.Encoding?.GetPreamble(), Is.EqualTo(encoding.GetPreamble()));
		});
	}

	// The case tests declare the generated method by hand. This one takes it from the real generator, so a change to the attribute it writes can't go unnoticed.
	// The generator adds Heading() for the control, and registers TextColor for Markup's own TextColor().
	[TestCase("Heading = \"a\"", "Heading(\"a\")")]
	[TestCase("TextColor = Colors.Red", "TextColor(Colors.Red)")]
	[TestCase("FontAttributes = FontAttributes.Bold", "Bold()")]
	[TestCase("FormattedText = new FormattedString()", "FormattedText(new FormattedString())")]
	[TestCase("FormattedText = new FormattedString { Spans = { new Span() } }", "FormattedText(new FormattedString().Spans(new Span()))")]
	public async Task FixAll_AppControlIsOptedIn_CallsMethodOfItsProperty(string member, string call)
	{
		// Arrange
		var code = $$"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui;
			using Microsoft.Maui.Controls;
			using Microsoft.Maui.Graphics;

			[assembly: GenerateMarkupExtensions(typeof(Card))]

			public class Card : ContentView, ITextStyle
			{
				public static readonly BindableProperty HeadingProperty = BindableProperty.Create(nameof(Heading), typeof(string), typeof(Card));
				public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(Card));
				public static readonly BindableProperty FontAttributesProperty = BindableProperty.Create(nameof(FontAttributes), typeof(FontAttributes), typeof(Card), FontAttributes.None);
				public static readonly BindableProperty FormattedTextProperty = BindableProperty.Create(nameof(FormattedText), typeof(FormattedString), typeof(Card));

				public string? Heading
				{
					get => (string?)GetValue(HeadingProperty);
					set => SetValue(HeadingProperty, value);
				}

				public Color TextColor
				{
					get => (Color)GetValue(TextColorProperty);
					set => SetValue(TextColorProperty, value);
				}

				public FontAttributes FontAttributes
				{
					get => (FontAttributes)GetValue(FontAttributesProperty);
					set => SetValue(FontAttributesProperty, value);
				}

				public FormattedString? FormattedText
				{
					get => (FormattedString?)GetValue(FormattedTextProperty);
					set => SetValue(FormattedTextProperty, value);
				}

				public Microsoft.Maui.Font Font => default;
				public double CharacterSpacing => 0;
			}

			public class V { public View A() => new Card { {{member}} }; }
			""";
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From(code));
		await ObjectInitializerWorkspace.AddGeneratedDocumentsAsync(workspace, new GenerateMarkupExtensionsGenerator());

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		// Assert
		var fixedCompilation = await workspace.CurrentSolution.Projects.Single().GetCompilationAsync(TestContext.CurrentContext.CancellationToken);
		Assert.Multiple(() =>
		{
			Assert.That(fixedCompilation?.SyntaxTrees.First().ToString(), Does.Contain($"public View A() => new Card().{call};"));
			Assert.That(fixedCompilation?.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning), Is.Empty);
		});
	}

	// The generator adds these methods for every control that implements ITextAlignment, opted in or not.
	[TestCase("HorizontalTextAlignment = TextAlignment.Center", "TextCenterHorizontal()")]
	[TestCase("VerticalTextAlignment = TextAlignment.End", "TextBottom()")]
	public async Task FixAll_AppControlAlignsText_CallsGeneratedMethod(string member, string call)
	{
		// Arrange
		var code = $$"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui;
			using Microsoft.Maui.Controls;

			namespace App;

			public class Badge : ContentView, ITextAlignment
			{
				public static readonly BindableProperty HorizontalTextAlignmentProperty = BindableProperty.Create(nameof(HorizontalTextAlignment), typeof(TextAlignment), typeof(Badge), TextAlignment.Start);
				public static readonly BindableProperty VerticalTextAlignmentProperty = BindableProperty.Create(nameof(VerticalTextAlignment), typeof(TextAlignment), typeof(Badge), TextAlignment.Start);

				public TextAlignment HorizontalTextAlignment
				{
					get => (TextAlignment)GetValue(HorizontalTextAlignmentProperty);
					set => SetValue(HorizontalTextAlignmentProperty, value);
				}

				public TextAlignment VerticalTextAlignment
				{
					get => (TextAlignment)GetValue(VerticalTextAlignmentProperty);
					set => SetValue(VerticalTextAlignmentProperty, value);
				}
			}

			public class V { public View A() => new Badge { {{member}} }; }
			""";
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From(code));
		await ObjectInitializerWorkspace.AddGeneratedDocumentsAsync(workspace, new TextAlignmentExtensionsGenerator());

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		// Assert
		var fixedCompilation = await workspace.CurrentSolution.Projects.Single().GetCompilationAsync(TestContext.CurrentContext.CancellationToken);
		Assert.Multiple(() =>
		{
			Assert.That(fixedCompilation?.SyntaxTrees.First().ToString(), Does.Contain($"public View A() => new Badge().{call};"));
			Assert.That(fixedCompilation?.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
		});
	}

	// `new IntBox().TextCenterHorizontal()` returns `Box<int>`, so converting it could break the code around it.
	[Test]
	public async Task FixAll_GenericAppControlAlignsText_ConvertsAllButTheDerivedControl()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui;
			using Microsoft.Maui.Controls;

			namespace App;

			public class Box<T> : ContentView, ITextAlignment
			{
				public TextAlignment HorizontalTextAlignment { get; set; }
				public TextAlignment VerticalTextAlignment { get; set; }
			}

			public class IntBox : Box<int>;

			public class V
			{
				public View A() => new Box<int> { HorizontalTextAlignment = TextAlignment.Center };
				public View B() => new Label { HorizontalTextAlignment = TextAlignment.Center };
				public View C() => new IntBox { HorizontalTextAlignment = TextAlignment.Center };
			}
			""";
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From(code));
		await ObjectInitializerWorkspace.AddGeneratedDocumentsAsync(workspace, new TextAlignmentExtensionsGenerator());

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		// Assert
		var fixedCompilation = await workspace.CurrentSolution.Projects.Single().GetCompilationAsync(TestContext.CurrentContext.CancellationToken);
		var fixedCode = fixedCompilation?.SyntaxTrees.First().ToString();
		Assert.Multiple(() =>
		{
			Assert.That(fixedCode, Does.Contain("public View A() => new Box<int>().TextCenterHorizontal();"));
			Assert.That(fixedCode, Does.Contain("public View B() => new Label().TextCenterHorizontal();"));
			Assert.That(fixedCode, Does.Contain("public View C() => new IntBox { HorizontalTextAlignment = TextAlignment.Center };"));
			Assert.That(fixedCompilation?.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
		});
	}

	static async Task<IReadOnlyList<string>> ReadTextsAsync(Project project)
		=> await Task.WhenAll(project.Documents.OrderBy(static document => document.Name, StringComparer.Ordinal).Select(static async document => (await document.GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString()));
}