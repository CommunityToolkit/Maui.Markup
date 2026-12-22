extern alias LibraryMode;

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// The text-alignment methods that Markup's own build adds to the DLL for MAUI's controls
[TestFixture]
class TextAlignmentLibraryTests
{
	const string rowOn = "[assembly: MarkupTextAlignment]";

	static readonly string entryCellRow =
		$"""
		#pragma warning disable CS0618
		[assembly: MarkupObsoletion(typeof(EntryCell), "{MarkupDiagnosticIds.EntryCellTextAlignment}")]
		#pragma warning restore CS0618
		""";

	// A MAUI of the future: a control whose properties come from a base that isn't ITextAlignment, a sealed one, and ones that get nothing
	const string futureMauiSource =
		"""
		using Microsoft.Maui;

		namespace Microsoft.Maui.Controls
		{
			public class View { }

			public class InputBase : View
			{
				public TextAlignment HorizontalTextAlignment { get; set; }

				public TextAlignment VerticalTextAlignment { get; set; }
			}

			public partial class InputIndicator : InputBase, ITextAlignment { }

			public class DerivedIndicator : InputIndicator { }

			[System.Runtime.Versioning.SupportedOSPlatform("ios17.0")]
			public sealed class SealedIndicator : InputBase, ITextAlignment { }

			class InternalIndicator : InputBase, ITextAlignment { }
		}
		""";

	[Test]
	public void EntryCellMethods_AreObsoleteWithMauisMessage()
	{
		// Arrange
		var source = LibraryModeHost.Source("", $"{rowOn}\n{entryCellRow}");

		// Act
		var (output, result) = LibraryModeHost.Run(source);

		// Assert
		var mauiMessage = output.GetTypeByMetadataName("Microsoft.Maui.Controls.EntryCell")!.GetAttributes()
			.Single(static attribute => attribute.AttributeClass!.Name is "ObsoleteAttribute").ConstructorArguments[0].Value;
		var classes = new[] { "", ".LeftToRight", ".RightToLeft" }
			.Select((namespaceSuffix, i) => output.GetTypeByMetadataName($"CommunityToolkit.Maui.Markup{namespaceSuffix}.EntryCell{(i is 0 ? "" : "TextAlignment")}Extensions")!)
			.ToList();
		var obsoleteSymbols = classes.Cast<ISymbol>().Concat(classes.SelectMany(static type => type.GetMembers().OfType<IMethodSymbol>())).ToList();

		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			AppModeHost.AssertNoErrors(output);

			// Three classes and twelve methods
			Assert.That(obsoleteSymbols, Has.Count.EqualTo(15));

			foreach (var symbol in obsoleteSymbols)
			{
				var attribute = symbol.GetAttributes().Single(static attribute => attribute.AttributeClass!.Name is "ObsoleteAttribute");

				Assert.That(attribute.ConstructorArguments[0].Value, Is.EqualTo($"{mauiMessage} This method will be removed in the .NET 12 release."), symbol.ToDisplayString());
				Assert.That(attribute.NamedArguments.Single(static argument => argument.Key is "DiagnosticId").Value.Value, Is.EqualTo(MarkupDiagnosticIds.EntryCellTextAlignment), symbol.ToDisplayString());
			}

			Assert.That(output.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.EntryExtensions")!.GetAttributes(), Is.Empty);
		}
	}

