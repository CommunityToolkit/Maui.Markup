using System.Reflection;
using System.Runtime.Loader;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Analyzes a binding with converters, applies each offered fix, and runs the result to see whether an edit reaches the view model.</summary>
[TestFixture]
public class TypedBindingWriteBackConvertBackTests
{
	const string useBindTwoWay = TypedBindingWriteBackCodeFixProvider.UseBindTwoWayEquivalenceKey;
	const string useOneWay = TypedBindingWriteBackCodeFixProvider.UseOneWayEquivalenceKey;
	const string useBindToOnlyRead = TypedBindingWriteBackCodeFixProvider.UseBindToOnlyReadEquivalenceKey;

	const string slider = "new Slider { Maximum = 100, BindingContext = model }";
	const string sliderLevel = ".Bind(Slider.ValueProperty, static (Model m) => m.Level, convert: static l => l * 10, convertBack: static v => v / 10)";
	const string entryCents = "new Entry { BindingContext = model }";
	const string decimalCents = "static (Model m) => m.Cents, convert: static c => c / 100m, convertBack: static e => (int)(e * 100)";

	[Test]
	public async Task Bind_SliderWhoseConvertBackTakesAnInt_OffersOnlyFixesThatKeepTheirPromise()
	{
		// Arrange
		var code = CreateSource(slider, sliderLevel, "control.Value = 50;", "model.Level == 5");

		// Act
		var (messages, edits) = await ApplyEachFix(code);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(messages, Is.EqualTo(new[] { "MCTM010: Slider.Value is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Level'. Use BindTwoWay, pass a setter and give convert and convertBack the type double, or only read with mode: BindingMode.OneWay." }));
			Assert.That(edits, Is.EquivalentTo(new Dictionary<string, bool> { [string.Empty] = false, [useBindTwoWay] = true, [useOneWay] = false }));
		});
	}

	[Test]
	public async Task Bind_EntryWhoseConvertBackTakesADecimal_OffersNoWriteBackFix()
	{
		// Arrange
		var code = CreateSource(entryCents, $".Bind(Entry.TextProperty, {decimalCents})", "control.Text = \"2\";", "model.Cents == 200");

		// Act
		var (messages, edits) = await ApplyEachFix(code);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(messages, Is.EqualTo(new[] { "MCTM010: Entry.Text is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Cents'. Pass a setter and give convert and convertBack the type string, or only read with mode: BindingMode.OneWay." }));
			Assert.That(edits, Is.EquivalentTo(new Dictionary<string, bool> { [string.Empty] = false, [useOneWay] = false }));
		});
	}

	[Test]
	public async Task BindTwoWay_EntryWhoseConvertBackTakesADecimal_ReportsMCTM012()
	{
		// Arrange
		var code = CreateSource(entryCents, $".BindTwoWay(Entry.TextProperty, {decimalCents})", "control.Text = \"2\";", "model.Cents == 200");

		// Act
		var (messages, edits) = await ApplyEachFix(code);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(messages, Is.EqualTo(new[] { "MCTM012: BindTwoWay can't write to 'Cents': convertBack takes decimal, but Entry.Text gives back string. Give convert and convertBack the type string." }));
			Assert.That(edits, Is.EquivalentTo(new Dictionary<string, bool> { [string.Empty] = false, [useBindToOnlyRead] = false }));
		});
	}

	[Test]
	public async Task Bind_SetterWithAConvertBackThatTakesADecimal_ReportsMCTM010()
	{
		// Arrange
		var code = CreateSource(entryCents, $".Bind(Entry.TextProperty, {decimalCents}, setter: static (m, v) => m.Cents = v)", "control.Text = \"2\";", "model.Cents == 200");

		// Act
		var (messages, edits) = await ApplyEachFix(code);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(messages, Is.EqualTo(new[] { "MCTM010: This Bind has a setter, but convertBack takes decimal, while Entry.Text gives back string, so a change in the control never reaches 'Cents'. Give convert and convertBack the type string, or only read with mode: BindingMode.OneWay." }));
			Assert.That(edits, Is.EquivalentTo(new Dictionary<string, bool> { [string.Empty] = false, [useOneWay] = false }));
		});
	}

	[TestCase("new Entry { BindingContext = model }", ".Bind(Entry.TextProperty, static (Model m) => m.Cents, convert: static c => $\"{c}\", convertBack: static e => int.Parse(e!), setter: static (m, v) => m.Cents = v)", "control.Text = \"2\";", "model.Cents == 2")]
	[TestCase("new DatePicker { BindingContext = model }", ".Bind(DatePicker.DateProperty, static (Model m) => m.Birthday, convert: static day => day.ToDateTime(default), convertBack: static date => DateOnly.FromDateTime(date), setter: static (m, v) => m.Birthday = v)", "control.Date = new DateTime(2020, 2, 3);", "model.Birthday == new DateOnly(2020, 2, 3)")]
	[TestCase(slider, ".Bind(Slider.ValueProperty, static (Model m) => m.Level, convert: static l => (double)l, convertBack: static v => (int)v, setter: static (m, v) => m.Level = v)", "control.Value = 50;", "model.Level == 50")]
	[TestCase("new Picker { ItemsSource = new[] { \"a\", \"b\" }, BindingContext = model }", ".Bind(Picker.SelectedItemProperty, static (Model m) => m.Cents, convert: static c => c is 0 ? \"a\" : \"b\", convertBack: static item => item is \"b\" ? 1 : 0, setter: static (m, v) => m.Cents = v)", "control.SelectedItem = \"b\";", "model.Cents == 1")]
	[TestCase("new Entry { BindingContext = model }", ".Bind(Entry.TextProperty, static (Model m) => m.Cents, convert: static c => (object)c, convertBack: static e => int.Parse($\"{e}\"), setter: static (m, v) => m.Cents = v)", "control.Text = \"2\";", "model.Cents == 2")]
	public async Task Bind_ConvertBackThatTakesTheControlsValue_ReportsNothingAndWrites(string control, string binding, string edit, string written)
	{
		// Arrange
		var code = CreateSource(control, binding, edit, written);

		// Act
		var (messages, edits) = await ApplyEachFix(code);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(messages, Is.Empty);
			Assert.That(edits, Is.EquivalentTo(new Dictionary<string, bool> { [string.Empty] = true }));
		});
	}

	[TestCase("new Picker { ItemsSource = new[] { \"a\", \"b\" }, BindingContext = model }", ".Bind(Picker.SelectedIndexProperty, static (Model m) => m.Cents, convert: static c => (double)c, convertBack: static v => (int)v, setter: static (m, v) => m.Cents = v)", "control.SelectedIndex = 1;", "model.Cents == 1")]
	[TestCase(slider, ".Bind(Slider.ValueProperty, static (Model m) => m.Level, convert: static l => l * 10, convertBack: static v => v / 10, setter: static (m, v) => m.Level = v)", "control.Value = 50;", "model.Level == 5")]
	public async Task Bind_NumberThatConvertBackDoesNotTake_ReportsMCTM010AndTheEditIsLost(string control, string binding, string edit, string written)
	{
		// Arrange
		var code = CreateSource(control, binding, edit, written);

		// Act
		var (messages, edits) = await ApplyEachFix(code);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(messages, Has.Exactly(1).StartsWith("MCTM010: This Bind has a setter, but convertBack takes "));
			Assert.That(edits, Has.One.Matches<KeyValuePair<string, bool>>(static pair => pair.Key is "" && !pair.Value));
		});
	}

	static string CreateSource(string control, string binding, string edit, string written)
		=> $$"""
		#nullable enable
		using System;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		public class Model
		{
			public int Level { get; set; }
			public int Cents { get; set; }
			public DateOnly Birthday { get; set; }
		}

		public static class Case
		{
			public static bool Edit()
			{
				var model = new Model();
				var control = {{control}}{{binding}};
				{{edit}}
				return {{written}};
			}
		}
		""";

	/// <returns>The diagnostics, and whether the edit is written by the code as it is (an empty key) and after each offered fix.</returns>
	static async Task<(IReadOnlyList<string> Messages, Dictionary<string, bool> Edits)> ApplyEachFix(string source)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		DispatcherProvider.SetCurrent(new MockDispatcherProvider());
		using var workspace = new AdhocWorkspace();
		var project = workspace.AddProject("ConvertBackCase", LanguageNames.CSharp)
			.WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable))
			.WithMetadataReferences(((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
				.Split(Path.PathSeparator)
				.Where(static path => !Path.GetFileName(path).StartsWith("CommunityToolkit.Maui.Markup.", StringComparison.Ordinal) || Path.GetFileName(path) is "CommunityToolkit.Maui.Markup.dll")
				.Select(static path => MetadataReference.CreateFromFile(path)));
		var document = project.AddDocument("Case.cs", source);
		var compilation = (await document.Project.GetCompilationAsync(cancellationToken))!;
		var diagnostics = await compilation.WithAnalyzers([new TypedBindingWriteBackAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);

		var edits = new Dictionary<string, bool>();
		var actions = new List<CodeAction>();
		foreach (var diagnostic in diagnostics)
		{
			await new TypedBindingWriteBackCodeFixProvider().RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), cancellationToken));
		}

		edits[string.Empty] = await RunEdit(document);
		foreach (var action in actions)
		{
			var operation = (await action.GetOperationsAsync(cancellationToken)).OfType<ApplyChangesOperation>().Single();
			edits[action.EquivalenceKey!] = await RunEdit(operation.ChangedSolution.GetDocument(document.Id)!);
		}

		return ([.. diagnostics.Select(static diagnostic => $"{diagnostic.Id}: {diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)}")], edits);
	}

	static async Task<bool> RunEdit(Document document)
	{
		var compilation = (await document.Project.GetCompilationAsync(TestContext.CurrentContext.CancellationToken))!;
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream, cancellationToken: TestContext.CurrentContext.CancellationToken);
		Assert.That(result.Success, Is.True, () => string.Join(Environment.NewLine, result.Diagnostics));
		stream.Position = 0;
		var assembly = new AssemblyLoadContext("ConvertBackCase").LoadFromStream(stream);

		return (bool)assembly.GetType("Case")!.GetMethod("Edit", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
	}
}
