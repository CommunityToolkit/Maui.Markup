using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class RebuildOnHotReloadGeneratorTests
{
	// Only the rebuild that runs the copied code calls it by name
	const string callOfTheCopy = "GetProperty(\"__HotReloadContent";

	static readonly CSharpParseOptions debugOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);

	static readonly string usings =
		"""
		using System;
		using System.Collections.Generic;
		using System.Linq;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		using Aliased = Microsoft.Maui.Controls.Label;
		using static Demo.Helpers;

		""";

	[TestCaseSource(nameof(RebuiltShapes))]
	public void SupportedShape_GetsGeneratedCodeThatCompiles(string declarations, string expected)
	{
		// Arrange
		var source = Source(declarations);

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Where(static file => file.HintName.StartsWith("Demo.", StringComparison.Ordinal) && !file.HintName.StartsWith("Demo.BasePage", StringComparison.Ordinal))
				.Select(static file => file.Text.ReplaceLineEndings("\n")), Has.One.Contains(expected));
			Assert.That(files.Select(static file => file.Text), Has.Some.Contains(callOfTheCopy));
		});
	}

	[TestCaseSource(nameof(PagesWithWhatTheyPutBack))]
	public void Page_RemembersWhatItPutsBackWhenTheUICodeThrows(string declarations, string[] expectedCalls)
	{
		// Act
		var (problems, files) = Generate([Source(declarations)]);
		var code = files.Single(static file => file.HintName.StartsWith("Demo.Page_", StringComparison.Ordinal)).Text;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(code.Split('\n').Where(static line => line.StartsWith("previousUI.Keep", StringComparison.Ordinal)), Is.EqualTo(expectedCalls.Select(static call => $"previousUI.{call};")));
			Assert.That(code.Contains("previousUI.PutBackResourcesOfUnchangedContent();", StringComparison.Ordinal), Is.EqualTo(expectedCalls.Any(static call => call.StartsWith("KeepResource(", StringComparison.Ordinal))));
		});
	}

	[TestCaseSource(nameof(FailingShapes))]
	public void UnsupportedShape_GetsItsReasonAndNoCopyOfItsUI(string declarations, RebuildFailureReason expected)
	{
		// Arrange
		var compilation = Compile([Source(declarations)], debugOptions);

		// Act
		var result = Analyze(compilation, "Page");
		var (errors, files) = Generate([Source(declarations)]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Failure?.Reason, Is.EqualTo(expected));
			Assert.That(result.Failure?.Location.IsInSource, Is.True);
			Assert.That(result.Failure?.MessageArguments, Has.Some.Contains("Page").Or.Some.Contains("Outer"));
			Assert.That(errors, Is.Empty);
			Assert.That(files.Select(static file => file.Text), Has.None.Contains(callOfTheCopy));
		});
	}

	// The views on screen use the lambdas of the copy, and .NET Hot Reload deletes a lambda that is no longer in the code
	[TestCase(RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string text) => Content = new Button { Text = text }.Invoke(static button => button.Clicked += static (_, _) => Console.WriteLine(\"saved\")); }")]
	[TestCase(RebuildFailureReason.ViewInHandler, "partial class Page : ContentPage { int count; public Page() { var label = new Label(); SizeChanged += (_, _) => { count++; label.Text = \"saved\"; Console.WriteLine(\"saved\"); }; Content = label; } }")]
	[TestCase(RebuildFailureReason.DifferentContent, "partial class Page : ContentPage { public Page(int count) => Content = new Button().Invoke(static button => button.Clicked += static (_, _) => Console.WriteLine(\"saved\")); public Page(string name) => Content = new Label(); }")]
	[TestCase(RebuildFailureReason.ViewInHandler, "partial class Page : ContentPage { int count; public Page() { var label = new Label(); SizeChanged += (_, _) => Update(); Content = new VerticalStackLayout().Children(label, new Button().Invoke(static button => button.Clicked += static (_, _) => Console.WriteLine(\"saved\"))); void Update() { count++; label.Text = \"a\"; } } }")]
	[TestCase(RebuildFailureReason.KeepInField, "partial class Page : ContentPage { int count; Action Refresh { get; } public Page(string text) { var label = new Label { Text = text }; Refresh = () => { count++; label.Text = \"a\"; }; Content = new VerticalStackLayout().Children(label, new Button().Invoke(static button => button.Clicked += static (_, _) => Console.WriteLine(\"saved\"))); } }")]
	[TestCase(RebuildFailureReason.ViewInHandler, "partial class Page : ContentPage { int count; public Page() { const double wide = 600; var label = new Label(); SizeChanged += (_, _) => { count++; label.Text = Width is wide ? \"a\" : \"b\"; }; Content = new VerticalStackLayout().Children(label, new Button().Invoke(static button => button.Clicked += static (_, _) => Console.WriteLine(\"saved\"))); } }")]
	// The base class reports its problem, so the class itself has none
	[TestCase(null, "[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage(string title) => Content = new Grid { ClassId = title }; }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() : base(\"a\") => ((Grid)Content).Add(new Button().Invoke(static button => button.Clicked += static (_, _) => Console.WriteLine(\"saved\"))); }")]
	public void ClassWithAProblem_KeepsItsLambdasWithoutRunningThem(RebuildFailureReason? expected, string declarations)
	{
		// Arrange
		var source = Source(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations));

		// Act
		var result = Analyze(Compile([source], debugOptions), "Page");
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Failure?.Reason, Is.EqualTo(expected));
			Assert.That(errors, Is.Empty);
			Assert.That(files.Select(static file => file.Text), Has.Some.Contains("Console.WriteLine(\"saved\")"));
			Assert.That(files.Select(static file => file.Text), Has.Some.Contains("Demo.Page keeps its old UI after a Hot Reload").And.Contains("MCTM024"));
			Assert.That(files.Select(static file => file.Text), Has.None.Contains(callOfTheCopy));
		});
	}

	[Test]
	public void CopyThatDoesNotCompile_LosesItsStatementsButNotItsMembers()
	{
		// Arrange
		// In the generated init accessor, value isn't the parameter
		var page = Source(Attribute("partial class Page : ContentPage { public Page(string value) => Content = new VerticalStackLayout().Children(new Label().Text(value), footer, new Button().OnClicked(static () => Console.WriteLine(\"saved\"))); }"));
		var field = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; namespace Demo; partial class Page { readonly View footer = new Button().OnClicked(static () => { }); }";

		// Act
		var (errors, files) = Generate([page, field]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files, Has.Count.EqualTo(2));
			// An edit that removes a member with lambdas can crash dotnet watch
			Assert.That(files.Select(static file => file.Text), Has.All.Contains("GC.KeepAlive("));
			Assert.That(files.Select(static file => file.Text), Has.None.Contains("saved").And.None.Contains("OnClicked"));
		});
	}

	// The generator doesn't see what other generators add, such as the commands of the MVVM Toolkit
	[TestCase("ViewModel viewModel", "CS1061")]
	[TestCase("GeneratedViewModel viewModel", "CS0246")]
	public void CopyThatUsesCodeOfAnotherGenerator_IsKept(string parameter, string expectedError)
	{
		// Arrange
		var source = Source($"{Attribute($"partial class Page : ContentPage {{ public Page({parameter}) => Content = new Button {{ Command = viewModel.SaveCommand }}.Invoke(static button => button.Clicked += static (_, _) => Console.WriteLine(\"saved\")); }}")}\npartial class ViewModel {{ }}");

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors.Select(static error => error.Id).Distinct(), Is.EqualTo(new[] { expectedError }));
			Assert.That(files.Single().Text, Does.Contain("Console.WriteLine(\"saved\")"));
		});
	}

	// The compiler reports Big() only once the other generator has added GeneratedName, so the check of the copy can't see that error
	[Test]
	public void CopyThatUsesAFileLocalMethodAndCodeOfAnotherGenerator_LeavesTheStatementOut()
	{
		// Arrange
		var source = Source($"{Attribute("partial class Page : ContentPage { public Page(ViewModel viewModel) => Content = new Label { Text = viewModel.GeneratedName }.Big(); }")}\npartial class ViewModel {{ }}\nfile static class LabelExtensions {{ public static Label Big(this Label label) => label; }}");

		// Act
		var (_, files) = Generate([source]);

		// Assert
		Assert.That(files.Single().Text, Does.Not.Contain("Big()"));
	}

	// The compiler warns in the developer's file when the generated code uses a parameter that the base class keeps
	[Test]
	public void ParameterOfAPrimaryConstructorInTwoFiles_CausesNoCompilerWarning()
	{
		// Arrange
		var page = Source("abstract class BasePage(string title) : ContentPage { protected string Heading => title; }\n[RebuildOnHotReload] partial class Page(string title) : BasePage(title) { readonly Label header = new() { Text = title }; void Build() => Content = new VerticalStackLayout().Children(header, footer); }");
		var field = "namespace Demo; partial class Page { readonly Microsoft.Maui.Controls.Label footer = new() { Text = title }; }";

		// Act
		var (output, result) = Run(Compile([page, field], debugOptions), debugOptions);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.GeneratedTrees.Count(static tree => tree.ToString().Contains("byte __HotReloadContent", StringComparison.Ordinal)), Is.EqualTo(2));
			Assert.That(output.GetDiagnostics().Select(static diagnostic => diagnostic.Id), Has.None.EqualTo("CS9107"));
		});
	}

	// The analyzer runs while the developer types
	[TestCase("Resources.Add(")]
	[TestCase("Resources.Add(\"accent\"")]
	[TestCase("Resources.Add(\"accent\", ")]
	public void HalfTypedCall_IsAnalyzedWithoutAnException(string statement)
	{
		// Arrange
		var compilation = Compile([Source(Attribute($"partial class Page : ContentPage {{ public Page(Color color) {{ Resources.Add(\"text\", color); Content = new Label(); {statement}"))], debugOptions);

		// Act & Assert
		Assert.That(() => Analyze(compilation, "Page"), Throws.Nothing);
	}

	// Also without copied code: an edit that comments out Content is often the first one of a session
	[TestCase("partial class Page : ContentPage { public Page() => Content = new Label(); }")]
	[TestCase("partial class Page : ContentPage { public Page(string title) => Content = new Label().Text(title); }")]
	[TestCase("partial class Page : ContentPage { }")]
	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { }")]
	public void EveryCopy_StartsWithLambdasThatTheConstructorDoesNotHave(string declarations)
	{
		// Arrange
		var source = Source(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations));

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Select(static file => file.Text.ReplaceLineEndings("\n")), Has.All.Contains("init\n{\nglobal::System.GC.KeepAlive(new global::System.Action[] { static () => { }, "));
		});
	}

	// An edit can remove the only view with a field in another file, and with it the first of the two copies
	[TestCase("new Label()", false)]
	[TestCase("new Button().OnClicked(static () => { })", true)]
	public void CopyOfAFieldInAnotherFile_HasLambdasOnlyWhenItNeedsThem(string view, bool expected)
	{
		// Arrange
		var page = Source(Attribute("partial class Page : ContentPage { public Page() => Content = new VerticalStackLayout().Children(footer, new Button().OnClicked(static () => { })); }"));
		var field = $"using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; namespace Demo; partial class Page {{ readonly View footer = {view}; }}";

		// Act
		var (errors, files) = Generate([page, field]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Single(static file => file.Text.Contains("byte __HotReloadContent1", StringComparison.Ordinal)).Text.Contains("KeepAlive", StringComparison.Ordinal), Is.EqualTo(expected));
			Assert.That(files.Single(static file => file.Text.Contains("byte __HotReloadContent\n", StringComparison.Ordinal) || file.Text.Contains("byte __HotReloadContent\r\n", StringComparison.Ordinal)).Text, Does.Contain("KeepAlive"));
		});
	}

	// A value that only a static callback changes is a value that the page changed
	[Test]
	public void ValueThatAStaticCallbackChanges_IsNotAssignedAgain()
	{
		// Arrange
		var source = Source(Attribute("""
			partial class Page : ContentPage
			{
				static readonly BindableProperty StepProperty = BindableProperty.Create("Step", typeof(int), typeof(Page), 0, propertyChanged: OnStepChanged);
				int _fontSize = 1;
				public Page() => Content = new Label { Text = $"step {_fontSize}" };
				static void OnStepChanged(BindableObject bindable, object oldValue, object newValue) => ((Page)bindable)._fontSize = (int)newValue;
			}
			"""));

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Single().Text, Does.Contain("new Label"));
			Assert.That(files.Single().Text, Does.Not.Contain("_fontSize = 1"));
		});
	}

	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] class Page : BasePage { }")]
	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\nclass MiddlePage : BasePage { }\n[RebuildOnHotReload] class Page : MiddlePage { public Page() => Title = \"a\"; }")]
	public void DerivedPageWithoutContent_HasNothingToReportAndNothingGenerated(string declarations)
	{
		// Arrange
		var compilation = Compile([Source(declarations)], debugOptions);

		// Act
		var result = Analyze(compilation, "Page");
		var (errors, files) = Generate([Source(declarations)]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result, Is.EqualTo(new RebuildResult(null, null, InheritsRebuild: true)));
			Assert.That(errors, Is.Empty);
			Assert.That(files, Has.Count.EqualTo(1));
		});
	}

	[Test]
	public void DerivedPageOfARebuiltPageInAnotherAssembly_HasNothingToReport()
	{
		// Arrange
		var (library, _) = Run(Compile([Source(Attribute("public partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }"))], debugOptions, "Library"), debugOptions);
		using var assembly = new MemoryStream();
		Assert.That(library.Emit(assembly).Success, Is.True);
		var compilation = Compile([Source(Attribute("class Page : BasePage { }"))], debugOptions, references: MetadataReference.CreateFromImage(assembly.ToArray()));

		// Act
		var result = Analyze(compilation, "Page");

		// Assert
		Assert.That(result, Is.EqualTo(new RebuildResult(null, null, InheritsRebuild: true)));
	}

	[Test]
	public void CompilationWithoutDebug_GetsNoGeneratedCode()
	{
		// Arrange
		var source = Source(Attribute("partial class Page : ContentPage { public Page() => Content = new Label(); }"));

		// Act
		var (errors, files) = Generate([source], GeneratorTestHost.ParseOptions);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files, Is.Empty);
		});
	}

	[Test]
	public void StatementInAnotherPartialFile_IsCopiedWithTheUsingsOfThatFile()
	{
		// Arrange
		var attributed = Source(Attribute("partial class Page : ContentPage { }"));
		var constructor = "#nullable disable\nusing Other = Microsoft.Maui.Controls.Button;\nusing Microsoft.Maui.Controls;\nnamespace Demo;\npartial class Page { public Page() => Content = new Other(); }";

		// Act
		var (errors, files) = Generate([attributed, constructor]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Single().Text, Does.Contain("using Other = Microsoft.Maui.Controls.Button;").And.Contain("#nullable disable").And.Not.Contain("Aliased"));
		});
	}

	[Test]
	public void FileWithNullableAnnotations_GetsNullableEnabled()
	{
		// Arrange
		var source = Source(Attribute("partial class Page : ContentPage { public Page() => Content = new Label(); }"));

		// Act
		var (_, files) = Generate([source]);

		// Assert
		Assert.That(files.Single().Text, Does.Contain("#nullable enable"));
	}

	[Test]
	[SetCulture("tr-TR")]
	public void HintNames_DifferWithoutRegardToCaseAndFitAFileName()
	{
		// Arrange
		var longName = new string('I', 300);
		var source = Source(string.Join("\n", new[] { "Page", "PAGE", "Page<T>", longName }.Select(static name => Attribute($"partial class {name} : ContentPage {{ public {name.Split('<')[0]}() => Content = new Label(); }}"))));

		// Act
		var (_, files) = Generate([source]);
		var hintNames = files.Select(static file => file.HintName).ToArray();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(hintNames, Has.Length.EqualTo(4));
			Assert.That(hintNames.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(4));
			Assert.That(hintNames, Has.All.Length.LessThan(200));
			Assert.That(hintNames, Does.Contain("Demo.Page_" + Hash("Demo.Page") + ".Rebuild.g.cs"));
		});

		static string Hash(string text) => text.Aggregate(2166136261u, static (value, character) => unchecked((value ^ character) * 16777619u)).ToString("x8", CultureInfo.InvariantCulture);
	}

	// Two files with the same name would throw, and then no page of the app gets a rebuild
	[Test]
	public void AttributeOnTwoPartsOfAClass_GetsOneGeneratedFile()
	{
		// Arrange
		var constructor = Source(Attribute("partial class Page : ContentPage { public Page() => Content = new Label(); }"));
		var otherPart = $"using CommunityToolkit.Maui.Markup;\nnamespace Demo;\n{Attribute("partial class Page { }")}";

		// Act
		var (errors, files) = Generate([constructor, otherPart]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors.Select(static error => error.Id), Is.EqualTo(new[] { "CS0579" }));
			Assert.That(files, Has.Count.EqualTo(1));
		});
	}

	[Test]
	public void CodeThatDoesNotCompile_DoesNotThrow()
	{
		// Arrange
		var compilation = Compile([Source(Attribute("partial class Page : ContentPage { public Page(string) { Content = new Label(.Text(missing); Build( } void Build() => Build(); }"))], debugOptions);

		// Act
		var (_, result) = Run(compilation, debugOptions);

		// Assert
		Assert.That(result.Results.Select(static generator => generator.Exception), Has.All.Null);
	}

	[Test]
	[SetCulture("tr-TR")]
	public void GeneratedCode_IsTheSameUnderTurkish()
	{
		// Arrange
		const string page = "partial class InfoPage : ContentPage { readonly Label info = new(); readonly double width = 1.5; public InfoPage(int index) { this.index = index; Content = new Grid { info }; Content.WidthRequest = width * index; } readonly int index; protected override void OnAppearing() => info.Text = \"i\"; }";
		var source = Source(Attribute(page));

		// Act
		var (errors, turkish) = Generate([source]);
		CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
		var (_, invariant) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(turkish, Has.Count.EqualTo(1));
			Assert.That(turkish, Is.EqualTo(invariant));
		});
	}

	[Test]
	public void UsingsInsideNamespacesAndTypesNamedLikeSystemOrMarkup_CompileInTheCopy()
	{
		// Arrange
		var source =
			"""
			namespace Demo.Names
			{
				using Text = global::System.Text.StringBuilder;
				class System; class CommunityToolkit; class __IRebuildOnHotReload; class RebuildOnHotReloadAttribute;
				[global::CommunityToolkit.Maui.Markup.RebuildOnHotReload]
				partial class Page : global::Microsoft.Maui.Controls.ContentPage
				{
					public Page() => Content = new global::Microsoft.Maui.Controls.Label { AutomationId = new Text("a").ToString() };
				}
			}
			""";

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Single().Text, Does.Contain("using Text = global::System.Text.StringBuilder;"));
		});
	}

	[TestCaseSource(nameof(EditsThatBringAProblem))]
	public void EditThatBringsAProblem_KeepsTheGeneratedMembers(string declarations, string oldCode, string newCode)
	{
		// Arrange
		var before = Source(declarations);
		var after = before.Replace(oldCode, newCode, StringComparison.Ordinal);

		// Act
		var (errorsBefore, filesBefore) = Generate([before]);
		var (errorsAfter, filesAfter) = Generate([after]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(after, Is.Not.EqualTo(before));
			Assert.That(errorsBefore, Is.Empty);
			Assert.That(errorsAfter, Is.Empty);
			Assert.That(GetMembers(filesBefore), Has.Some.Contains("__RebuildContent(bool"));
			Assert.That(GetMembers(filesAfter), Is.EquivalentTo(GetMembers(filesBefore)));
		});
	}

	// A page that opens after an edit could still get the text from before the edit, because the compiler had copied it into the constructor
	[Test]
	public void StartValues_AreNotInlined()
	{
		// Act
		var (_, files) = Generate([Source(Attribute("partial class Page : ContentPage { public Page() => Content = new Label(); }"))]);

		// Assert
		Assert.That(files.Single().Text.ReplaceLineEndings("\n"), Does.Contain("MethodImplOptions.NoInlining)]\nstatic string __GetStartValues()"));
	}

	[Test]
	public void FailureInTheValuesOfOtherCode_OnlyLeavesThemOut()
	{
		// Arrange
		var copy = new RebuildCopy([], null, NeedsOnAppearing: false, RunsOnSizeAllocated: false) { FindValuesOfOtherCode = static () => throw new InvalidOperationException() };

		// Act
		var values = RebuildOnHotReloadGenerator.FindValuesOfOtherCode(copy);

		// Assert
		Assert.That(values, Is.Empty);
	}

	[TestCase("partial class Page : ContentPage { readonly Label _label = new(); public Page() => Content = _label; }")]
	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { protected Label _label = new(); public BasePage() => Content = _label; }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Padding = 1; }")]
	public void EditThatBringsTheFirstValueOfOtherCode_KeepsTheGeneratedMembers(string declarations)
	{
		// Arrange
		var before = Source(declarations.StartsWith('[') ? declarations : Attribute(declarations));
		var after = before.Replace("Content = _label;", "Content = _label; void Show() => _label.Text = \"a\";", StringComparison.Ordinal);

		// Act
		var (errorsBefore, filesBefore) = Generate([before]);
		var (errorsAfter, filesAfter) = Generate([after]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errorsBefore, Is.Empty);
			Assert.That(errorsAfter, Is.Empty);
			Assert.That(filesBefore.Select(static file => file.Text), Has.None.Contains("values.KeepValue("));
			Assert.That(filesAfter.Select(static file => file.Text), Has.Some.Contains("values.KeepValue("));
			Assert.That(GetMembers(filesAfter), Is.EquivalentTo(GetMembers(filesBefore)));
		});
	}

	[Test]
	public void ClassWithAProblem_GetsAFileWithoutTheUsingsOfItsFile()
	{
		// Arrange
		var source = "using Missing.Namespace;\n" + Source(Attribute("partial class Page : ContentPage { }"));

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors.Select(static error => error.Location.SourceTree?.FilePath), Is.All.EqualTo("App0.cs"));
			Assert.That(files.Single().Text, Does.Not.Contain("using "));
		});
	}

	// The developer gets the error of the base class, and the generated file must not add one of its own
	[Test]
	public void PageWhoseBaseClassDoesNotResolve_GetsNoOtherErrorFromTheGeneratedFile()
	{
		// Arrange
		var source = Source(Attribute("partial class Page : MissingPage { public Page() => Content = new Label(); }"));

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(files.Single().Text, Does.Contain("previousUI.KeepViewsAndCollections(this, typeof(global::Demo.Page));"));
			Assert.That(errors.Select(static error => error.Id).Distinct(), Is.EquivalentTo(new[] { "CS0246", "CS0103" }));
		});
	}

	[Test]
	public void PartialDerivedPageWithoutContent_CallsTheRebuildOfItsBasePage()
	{
		// Arrange
		var source = Source("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Title = \"a\"; }");

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Single(static file => file.HintName.Contains(".Page_", StringComparison.Ordinal)).Text, Does.Contain("base.__RebuildContent(shouldRunOnDisappearing, shouldRunOnAppearing);"));
		});
	}

	// The base page has no __RebuildContent, so a call of it wouldn't compile
	[Test]
	public void PartialDerivedPageOfABasePageThatIsNotPartial_GetsNoGeneratedCode()
	{
		// Arrange
		var source = Source("[RebuildOnHotReload] class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Title = \"a\"; }");

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files, Is.Empty);
		});
	}

	[Test]
	public void AttributeOnAStaticClass_GetsNoGeneratedCode()
	{
		// Arrange
		var source = Source(Attribute("static partial class Page { }"));

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files, Is.Empty);
		});
	}

	// Each class is a Page, so that one test can name the class that gets the rebuild
	static IEnumerable<TestCaseData> RebuiltShapes()
	{
		yield return Shape("ParameterKeptInAField", "partial class Page : ContentPage { readonly string title; readonly Label label; public Page(string title) { this.title = title; Content = new Label().Text(this.title).Assign(out label); } }", "Content = new Label().Text(this.title).Assign(out label);");
		yield return Shape("ParameterKeptInAFieldWithAnotherName", "partial class Page : ContentPage { readonly string _vm; public Page(string vm) { _vm = vm; Content = new Label().Text(vm + vm.Length + nameof(vm)); } }", "Content = new Label().Text(this._vm + this._vm.Length + \"vm\");");
		yield return Shape("NamedArgumentWithTheNameOfTheParameter", "partial class Page : ContentPage { readonly string _text; public Page(string text) { _text = text; Content = Create(text: text); } static Label Create(string text) => new() { Text = text }; }", "Content = Create(text: this._text);");
		yield return Shape("ParameterKeptInAGetOnlyProperty", "partial class Page : ContentPage { string Title { get; } public Page(string title) { Title = title; Content = new Label().Text(title); } }", "Content = new Label().Text(this.Title);");
		yield return Shape("LambdaParametersNamedLikeTheParameter", "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; Content = new Label().Text(title).Invoke(title => title.Text += \"a\"); } }", "Content = new Label().Text(this.title).Invoke(title => title.Text += \"a\");");
		yield return Shape("MembersNamedValueAndField", "partial class Page : ContentPage { readonly string value = \"a\", @field = \"b\"; public Page() { Content = new Label().Text($\"{value}{@field}\"); } }", "Content = new Label().Text($\"{this.value}{@field}\");");
		yield return Shape("StaticMemberNamedValueInAnInterpolation", "partial class Page : ContentPage { static readonly string value = \"a\"; public Page() { Content = new Label().Text($\"{value}\"); } }", "$\"{(global::Demo.Page.value)}\"");
		yield return Shape("LocalNamedValue", "partial class Page : ContentPage { public Page() { var value = \"a\"; Content = new Label().Text(value + nameof(value)); } }", "var __value = \"a\";\nContent = new Label().Text(__value + \"value\");");
		yield return Shape("OutVariableNamedValue", "partial class Page : ContentPage { public Page() { Content = new VerticalStackLayout().Children(new Label().Assign(out Label value), new Label().Text(value.Text)); } }", "Assign(out Label __value)");
		yield return Shape("LocalNamedValueInAnAnonymousObject", "partial class Page : ContentPage { public Page() { var value = \"a\"; var data = new { value }; Content = new Label().Text(data.value); } }", "new { value = __value }");
		yield return Shape("LocalNamedValueInATuple", "partial class Page : ContentPage { public Page() { var value = \"a\"; var data = (value, 1); Content = new Label().Text(data.value); } }", "(value: __value, 1)");
		yield return Shape("QueryVariableNamedValue", "partial class Page : ContentPage { public Page() { Content = new Label().Text(string.Concat(from value in new[] { \"a\" } select new { value }.value)); } }", "new { value = __value }");
		yield return Shape("LocalNamedValueInADeconstruction", "partial class Page : ContentPage { public Page() { string value, other; (value, other) = (\"a\", \"b\"); Content = new Label().Text(value + other); } }", "(__value, other) = (\"a\", \"b\");");
		yield return Shape("LocalNamedValueTwiceInATuple", "partial class Page : ContentPage { public Page() { var value = \"a\"; var data = (value, value); Content = new Label().Text(data.Item1); } }", "var data = (__value, __value);");
		yield return Shape("ParameterTwiceInATuple", "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; var data = (title, title); Content = new Label().Text(data.Item1); } }", "var data = (this.title, this.title);");
		yield return Shape("AliasAndStaticUsing", "partial class Page : ContentPage { public Page() { Content = new Aliased().Text(GetText()); } }", "using static Demo.Helpers;");
		yield return Shape("DirectivesAndComments", "partial class Page : ContentPage\n{\n\tpublic Page()\n\t{\n\t\tContent = new Label() // a comment; with a semicolon\n#if DEBUG\n\t\t\t.Text(\"debug\")\n#else\n\t\t\t.Text(\"release\")\n#endif\n\t\t\t;\n\t}\n}", ".Text(\"debug\")");
		yield return Shape("GenericPage", "partial class Page<T> : ContentPage where T : struct { readonly T item; public Page(T item) { this.item = item; Content = new Label().Text($\"{this.item}\"); } }", "typeof(global::Demo.Page<T>).GetProperty(\"__HotReloadContent\"");
		yield return Shape("NestedPage", "partial class Outer { public partial record class Middle { [RebuildOnHotReload] public partial class Page : ContentPage { public Page() => Content = new Label(); } } }", "partial record class Middle");
		yield return Shape("ConstructorsThatChain", "partial class Page : ContentPage { public Page() : this(1) { } public Page(int count) => Content = new Label(); }", "Content = new Label();");
		yield return Shape("SameStatementInTwoConstructors", "partial class Page : ContentPage { readonly string title; public Page(int count) { title = \"a\"; Content = new Label().Text(title); } public Page(string name) { title = name; Content = new Label().Text(title); /* again */ } }", "Content = new Label().Text(title);");
		yield return Shape("SameMethodCallInTwoConstructors", "partial class Page : ContentPage { public Page(int count) { Build(); } public Page(string name) => Build(); void Build() => Content = new Label(); }", "Build();");
		yield return Shape("LocalDeclaredBeforeTheStatement", "partial class Page : ContentPage { public Page() { var text = \"a\"; var label = new Label().Text(text); Content = label; } }", "var text = \"a\";\nvar label = new Label().Text(text);\nContent = label;");
		yield return Shape("LocalWithoutInitializer", "partial class Page : ContentPage { public Page() { Label label; Content = new Label().Assign(out label); } }", "Label label;\nContent = new Label().Assign(out label);");
		yield return Shape("LocalFunctionThatTheStatementUses", "partial class Page : ContentPage { public Page() { Content = Create(); static Label Create() => new(); } }", "Content = Create();\nstatic Label Create() => new();");
		yield return Shape("IfThatOnlySetsContent", "partial class Page : ContentPage { readonly bool isBig = true; public Page() { if (isBig) { Content = new Label(); } else { Content = new Button(); } } }", "if (isBig) { Content = new Label(); } else { Content = new Button(); }");
		yield return Shape("SwitchThatOnlySetsContent", "partial class Page : ContentPage { readonly int size; public Page() { switch (size) { case 1: Content = new Label(); break; default: { Content = new Button(); break; } } } }", "switch (size)");
		yield return Shape("IfThatCallsMethods", "partial class Page : ContentPage { public Page() { if (Width > 0) Build(); else this.Build(); } void Build() => Content = new Label(); }", "if (Width > 0) Build(); else this.Build();");
		yield return Shape("ContentInALoop", "partial class Page : ContentPage { public Page() { foreach (var i in new[] { 1 }) { Content = new Label(); } } }", "foreach (var i in new[] { 1 }) { Content = new Label(); }");
		yield return Shape("ContentInATry", "partial class Page : ContentPage { public Page() { try { Content = new Label(); } catch (Exception) { } } }", "try { Content = new Label(); } catch (Exception) { }");
		yield return Shape("IfThatAlsoSetsThePagesTitle", "partial class Page : ContentPage { public Page() { if (Width > 0) { Content = new Label(); Title = \"a\"; } } }", "if (Width > 0) { Content = new Label(); Title = \"a\"; }");
		yield return Shape("MethodCallInALoop", "partial class Page : ContentPage { public Page() { while (Content is null) { Build(); } } void Build() => Content = new Label(); }", "while (Content is null) { Build(); }");
		yield return Shape("ContentAssignedWithThis", "partial class Page : ContentPage { public Page() => this.Content = new Label(); }", "this.Content = new Label();");
		yield return Shape("GenericLocalFunction", "partial class Page : ContentPage { public Page() { Content = new VerticalStackLayout().Children(Card(new Label()), Card<View>(new Button())); static T Card<T>(T view) where T : View => view; } }", "static T Card<T>(T view)");
		yield return Shape("NamedArgumentOfAnotherConstructor", "partial class Page : ContentPage { public Page() => Content = new Card(title: \"a\"); }\nclass Card : ContentView { public Card(string title) => Content = new Label { Text = title }; }", "Content = new Card(title: \"a\");");
		yield return Shape("ExplicitlyImplementedPropertyThatKeepsAParameter", "interface IModelPage { string Model { get; } }\n[RebuildOnHotReload] partial class Page(string model) : ContentPage, IModelPage { string IModelPage.Model { get; } = model; readonly Label title = new() { Text = model }; void Build() => Content = title; }", "this.title = new() { Text = model };");
		yield return Shape("ContentFromAMethod", "partial class Page : ContentPage { public Page() { Content = Build(); } static Label Build() => new(); }", "Content = Build();");
		yield return Shape("MethodThatSetsContentInALoop", "partial class Page : ContentPage { public Page() { Build(); } void Build() { for (var i = 0; i < 1; i++) { if (i is 0) { Content = new Label(); } } } }", "Build();");
		yield return Shape("MethodThatCallsAMethodThatSetsContent", "partial class Page : ContentPage { public Page() { Build(); } void Build() => Create(); void Create() => Content = new Label(); }", "Build();");
		yield return Shape("BaseAndDerivedPageSetContent", "[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Content = new Button(); }", "Content = new Button();");
		yield return Shape("BaseConstructorCallsAnAbstractMethod", "abstract class BasePage : ContentPage { protected BasePage() { Build(); } protected abstract void Build(); }\n[RebuildOnHotReload] partial class Page : BasePage { protected override void Build() => Content = new Label(); }", "Build();");
		yield return Shape("ScrollViewSubclass", "partial class Page : ScrollView { public Page() => Content = new Label(); }", "Content = new Label();");
		yield return Shape("SetBindingInAMethod", "partial class Page : ContentPage { public Page() { Content = Build(); } static Label Build() => new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text)); }", "Content = Build();");
		yield return Shape("MarkupBind", "partial class Page : ContentPage { public Page() => Content = new Label().Bind(Label.TextProperty, static (string text) => text); }", "Content = new Label().Bind(");

		yield return Shape("PropertySetBehindANullConditionalInTheConstructor", "partial class Page : ContentPage { Label? label; public Page() { label = new(); label?.FontSize = 30; Content = label; } }", "label?.FontSize = 30;");
		yield return Shape("HandlerAddedBehindANullConditionalInTheConstructor", "partial class Page : ContentPage { Button? button; public Page() { button = new(); button?.Clicked += (_, _) => Title = \"a\"; Content = button; } }", "button?.Clicked += ");
		yield return Shape("LambdaParametersNamedValueAndField", "partial class Page : ContentPage { public Page() => Content = new Label().Invoke(value => value.Text = \"a\").Invoke(field => field.Text += \"b\"); }", ".Invoke(@field => @field.Text += \"b\")");
		yield return Shape("LocalDeclaredInsideTheStatement", "partial class Page : ContentPage { public Page() => Content = new VerticalStackLayout().Children(new Label().Assign(out Label first), new Label().Text(first.Text)); }", "Assign(out Label first)");
		yield return Shape("LambdasThatUseAFieldAndLinq", "partial class Page : ContentPage { int clicks; public Page() => Content = new VerticalStackLayout().Children([.. Enumerable.Range(0, 3).Select(index => new Button().Text($\"{index}\").OnClicked(() => clicks++))]); }", "OnClicked(() => clicks++)");
		// _("Save") is a common name for a method that translates texts
		yield return Shape("MethodNamedUnderscore", "partial class Page : ContentPage { public Page() => Content = new Label().Text(_(\"a\")); static string _(string text) => text; }", "Content = new Label().Text(_(\"a\"));");
		// C# assigns a get-only property in a constructor only
		yield return Shape("GetOnlyProperty", "partial class Page : ContentPage { Label Header { get; } public Page() => Content = Header = new Label(); }", $"Content = {GetOnlyProperty("Header")} = new Label();");
		yield return Shape("GetOnlyPropertyWithThis", "partial class Page : ContentPage { Label Header { get; } public Page() { this.Header = new(); Content = Header; } }", $"{GetOnlyProperty("Header")} = new();\nContent = Header;");
		yield return Shape("GetOnlyPropertyWithAnInitializer", "partial class Page : ContentPage { Label Header { get; } = new(); public Page() => Content = this.Header; }", $"{GetOnlyProperty("Header")} = new();");
		yield return Shape("GetOnlyPropertyWithTheFieldKeyword", "partial class Page : ContentPage { Label Header => field; public Page() => Content = Header = new Label(); }", $"Content = {GetOnlyProperty("Header")} = new Label();");
		yield return Shape("GetOnlyPropertyThatOverridesAnother", "abstract class BasePage : ContentPage { protected abstract IReadOnlyList<View> Buttons { get; } }\n[RebuildOnHotReload] partial class Page : BasePage { protected override IReadOnlyList<View> Buttons { get; } public Page() { var button = new Button(); Content = button; Buttons = [button]; } }", $"{GetOnlyProperty("Buttons", "global::System.Collections.Generic.IReadOnlyList<global::Microsoft.Maui.Controls.View>")} = [button];");
		yield return Shape("GetOnlyPropertyOfAGenericPage", "partial class Page<T> : ContentPage { Label Header { get; } public Page() => Content = Header = new Label(); }", $"Content = {GetOnlyProperty("Header", type: "global::Demo.Page<T>")} = new Label();");
		yield return Shape("GetOnlyPropertyInAnArray", "partial class Page : ContentPage { Label Header { get; } public Page() => Content = new VerticalStackLayout().Children(new View[] { Header = new Label(), new Label().Text(Header.Text) }); }", $"new View[] {{ {GetOnlyProperty("Header")} = new Label(), new Label().Text(Header.Text) }}");
		yield return Shape("GetOnlyPropertyInTheContent", "partial class Page : ContentPage { Label Header { get; } public Page() => Content = new VerticalStackLayout { Children = { (Header = new Label()) } }; }", $"({GetOnlyProperty("Header")} = new Label())");
		yield return Shape("GetOnlyPropertyWithAnArrayInitializer", "partial class Page : ContentPage { View[] Views { get; } = { new Label() }; public Page() => Content = Views[0]; }", $"{GetOnlyProperty("Views", "global::Microsoft.Maui.Controls.View[]")} = new View[] {{ new Label() }};");
		yield return Shape("GetOnlyPropertyAssignedOnce", "partial class Page : ContentPage { Label? Header { get; } public Page() { Header ??= new Label(); Content = Header; } }", $"{GetOnlyProperty("Header")} ??= new Label();");
		yield return Shape("GetOnlyPropertiesInADeconstruction", "partial class Page : ContentPage { Label Header { get; } Label Footer { get; } public Page() { (Header, this.Footer) = (new Label(), new Label()); Content = new VerticalStackLayout().Children(Header, Footer); } }", $"({GetOnlyProperty("Header")}, {GetOnlyProperty("Footer")}) = (new Label(), new Label());");
		yield return Shape("GetOnlyPropertyWithAHandler", "partial class Page : ContentPage { int count; Action Refresh { get; } public Page() { var label = new Label(); Refresh = () => { count++; label.Text = \"a\"; }; Content = label; } }", $"{GetOnlyProperty("Refresh", "global::System.Action")} = () => {{ count++; label.Text = \"a\"; }};");
		yield return Shape("PropertyThatReturnsAReference", "partial class Page : ContentPage { int size; ref int Size => ref size; public Page() { Content = new Label { FontSize = Size = 20 }; } }", "FontSize = Size = 20");
		yield return Shape("BorderSubclass", "partial class Page : Border { public Page() => Content = new Label(); }", "Content = new Label();");

		static TestCaseData Shape(string name, string declarations, string expected) =>
			new TestCaseData(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations), expected).SetArgDisplayNames(name);

		static string GetOnlyProperty(string name, string typeOfProperty = "global::Microsoft.Maui.Controls.Label", string type = "global::Demo.Page") =>
			$"new global::CommunityToolkit.Maui.Markup.__GetOnlyProperty<{typeOfProperty}>(this, typeof({type}), \"{name}\").Value";
	}

	static IEnumerable<TestCaseData> PagesWithWhatTheyPutBack()
	{
		const string contentOfPage = "KeepContent(this, global::Microsoft.Maui.Controls.ContentPage.ContentProperty)";

		yield return PutsBack("Page", "partial class Page : ContentPage { public Page() => Content = new Label(); }", KeepViews("this", "Page"), contentOfPage);
		yield return PutsBack("Border", "partial class Page : Border { public Page() => Content = new Label(); }", KeepViews("this", "Page"), "KeepContent(this, global::Microsoft.Maui.Controls.Border.ContentProperty)");
		yield return PutsBack("FieldOfABaseClass", "abstract class BasePage : ContentPage { protected Label? title; }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() { title = new Label(); Content = title; } }", KeepViews("this", "Page"), KeepViews("this", "BasePage"), contentOfPage);
		yield return PutsBack("ViewsOfAViewModel", "class Model { public Label? Title { get; set; } public Label? Text { get; set; } }\n[RebuildOnHotReload] partial class Page : ContentPage { readonly Model _model; public Page(Model model) { _model = model; _model.Title = new Label(); _model.Text = new Label(); Content = new VerticalStackLayout().Children(_model.Title, _model.Text); } }", KeepViews("this", "Page"), KeepViews("this._model", "Model"), contentOfPage);
		yield return PutsBack("ToolbarItems", "partial class Page : ContentPage { public Page() => Build(); void Build() { ToolbarItems.Add(new ToolbarItem()); Content = new Label(); } }", KeepViews("this", "Page"), "KeepItems(this.ToolbarItems)", contentOfPage);
		yield return PutsBack("Resources", "partial class Page : ContentPage { public Page() => Build(); void Build() { Resources.Add(\"Spacing\", 10d); Resources.Add(new Style(typeof(Label))); Content = new Label(); } }", KeepViews("this", "Page"), "KeepResource(this.Resources, \"Spacing\")", "KeepResource(this.Resources, typeof(global::Microsoft.Maui.Controls.Label).FullName)", contentOfPage);
		// The base page has finished its Content
		yield return PutsBack("DerivedPage", "[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Content.Scale = 2; }", KeepViews("this", "Page"));
		// The setter of the app can do more than .NET MAUI's
		yield return PutsBack("ContentPropertyOfTheApp", "abstract class BasePage : ContentPage { protected new View Content { set => base.Content = new Grid().Children(value); } }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Content = new Label(); }", KeepViews("this", "Page"), KeepViews("this", "BasePage"), contentOfPage);

		static TestCaseData PutsBack(string name, string declarations, params string[] expected) =>
			new TestCaseData(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations), expected).SetArgDisplayNames(name);

		static string KeepViews(string owner, string type) => $"{(owner is "this" ? "KeepViewsAndCollections" : "KeepViews")}({owner}, typeof(global::Demo.{type}))";
	}

	static IEnumerable<TestCaseData> FailingShapes()
	{
		yield return Failure("NotPartial", RebuildFailureReason.NotPartial, "class Page : ContentPage { public Page() => Content = new Label(); }");
		yield return Failure("ContainingClassNotPartial", RebuildFailureReason.NotPartial, "class Outer { [RebuildOnHotReload] public partial class Page : ContentPage { public Page() => Content = new Label(); } }");
		yield return Failure("FileLocal", RebuildFailureReason.FileLocalClass, "file partial class Page : ContentPage { public Page() => Content = new Label(); }");
		// value is the name of what a setter gets, so the copy can't use a parameter of that name
		yield return Failure("PrimaryConstructorParameterNamedValue", RebuildFailureReason.KeepInField, "partial class Page(string value) : ContentView { readonly Label label = new() { Text = value }; void Build() => Content = label; protected override void OnParentSet() { base.OnParentSet(); Build(); } }");
		yield return Failure("ParameterWithoutAMember", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string title) => Content = new Label().Text(title); }");
		yield return Failure("MemberAssignedTwice", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; this.title = \"a\"; Content = new Label().Text(title); } }");
		yield return Failure("MemberAssignedByAChainingConstructor", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; Content = new Label().Text(title); } public Page() : this(\"a\") { title = \"b\"; } }");
		yield return Failure("ParameterChangedAfterTheMember", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; title += \"a\"; Content = new Label().Text(title); } }");
		yield return Failure("MemberOfAnotherType", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { readonly object title; public Page(string title) { this.title = title; Content = new Label().Text(title); } }");
		yield return Failure("SetBinding", RebuildFailureReason.SetBindingWithLambda, "partial class Page : ContentPage { public Page() => Content = new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text)); }");
		yield return Failure("BindingCreate", RebuildFailureReason.SetBindingWithLambda, "partial class Page : ContentPage { public Page() => Content = new Label().Invoke(static label => label.SetBinding(Label.TextProperty, Binding.Create(static (string text) => text))); }");
		yield return Failure("FileLocalTypeUsed", RebuildFailureReason.FileLocalTypeUsed, "partial class Page : ContentPage { public Page() => Content = new Label { FontSize = Sizes.Title }; }\nfile static class Sizes { public const double Title = 20; }");
		yield return Failure("TwoConstructors", RebuildFailureReason.DifferentContent, "partial class Page : ContentPage { public Page(int count) => Content = new Label(); public Page(string name) => Content = new Button(); }");
		yield return Failure("NoContent", RebuildFailureReason.NoContent, "partial class Page : ContentPage { }");

		// The copy that never runs has to compile too
		yield return Failure("LocalFunctionThatUsesAParameter", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string title) { Content = Create(); Label Create() => new Label().Text(title); } }");
		yield return Failure("ExceptionInACatch", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string title) { try { Content = new Label().Text(title); } catch (Exception exception) { Content = new Label().Text(exception.Message); } } }");
		yield return Failure("GetOnlyCommandThatChangesALocalView", RebuildFailureReason.ViewInHandler, "partial class Page : ContentPage { int count; Command Refresh { get; } public Page() { var label = new Label(); Refresh = new Command(() => { count++; label.Text = \"a\"; }); Content = label; } }");
		yield return Failure("TwoTemplatesWithALocalOfTheSameName", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string title) => Content = new VerticalStackLayout().Children(new CollectionView { ItemTemplate = new DataTemplate(() => { var label = new Label(); return label; }) }, new CollectionView { ItemTemplate = new DataTemplate(() => { var label = new Label().Text(title); return label; }) }); }");
		yield return Failure("ListOfAnonymousObjects", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string[] names) { var rows = names.Select(name => new { name }).ToList(); Title = $\"{rows.Count}\"; Content = new CollectionView { ItemsSource = rows }; } }");
		yield return Failure("AnonymousObjectsInAHandler", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string[] names) => Content = new Button().OnClicked(() => { var rows = names.Select(name => new { name }).ToList(); rows.Clear(); }); }");
		yield return Failure("FileLocalTypeInTheUi", RebuildFailureReason.KeepInField, "partial class Page : ContentPage { public Page(string title) => Content = new Label { Text = title, FontSize = Sizes.Title }; }\nfile static class Sizes { public const double Title = 20; }");
		yield return Failure("AbstractWithoutContent", RebuildFailureReason.NoContent, "abstract partial class Page : ContentPage { protected Page() { Build(); } protected abstract void Build(); }");
		yield return Failure("WithoutAContentProperty", RebuildFailureReason.NoContent, "partial class Page : Grid { public Page() => Children.Add(new Label()); }");
		yield return Failure("ContentOfAnotherObject", RebuildFailureReason.NoContent, "partial class Page : ContentPage { public Page() { var view = new ContentView(); view.Content = new ContentView { Content = new Label() }; } }");
		yield return Failure("ContentOnlyInALambda", RebuildFailureReason.NoContent, "partial class Page : ContentPage { public Page() => Loaded += (_, _) => Content = new Label(); }");
		yield return Failure("BasePageWithoutTheAttribute", RebuildFailureReason.BaseClassWithoutAttribute, "class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { }");

		static TestCaseData Failure(string name, RebuildFailureReason reason, string declarations) =>
			new TestCaseData(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations), reason).SetArgDisplayNames(name);
	}

	// The edit that a developer makes while the app runs brings a problem. .NET Hot Reload refuses an edit that removes one of these members, and then every later edit in the app
	static IEnumerable<TestCaseData> EditsThatBringAProblem()
	{
		foreach (var modifier in new[] { "", "sealed " })
		{
			yield return Edit("ConstructorParameterInTheUi", modifier + "partial class Page : ContentPage { public Page(string title) => Content = new Label(); }", "Content = new Label()", "Content = new Label().Text(title)");
			yield return Edit("OtherWorkInTheMethodThatReturnsTheUi", modifier + "partial class Page : ContentPage { public Page() => Content = Create(); View Create() { return new Label(); } }", "return new Label();", "ToolbarItems.Add(new ToolbarItem()); return new Label();");
			yield return Edit("SetBindingWithALambda", modifier + "partial class Page : ContentPage { public Page() { Content = new Label(); } }", "new Label();", "new Label(); Content.SetBinding(Label.TextProperty, static (string text) => text);");
			yield return Edit("ContentCommentedOut", modifier + "partial class Page : ContentPage { public Page() { Content = new Label(); } }", "Content = new Label();", "/* Content = new Label(); */");
		}

		yield return Edit("ProblemInTheBasePage", "[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage(string title) => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() : base(\"a\") => Padding = 1; }", "Content = new Label()", "Content = new Label().Text(title)");
		yield return Edit("ProblemInTheBasePageOfAPageWithItsOwnContent", "[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage(string title) => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() : base(\"a\") => Content = new Button(); }", "Content = new Label()", "Content = new Label().Text(title)");

		static TestCaseData Edit(string name, string declarations, string oldCode, string newCode) =>
			new TestCaseData(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations), oldCode, newCode).SetArgDisplayNames(name, declarations.StartsWith("sealed", StringComparison.Ordinal) ? "Sealed" : "NotSealed");
	}

	// Every member of every generated file, with its type and the interfaces of the type
	static List<string> GetMembers(List<(string HintName, string Text)> files) =>
	[
		.. files.SelectMany(file => CSharpSyntaxTree.ParseText(file.Text, debugOptions).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
			.SelectMany(static type => type.Members.Where(static member => member is not BaseTypeDeclarationSyntax).Select(member => $"{type.Identifier.Text} {type.BaseList}: {GetSignature(member)}"))
	];

	static string GetSignature(MemberDeclarationSyntax member) => member switch
	{
		MethodDeclarationSyntax method => $"{method.Modifiers} {method.ReturnType} {method.Identifier.Text}{method.ParameterList}",
		PropertyDeclarationSyntax property => $"{property.Modifiers} {property.Type} {property.Identifier.Text}",
		_ => member.ToString()
	};

	static string Attribute(string declarations) => $"[RebuildOnHotReload] {declarations}";

	static string Source(string declarations) => $"{usings}namespace Demo;\nstatic class Helpers {{ public static string GetText() => \"a\"; }}\n{declarations}\n";

	static CSharpCompilation Compile(string[] sources, CSharpParseOptions parseOptions, string assemblyName = "App", MetadataReference? references = null)
	{
		// The usings of the helper class are in the first file only
		var trees = sources.Select((source, index) => GeneratorTestHost.Parse(source, $"App{index}.cs", parseOptions));

		return GeneratorTestHost.CreateCompilation(assemblyName, trees, references is null ? null : [references]);
	}

	static (Compilation Output, GeneratorDriverRunResult Result) Run(CSharpCompilation compilation, CSharpParseOptions parseOptions) => GeneratorTestHost.Run(compilation, parseOptions);

	static (ImmutableArray<Diagnostic> Problems, List<(string HintName, string Text)> Files) Generate(string[] sources, CSharpParseOptions? parseOptions = null)
	{
		var (output, result) = Run(Compile(sources, parseOptions ?? debugOptions), parseOptions ?? debugOptions);
		var generator = result.Results.Single(static generator => generator.Generator.GetGeneratorType() == typeof(RebuildOnHotReloadGenerator));
		Assert.That(generator.Exception, Is.Null);

		// A developer can't fix a warning in generated code
		var problems = output.GetDiagnostics().Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error
			|| (diagnostic is { Severity: DiagnosticSeverity.Warning, IsSuppressed: false, Location.SourceTree: SyntaxTree tree } && generator.GeneratedSources.Any(source => source.SyntaxTree == tree)));

		return ([.. problems],
			[.. generator.GeneratedSources.Select(static source => (source.HintName, source.SourceText.ToString()))]);
	}

	static RebuildResult Analyze(Compilation compilation, string className)
	{
		var type = compilation.GetSymbolsWithName(className, SymbolFilter.Type).OfType<INamedTypeSymbol>().First();

		return RebuildAnalysis.Analyze(type, compilation, CancellationToken.None);
	}
}