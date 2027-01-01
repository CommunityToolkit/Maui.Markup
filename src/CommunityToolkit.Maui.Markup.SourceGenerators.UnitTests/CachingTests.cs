using System.Collections;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class CachingTests
{
	const string controlFileName = "Gauge.cs";
	const string unrelatedFileName = "Unrelated.cs";

	static readonly string gaugeSource = AppModeHost.App(
		"""
		public class GaugeBase<TValue> : ContentView
		{
			public ICommand? Command { get; set; }

			public object? CommandParameter { get; set; }
		}

		[GenerateMarkupExtensions]
		public class Gauge : GaugeBase<string>
		{
			public double Level { get; set; }
		}
		""");

	static readonly string dialSource = AppModeHost.App(
		"""
		public partial class DialBase : ContentView { }

		[GenerateMarkupExtensions]
		public class Dial : DialBase
		{
			public int Ticks { get; set; }
		}
		""");

	static readonly string[] stepNames = ["Controls", "Classes"];

	static readonly string sourceWithARegistrationAndAWarning = AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public class Tag : ContentView
		{
			public static readonly BindableProperty TextProperty = null!;

			public string Text { get; set; } = "";

			public int Row { get; set; }
		}
		""");

	// A sealed control, a generic one and two with the same simple name
	static readonly string alignedControlsSource = AppModeHost.App(
		"""
		public sealed class Tag : View, ITextAlignment { public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } }

		public class Choice<TItem, TBase> : View, ITextAlignment where TItem : TBase, IComparable<TItem> { public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } }

		public class Badge : View, ITextAlignment { public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } }

		public class Page
		{
			public class Badge : View, ITextAlignment { public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } }
		}
		""");

	static readonly string librarySource = LibraryModeHost.Source(
		"""
		public class Gauge : View
		{
			public int Level { get; set; }
		}

		public class Dial : View
		{
			public int Ticks { get; set; }
		}
		""",
		"""
		[assembly: GenerateMarkupExtensions(typeof(Gauge))]
		[assembly: GenerateMarkupExtensions(typeof(Dial))]
		""");

	// The UI of the first page has code in two files, so it gets two generated files
	static readonly string rebuiltPagesSource =
		"""
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		namespace Demo;
		[RebuildOnHotReload]
		partial class NewsPage : ContentPage
		{
			public NewsPage() => Content = new Grid { list };

			protected override void OnAppearing() => list.ItemsSource = new[] { "a" };
		}

		[RebuildOnHotReload]
		partial class SettingsPage : ContentPage
		{
			public SettingsPage() => Content = new Label { Text = "Settings" };
		}

		[RebuildOnHotReload]
		partial class PageWithAProblem : ContentPage
		{
			public PageWithAProblem(string title) => Content = new Label { Text = title };
		}

		[RebuildOnHotReload]
		class PageWithoutContent : ContentPage;
		""";

	[Test]
	public void UnrelatedEdit_ReusesEveryCachedOutput()
	{
		// Act
		var result = RunAfterEdit(unrelatedFileName, "class Unrelated { void Run() { } }");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedSteps["Controls"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedSteps["Classes"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	[Test]
	public void CommentAboveTheControl_ReusesTheEmittedClass()
	{
		// Act
		var result = RunAfterEdit(controlFileName, gaugeSource.Replace("[GenerateMarkupExtensions]", "// A comment that moves the class down\n[GenerateMarkupExtensions]", StringComparison.Ordinal));

		// Assert
		Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
	}

	[Test]
	public void EditingOneControl_RegeneratesOnlyThatControl()
	{
		// Act
		var result = RunAfterEdit(controlFileName, gaugeSource.Replace("Level", "Position", StringComparison.Ordinal));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]).Where(static reason => reason is IncrementalStepRunReason.Modified), Has.Exactly(1).Items);
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]).Where(static reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged), Has.Exactly(2).Items);
			Assert.That(AppModeHost.Format(result.GeneratedSources), Does.Contain("Position"));
		}
	}

	// The base class has no attribute, so only its control asks for it to be read again
	[Test]
	public void EditingABaseClassInAnotherFile_RegeneratesItsMethods()
	{
		// Act
		var result = RunAfterEdit(unrelatedFileName, "namespace Demo { public partial class DialBase { public int Added { get; set; } } }");

		// Assert
		Assert.That(AppModeHost.Format(result.GeneratedSources), Does.Contain("Added"));
	}

	[Test]
	public void PipelineValues_HoldNoRoslynObjects()
	{
		// Act
		var result = RunAfterEdit(unrelatedFileName, "class Unrelated { }");

		// Assert
		var offenders = new List<string>();
		foreach (var stepName in stepNames)
		{
			foreach (var (value, _) in result.TrackedSteps[stepName].SelectMany(static step => step.Outputs))
			{
				FindRoslynObjects(value, stepName, new HashSet<object>(ReferenceEqualityComparer.Instance), offenders);
			}
		}

		Assert.That(offenders, Is.Empty);
	}

	[Test]
	public void UnrelatedEdit_ReusesTheRegistrations()
	{
		// Act
		var result = RunAfterEdit(unrelatedFileName, "class Unrelated { void Run() { } }", sourceWithARegistrationAndAWarning);

		// Assert
		Assert.That(GetReasons(result.TrackedSteps["Registrations"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
	}

	[Test]
	public void RegistrationsAndDiagnostics_HoldNoRoslynObjects()
	{
		// Act
		var result = RunAfterEdit(unrelatedFileName, "class Unrelated { }", sourceWithARegistrationAndAWarning);

		// Assert
		var offenders = new List<string>();
		foreach (var stepName in new[] { "Registrations", "Diagnostics" })
		{
			var values = result.TrackedSteps[stepName].SelectMany(static step => step.Outputs).Select(static output => output.Value).ToList();
			Assert.That(values, Is.Not.Empty);

			foreach (var value in values)
			{
				FindRoslynObjects(value, stepName, new HashSet<object>(ReferenceEqualityComparer.Instance), offenders);
			}
		}

		Assert.That(offenders, Is.Empty);
	}

	[TestCase("")]
	[TestCase("class Naming { const string Name = nameof(CommunityToolkit.Maui.Markup.TextAlignmentExtensions_Label); }")]
	public void UnrelatedEdit_ReusesTheTextAlignmentOutputs(string namingSource)
	{
		// Act
		var result = RunTextAlignmentAfterEdit(unrelatedFileName, "class Unrelated { void Run() { } }", namingSource);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedSteps["AppControls"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedSteps["Forwarders"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	[Test]
	public void EditingOneControl_RegeneratesOnlyItsTextAlignmentClasses()
	{
		// Act
		var result = RunTextAlignmentAfterEdit(controlFileName, alignedControlsSource.Replace("sealed class Tag", "class Tag", StringComparison.Ordinal));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedSteps["AppControls"]).Where(static reason => reason is IncrementalStepRunReason.Modified), Has.Exactly(1).Items);
			Assert.That(GetReasons(result.TrackedSteps["AppControls"]).Where(static reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged), Has.Exactly(3).Items);
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]).Where(static reason => reason is IncrementalStepRunReason.Modified), Has.Exactly(1).Items);
		}
	}

	[Test]
	public void TextAlignmentPipelineValues_HoldNoRoslynObjects()
	{
		// Act
		var result = RunTextAlignmentAfterEdit(unrelatedFileName, "class Unrelated { void Run() { } }");

		// Assert
		var offenders = new List<string>();
		foreach (var stepName in new[] { "AppControls", "Forwarders" })
		{
			var values = result.TrackedSteps[stepName].SelectMany(static step => step.Outputs).Select(static output => output.Value).ToList();
			Assert.That(values, Is.Not.Empty);

			foreach (var value in values)
			{
				FindRoslynObjects(value, stepName, new HashSet<object>(ReferenceEqualityComparer.Instance), offenders);
			}
		}

		Assert.That(offenders, Is.Empty);
	}

	[TestCase(unrelatedFileName, "class Unrelated { void Run() { } }")]
	[TestCase(controlFileName, null)]
	public void EditThatKeepsTheUI_ReusesEveryRebuild(string editedFileName, string? editedSource)
	{
		// Arrange
		editedSource ??= rebuiltPagesSource.Replace("[RebuildOnHotReload]", "// A comment that moves the class down\n[RebuildOnHotReload]", StringComparison.Ordinal);

		// Act
		var result = RunRebuildAfterEdit(editedFileName, editedSource);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedSteps["Rebuilds"]), Has.Exactly(4).Items.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedSteps["RebuildFiles"]), Has.Exactly(4).Items.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedOutputSteps.SelectMany(static steps => steps.Value)), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	[Test]
	public void EditingOnePage_WritesOnlyItsRebuildAgain()
	{
		// Act
		var result = RunRebuildAfterEdit(controlFileName, rebuiltPagesSource.Replace("Text = \"Settings\"", "Text = \"Options\"", StringComparison.Ordinal));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]).Where(static reason => reason is IncrementalStepRunReason.Modified), Has.Exactly(1).Items);
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]).Where(static reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged), Has.Exactly(3).Items);
			Assert.That(result.GeneratedSources.Single(static source => source.HintName.Contains("SettingsPage", StringComparison.Ordinal)).SourceText.ToString(), Does.Contain("Options"));
		}
	}

	// The IDE runs the generator again after every edit, so a search through the whole project must not run again for each page
	[Test]
	public void PagesThatFillTheirToolbar_ReadAnotherFileOnce()
	{
		// Arrange
		var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);
		var pages = string.Concat(Enumerable.Range(0, 5).Select(static number => $$"""
			[CommunityToolkit.Maui.Markup.RebuildOnHotReload]
			partial class Page{{number}} : Microsoft.Maui.Controls.ContentPage
			{
				public Page{{number}}() => Build();

				void Build()
				{
					ToolbarItems.Add(new Microsoft.Maui.Controls.ToolbarItem());
					Content = new Microsoft.Maui.Controls.Label();
				}
			}

			"""));
		var text = new CountingText(SourceText.From("class Unrelated { }"));
		var compilation = GeneratorTestHost.CreateCompilation("App", [GeneratorTestHost.Parse(pages, "Pages.cs", parseOptions), CSharpSyntaxTree.ParseText(text, parseOptions, unrelatedFileName)]);
		var readsBefore = text.ReadCount;

		// Act
		var result = GeneratorTestHost.Run(compilation, parseOptions).Result;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.GeneratedTrees.Select(static tree => tree.ToString()).Where(static code => code.Contains("this.ToolbarItems", StringComparison.Ordinal)), Has.Exactly(5).Items);
			Assert.That(text.ReadCount - readsBefore, Is.EqualTo(1));
		}
	}

	[Test]
	public void RebuildPipelineValues_HoldNoRoslynObjects()
	{
		// Act
		var result = RunRebuildAfterEdit(unrelatedFileName, "class Unrelated { void Run() { } }");

		// Assert
		var offenders = new List<string>();
		foreach (var stepName in new[] { "Rebuilds", "RebuildFiles" })
		{
			var values = result.TrackedSteps[stepName].SelectMany(static step => step.Outputs).Select(static output => output.Value).ToList();
			Assert.That(values, Is.Not.Empty);

			foreach (var value in values)
			{
				FindRoslynObjects(value, stepName, new HashSet<object>(ReferenceEqualityComparer.Instance), offenders);
			}
		}

		Assert.That(offenders, Is.Empty);
	}

	[TestCase("Unrelated.cs", "class Unrelated { void Run() { } }")]
	[TestCase("Library.cs", null)]
	public void LibraryMode_AnEditThatKeepsTheRows_ReusesEveryCachedOutput(string editedFileName, string? editedSource)
	{
		// Arrange
		editedSource ??= librarySource.Replace("[assembly:", "// A comment that moves the rows down\n[assembly:", StringComparison.Ordinal);

		// Act
		var result = RunLibraryAfterEdit(librarySource, editedFileName, editedSource);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedSteps["Documentation"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedSteps["Classes"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	[Test]
	public void LibraryMode_EditingOneType_RegeneratesOnlyItsClass()
	{
		// Act
		var result = RunLibraryAfterEdit(librarySource, "Library.cs", librarySource.Replace("Ticks", "Notches", StringComparison.Ordinal));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]).Where(static reason => reason is IncrementalStepRunReason.Modified), Has.Exactly(1).Items);
			Assert.That(GetReasons(result.TrackedOutputSteps["SourceOutput"]).Where(static reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged), Has.Exactly(1).Items);
			Assert.That(AppModeHost.Format(result.GeneratedSources), Does.Contain("Notches"));
		}
	}

	[Test]
	public void LibraryMode_PipelineValues_HoldNoRoslynObjects()
	{
		// Arrange
		var source = librarySource.Replace("[assembly:", "[assembly: MarkupTextAlignment]\n[assembly: MarkupSetter(typeof(Gauge), \"Missing\")]\n[assembly:", StringComparison.Ordinal);

		// Act
		var result = RunLibraryAfterEdit(source, "Unrelated.cs", "class Unrelated { }");

		// Assert
		var offenders = new List<string>();
		foreach (var stepName in new[] { "Documentation", "Library", "Classes", "TextAlignment", "Diagnostics" })
		{
			Assert.That(result.TrackedSteps[stepName], Is.Not.Empty);

			foreach (var (value, _) in result.TrackedSteps[stepName].SelectMany(static step => step.Outputs))
			{
				FindRoslynObjects(value, stepName, new HashSet<object>(ReferenceEqualityComparer.Instance), offenders);
			}
		}

		Assert.That(offenders, Is.Empty);
	}

	static GeneratorRunResult RunTextAlignmentAfterEdit(string editedFileName, string editedSource, string namingSource = "")
	{
		var compilation = GeneratorTestHost.CreateCompilation("App",
		[
			GeneratorTestHost.Parse(alignedControlsSource, controlFileName),
			GeneratorTestHost.Parse(namingSource, "Naming.cs"),
			GeneratorTestHost.Parse("class Unrelated { }", unrelatedFileName)
		]);
		var editedTree = compilation.SyntaxTrees.Single(tree => tree.FilePath == editedFileName);

		var driver = GeneratorTestHost.CreateDriver().RunGenerators(compilation);
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(editedTree, GeneratorTestHost.Parse(editedSource, editedFileName)));

		var result = driver.GetRunResult().Results.Single(static generatorResult => generatorResult.Generator.GetGeneratorType() == typeof(TextAlignmentExtensionsGenerator));
		Assert.That(result.Exception, Is.Null);

		return result;
	}

	static GeneratorRunResult RunRebuildAfterEdit(string editedFileName, string editedSource)
	{
		var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);
		var compilation = GeneratorTestHost.CreateCompilation("App",
		[
			GeneratorTestHost.Parse(rebuiltPagesSource, controlFileName, parseOptions),
			GeneratorTestHost.Parse("namespace Demo; partial class NewsPage { readonly Microsoft.Maui.Controls.CollectionView list = new(); }", "NewsPage.Views.cs", parseOptions),
			GeneratorTestHost.Parse("class Unrelated { }", unrelatedFileName, parseOptions)
		]);
		var editedTree = compilation.SyntaxTrees.Single(tree => tree.FilePath == editedFileName);

		var driver = GeneratorTestHost.CreateDriver(parseOptions).RunGenerators(compilation);
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(editedTree, GeneratorTestHost.Parse(editedSource, editedFileName, parseOptions)));

		var result = driver.GetRunResult().Results.Single(static generatorResult => generatorResult.Generator.GetGeneratorType() == typeof(RebuildOnHotReloadGenerator));
		Assert.That(result.Exception, Is.Null);

		return result;
	}

	static GeneratorRunResult RunLibraryAfterEdit(string source, string editedFileName, string editedSource)
	{
		var compilation = LibraryModeHost.Compile(source).AddSyntaxTrees(LibraryModeHost.Parse("class Unrelated { }", "Unrelated.cs"));
		var editedTree = compilation.SyntaxTrees.Single(tree => tree.FilePath == editedFileName);

		var driver = LibraryModeHost.CreateDriver().RunGenerators(compilation);
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(editedTree, LibraryModeHost.Parse(editedSource, editedFileName)));

		var result = driver.GetRunResult().Results.Single();
		Assert.That(result.Exception, Is.Null);

		return result;
	}

	static GeneratorRunResult RunAfterEdit(string editedFileName, string editedSource, string? additionalSource = null)
	{
		var compilation = GeneratorTestHost.CreateCompilation("App",
		[
			GeneratorTestHost.Parse(gaugeSource, controlFileName),
			GeneratorTestHost.Parse(dialSource, "Dial.cs"),
			GeneratorTestHost.Parse("class Unrelated { }", unrelatedFileName),
			.. additionalSource is null ? [] : new[] { GeneratorTestHost.Parse(additionalSource, "Tag.cs") }
		]);
		var editedTree = compilation.SyntaxTrees.Single(tree => tree.FilePath == editedFileName);

		GeneratorDriver driver = CSharpGeneratorDriver.Create(
			[new GenerateMarkupExtensionsGenerator().AsSourceGenerator()],
			parseOptions: GeneratorTestHost.ParseOptions,
			driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
		driver = driver.RunGenerators(compilation);
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(editedTree, GeneratorTestHost.Parse(editedSource, editedFileName)));

		var result = driver.GetRunResult().Results.Single();
		Assert.That(result.Exception, Is.Null);

		return result;
	}

	static IEnumerable<IncrementalStepRunReason> GetReasons(IEnumerable<IncrementalGeneratorRunStep> steps) =>
		steps.SelectMany(static step => step.Outputs).Select(static output => output.Reason);

	// A symbol, syntax node or compilation in a cached value keeps old compilations alive and breaks caching
	static void FindRoslynObjects(object? value, string path, HashSet<object> visited, List<string> offenders)
	{
		if (value is null or string || value.GetType().IsPrimitive || value.GetType().IsEnum || !visited.Add(value))
		{
			return;
		}

		if (value is ISymbol or SyntaxNode or SyntaxTree or Compilation or SemanticModel or Microsoft.CodeAnalysis.Location or AttributeData)
		{
			offenders.Add($"{path}: {value.GetType().FullName}");
			return;
		}

		if (value is IEnumerable enumerable)
		{
			var index = 0;
			foreach (var element in enumerable)
			{
				FindRoslynObjects(element, $"{path}[{index++}]", visited, offenders);
			}
		}

		for (var type = value.GetType(); type is not null && type != typeof(object); type = type.BaseType)
		{
			foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
			{
				FindRoslynObjects(field.GetValue(value), $"{path}.{field.Name}", visited, offenders);
			}
		}
	}

	sealed class CountingText(SourceText text) : SourceText
	{
		public int ReadCount { get; private set; }

		public override Encoding? Encoding => text.Encoding;

		public override int Length => text.Length;

		public override char this[int position] => text[position];

		public override void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count) => text.CopyTo(sourceIndex, destination, destinationIndex, count);

		public override string ToString(TextSpan span)
		{
			ReadCount++;

			return text.ToString(span);
		}
	}
}