	[Test]
	public void ObsoleteTypeWithoutARow_ReportsAnError()
	{
		// Arrange
		var source = LibraryModeHost.Source("", rowOn);

		// Act
		var (output, result) = LibraryModeHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { MarkupDiagnosticIds.InvalidLibrarySetup }));
			Assert.That(result.Diagnostics.Single().GetMessage(CultureInfo.InvariantCulture), Does.Contain("Microsoft.Maui.Controls.EntryCell").And.Contain("MarkupObsoletion"));
			Assert.That(output.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.EntryCellExtensions"), Is.Null);
			Assert.That(output.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.EntryExtensions"), Is.Not.Null);
		}
	}

	[Test]
	public void WithoutTheTextAlignmentRow_NothingIsEmitted()
	{
		// Act
		var (_, result) = LibraryModeHost.Run(LibraryModeHost.Source(""));

		// Assert
		Assert.That(result.GeneratedSources, Is.Empty);
	}

	[Test]
	public void NewMauiType_IsEmitted()
	{
		// Act
		var (output, result) = RunOnFutureMaui();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning), Is.Empty);
			Assert.That(result.GeneratedSources.Select(static generated => generated.HintName),
				Is.EquivalentTo(new[] { "InputIndicatorTextAlignment.g.cs", "SealedIndicatorTextAlignment.g.cs" }));
		}

		Snapshot.AssertMatches("LibraryMode/TextAlignment_OfANewMauiType.txt",
			AppModeHost.Format(result.GeneratedSources.Where(static generated => generated.HintName is "InputIndicatorTextAlignment.g.cs")));
	}

	[Test]
	public void SealedMauiType_IsNotGeneric()
	{
		// Act
		var (output, _) = RunOnFutureMaui();

		// Assert
		var methods = output.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.SealedIndicatorExtensions")!.GetMembers().OfType<IMethodSymbol>().ToList();

		using (Assert.EnterMultipleScope())
		{
			Assert.That(methods, Has.Count.EqualTo(8));
			Assert.That(methods.Select(static method => method.TypeParameters.Length), Is.All.Zero);
		}
	}

	[Test]
	public void PlatformAttribute_OfAControl_IsCopied()
	{
		// Act
		var (output, _) = RunOnFutureMaui();

		// Assert
		var type = output.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.SealedIndicatorExtensions")!;
		var symbols = type.GetMembers().OfType<IMethodSymbol>().Cast<ISymbol>().Prepend(type).ToList();

		using (Assert.EnterMultipleScope())
		{
			Assert.That(symbols, Has.Count.EqualTo(9));

			foreach (var symbol in symbols)
			{
				Assert.That(symbol.GetAttributes().Select(static attribute => attribute.AttributeClass!.Name), Has.Member("SupportedOSPlatformAttribute"), symbol.ToDisplayString());
			}
		}
	}

	// A control family turns on a type's properties, which puts two generated files into one class
	[Test]
	public void TypeWithRows_DocumentsItsClassOnce()
	{
		// Arrange
		const string controlRow = "[assembly: GenerateMarkupExtensions(typeof(InputIndicator))]";
		const string members = "public partial class InputIndicator { public int Ticks { get; set; } }";

		// Act
		var (output, result) = RunOnFutureMaui(controlRow, members);

		// Assert
		var generated = AppModeHost.Format(result.GeneratedSources);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Diagnostics, Is.Empty);
			AppModeHost.AssertNoErrors(output);
			Assert.That(result.GeneratedSources.Select(static file => file.HintName), Has.Member("InputIndicatorExtensions.g.cs").And.Member("InputIndicatorTextAlignment.g.cs"));
			Assert.That(generated.Split("/// <summary>Markup methods for <see cref=\"global::Microsoft.Maui.Controls.InputIndicator\"/>."), Has.Length.EqualTo(2));
		}
	}

	// Markup's own LabelExtensions already has a summary
	[Test]
	public void ClassWithAHandWrittenPart_GetsNoSecondSummary()
	{
		// Act
		var (output, result) = RunOnFutureMaui(handWrittenSource: "namespace CommunityToolkit.Maui.Markup { /// <summary>Hand-written.</summary>\npublic static partial class InputIndicatorExtensions { } }");

		// Assert
		var generated = AppModeHost.Format(result.GeneratedSources);

		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(generated, Does.Not.Contain("/// <summary>Markup methods for <see cref=\"global::Microsoft.Maui.Controls.InputIndicator\"/>."));
			Assert.That(generated, Does.Contain("/// <summary>Markup methods for <see cref=\"global::Microsoft.Maui.Controls.SealedIndicator\"/>."));
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	public void EmittedText_IsTheSameInEveryCulture(string cultureName)
	{
		// Arrange
		var expected = GenerateIn(CultureInfo.InvariantCulture);

		// Act
		var actual = GenerateIn(CultureInfo.GetCultureInfo(cultureName));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.EqualTo(expected));
			Assert.That(expected, Does.Contain("this TInputIndicator inputIndicator)"));
		}
	}

	[Test]
	public void UnrelatedEdit_ReusesTheAlignmentFiles()
	{
		// Arrange
		var compilation = LibraryModeHost.Compile(LibraryModeHost.Source("", $"{rowOn}\n{entryCellRow}"))
			.AddSyntaxTrees(LibraryModeHost.Parse("class Unrelated { }", "Unrelated.cs"));
		var unrelatedTree = compilation.SyntaxTrees.Single(static tree => tree.FilePath is "Unrelated.cs");
		var additionalTexts = LibraryModeHost.CreateAdditionalTexts(LibraryModeHost.EmptyDocumentation, LibraryModeHost.EmptyShippedApi);
		var driver = LibraryModeHost.CreateDriver(additionalTexts).RunGenerators(compilation);

		// Act
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(unrelatedTree, LibraryModeHost.Parse("class Unrelated { void Run() { } }", "Unrelated.cs")));

		// Assert
		var result = driver.GetRunResult().Results.Single();
		var reasons = result.TrackedSteps["TextAlignment"].SelectMany(static step => step.Outputs).Select(static output => output.Reason).ToList();

		using (Assert.EnterMultipleScope())
		{
			Assert.That(reasons, Has.Count.EqualTo(6).And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(result.TrackedOutputSteps["SourceOutput"].SelectMany(static step => step.Outputs).Select(static output => output.Reason),
				Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	static string GenerateIn(CultureInfo culture)
	{
		var originalCulture = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo.CurrentCulture = culture;

			return AppModeHost.Format(RunOnFutureMaui().Result.GeneratedSources);
		}
		finally
		{
			CultureInfo.CurrentCulture = originalCulture;
		}
	}

	// The library-mode generator on a Markup build against a Microsoft.Maui.Controls that has other types
	static (Compilation Output, GeneratorRunResult Result) RunOnFutureMaui(string moreRows = "", string mauiMembers = "", string handWrittenSource = "")
	{
		var compilation = LibraryModeHost.Compile(LibraryModeHost.Source("", $"{rowOn}\n{moreRows}").Replace("using Demo;", "", StringComparison.Ordinal));
		var references = compilation.References
			.Where(static reference => !Path.GetFileName(reference.Display)!.StartsWith("Microsoft.Maui.Controls", StringComparison.Ordinal)
				&& !Path.GetFileName(reference.Display)!.StartsWith("CommunityToolkit", StringComparison.Ordinal))
			.ToList();

		var futureMaui = CSharpCompilation.Create(
			"Microsoft.Maui.Controls",
			[LibraryModeHost.Parse(futureMauiSource, "Maui.cs"), LibraryModeHost.Parse($"namespace Microsoft.Maui.Controls {{ {mauiMembers} }}", "Members.cs")],
			references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
		using var assembly = new MemoryStream();
		var emitResult = futureMaui.Emit(assembly);
		Assert.That(emitResult.Diagnostics.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		compilation = compilation.WithReferences([.. references, MetadataReference.CreateFromImage(assembly.ToArray())])
			.AddSyntaxTrees(LibraryModeHost.Parse(handWrittenSource, "HandWritten.cs"));
		var additionalTexts = LibraryModeHost.CreateAdditionalTexts(LibraryModeHost.EmptyDocumentation, LibraryModeHost.EmptyShippedApi);
		var driver = LibraryModeHost.CreateDriver(additionalTexts).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

		return (output, driver.GetRunResult().Results.Single());
	}
}