using System.Globalization;
using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// The signatures of 9.0.0 sit beside the ones that take a BindingSource, so only compiling a call shows which of them takes it
[TestFixture]
public class TypedBindingOverloadResolutionTests
{
	const string appUsings =
		"""
		#nullable enable
		using System;
		using System.Globalization;
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;

		class Vm
		{
			public string Name { get; set; } = "a";
			public ICommand Save { get; } = new Command(static () => { });
			public static readonly (Func<Vm, object?>, string)[] NameHandlers = [(static vm => vm, nameof(Name))];
			public static readonly (Func<Vm, object?>, string)[] SaveHandlers = [(static vm => vm, nameof(Save))];
		}

		class Describe : IValueConverter
		{
			public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => parameter is null ? "null" : parameter.GetType().Name;
			public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
		}

		""";

	static readonly Dictionary<string, string> callsWithoutASource = new()
	{
		["Bind"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name)",
		["BindSetterModeAndFormat"] = "new Entry().Bind(Entry.TextProperty, static (Vm vm) => vm.Name, static (Vm vm, string? name) => vm.Name = name ?? \"\", BindingMode.TwoWay, \"{0}\")",
		["BindDefaultProperty"] = "new Label().Bind(static (Vm vm) => vm.Name)",
		["BindDefaultPropertyConvert"] = "new Label().Bind(static (Vm vm) => vm.Name, convert: static (string? name) => name)",
		["BindDefaultPropertyNullSource"] = "new Label().Bind(static (Vm vm) => vm.Name, source: null)",
		["BindNullSource"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: null)",
		["BindConvert"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, convert: static (string? name) => name)",
		["BindConvertParameter"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, convert: static (string? name, int count) => name, converterParameter: 1)",
		["BindConverter"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, converter: new Describe(), targetNullValue: \"\")",
		["BindHandlers"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, Vm.NameHandlers)",
		["BindCommand"] = "new Button().BindCommand(static (Vm vm) => vm.Save)",
		["BindCommandHandlers"] = "new Button().BindCommand(static (Vm vm) => vm.Save, Vm.SaveHandlers)",
		["BindCommandParameter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name)",
		["BindTap"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name)",
		["BindSwipe"] = "new Label().BindSwipeGesture(static (Vm vm) => vm.Save, direction: SwipeDirection.Up)"
	};

	static readonly Dictionary<string, string> callsWithAViewModelAsSource = new()
	{
		["Bind"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: new Vm())",
		["BindConvert"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, convert: static (string? name) => name, source: new Vm())",
		["BindCommand"] = "new Button().BindCommand(static (Vm vm) => vm.Save, source: new Vm())",
		["BindTap"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, source: new Vm())",
		["BindExplicitTypes"] = "new Label().Bind<Label, Vm, string>(Label.TextProperty, static vm => vm.Name, source: new Vm())",
		["BindHandlersUntypedGetter"] = "new Label().Bind(Label.TextProperty, static vm => vm.Name, Vm.NameHandlers, source: new Vm())",
		["BindTypedParameterGetter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name, parameterSource: new Vm())",
		["BindCommandHandlersUntypedParameterGetter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, Vm.SaveHandlers, parameterGetter: static vm => vm.Name, parameterHandlers: Vm.NameHandlers, parameterSource: new Vm())",
		["BindTapHandlersUntypedParameterGetter"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, Vm.SaveHandlers, parameterGetter: static vm => vm.Name, parameterHandlers: Vm.NameHandlers, parameterSource: new Vm())",
		["BindSwipeHandlersUntypedParameterGetter"] = "new Label().BindSwipeGesture(static (Vm vm) => vm.Save, Vm.SaveHandlers, parameterGetter: static vm => vm.Name, parameterHandlers: Vm.NameHandlers, parameterSource: new Vm())"
	};

	static readonly Dictionary<string, string> callsWithAnUntypedGetterOrABindingSource = new()
	{
		["BindUntypedGetter"] = "new Label().Bind(Label.TextProperty, static vm => vm.Name, source: new Vm())",
		["BindCommandUntypedGetter"] = "new Button().BindCommand(static vm => vm.Save, source: new Vm())",
		["BindBindingSource"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: new BindingSource<Vm>(new Vm()))",
		["BindDefaultPropertyBindingSource"] = "new Label().Bind(static (Vm vm) => vm.Name, source: new BindingSource<Vm>(new Vm()))",
		["BindCommandBindingSource"] = "new Button().BindCommand(static (Vm vm) => vm.Save, source: new BindingSource<Vm>(new Vm()))",
		["BindParameterSource"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name, parameterSource: new BindingSource<Vm>(new Vm()))",
		["BindCommandUntypedParameterGetter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static vm => vm.Name, parameterSource: new Vm())",
		["BindTapUntypedParameterGetter"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, parameterGetter: static vm => vm.Name, parameterSource: new Vm())",
		["BindSwipeUntypedParameterGetter"] = "new Label().BindSwipeGesture(static (Vm vm) => vm.Save, parameterGetter: static vm => vm.Name, parameterSource: new Vm())"
	};

	static readonly Dictionary<string, string> defaultPropertyCallsWithASource = new()
	{
		["BindDefaultPropertyViewModel"] = "new Label().Bind(static (Vm vm) => vm.Name, source: new Vm())",
		["BindDefaultPropertyConvertViewModel"] = "new Label().Bind(static (Vm vm) => vm.Name, convert: static (string? name) => name, source: new Vm())",
		["BindDefaultPropertyRelative"] = "new Label().Bind(static (Vm vm) => vm.Name, source: Relative.AncestorBindingContext<Vm>())"
	};

	[OneTimeSetUp]
	public void SetDispatcherProvider() => DispatcherProvider.SetCurrent(new MockDispatcherProvider());

	[OneTimeTearDown]
	public void ResetDispatcherProvider() => DispatcherProvider.SetCurrent(null);

	[Test]
	public void UsualCall_Compiles()
	{
		// Arrange
		Dictionary<string, string> calls = new([.. callsWithoutASource, .. callsWithAnUntypedGetterOrABindingSource]);

		// Act
		var failed = FindCallsWithErrors(Compile(calls));

		// Assert
		Assert.That(failed, Is.Empty);
	}

	[Test]
	public void ViewModelAsSourceOfAnInferredType_Compiles()
	{
		// Arrange
		var calls = callsWithAViewModelAsSource;

		// Act
		var failed = FindCallsWithErrors(Compile(calls));

		// Assert
		Assert.That(failed, Is.Empty);
	}

	[Test]
	public void DefaultPropertyCallWithAViewModelOrRelativeSource_Compiles()
	{
		// Arrange
		var calls = defaultPropertyCallsWithASource;

		// Act
		var failed = FindCallsWithErrors(Compile(calls));

		// Assert
		Assert.That(failed, Is.Empty);
	}

	// In 9.0.0 these made a new view model; an empty source would silently read the BindingContext instead
	[Test]
	public void NewSourceWithoutItsType_DoesNotCompile()
	{
		// Arrange
		Dictionary<string, string> calls = new()
		{
			["New"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: new())",
			["NewWithInitializer"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: new() { Name = \"b\" })",
			["NewParameterSource"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name, parameterSource: new())"
		};

		// Act
		var compilation = Compile(calls);
		var failed = FindCallsWithErrors(compilation);
		var messages = compilation.GetDiagnostics()
			.Where(static diagnostic => diagnostic.Id is "CS0619")
			.Select(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(failed, Is.EquivalentTo(calls.Keys));
			Assert.That(messages, Has.Exactly(calls.Count).Items.And.All.EqualTo("'BindingSource<Vm>.BindingSource()' is obsolete: 'Write the type of the object to bind to: source: new MyViewModel(). To read the BindingContext, leave source out.'"));
		}
	}

	// An untyped lambda has no type to infer through the BindingSource union, and there is no obsolete signature to infer it from the source
	[Test]
	public void DefaultPropertyCallWithAnUntypedGetter_DoesNotCompile()
	{
		// Arrange
		Dictionary<string, string> calls = new()
		{
			["UntypedDefaultProperty"] = "new Label().Bind(static vm => vm.Name, source: new Vm())"
		};

		// Act
		var failed = FindCallsWithErrors(Compile(calls));

		// Assert
		Assert.That(failed, Is.EquivalentTo(calls.Keys));
	}

	// Only an obsolete signature infers the getter's type from the source, and a convert with two parameters lets the call leave converterParameter out
	[Test]
	public void UntypedGetterWithoutAConverterParameter_PassesTheConverterTheDefault()
	{
		// Arrange
		Dictionary<string, string> calls = new()
		{
			["Convert"] = "new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, object? parameter) => parameter is null ? \"null\" : parameter.GetType().Name, source: new Vm()).Text"
		};
		var compilation = Compile(calls);

		// Act
		var texts = Run(compilation, calls.Keys);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(FindObsoleteCalls(compilation), Is.EquivalentTo(calls.Keys));
			Assert.That(texts, Is.EqualTo(new[] { "null" }));
		}
	}

	static CSharpCompilation Compile(Dictionary<string, string> calls)
	{
		var methods = calls.Select(static call => $"\tpublic static object? {call.Key}() => {call.Value};");
		var source = $"{appUsings}public static class Calls\n{{\n{string.Join("\n", methods)}\n}}";

		return CSharpCompilation.Create(
			$"App{Guid.NewGuid():N}",
			[CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp15))],
			((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(System.IO.Path.PathSeparator).Select(static path => MetadataReference.CreateFromFile(path)),
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
	}

	static List<object?> Run(CSharpCompilation compilation, IEnumerable<string> callNames)
	{
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream);
		Assert.That(result.Success, Is.True, string.Join(Environment.NewLine, result.Diagnostics));

		var app = Assembly.Load(stream.ToArray()).GetType("Calls")!;

		return [.. callNames.Select(name => app.GetMethod(name)!.Invoke(null, null))];
	}

	static List<string> FindCallsWithErrors(CSharpCompilation compilation)
		=> FindMethodNames(compilation, static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error);

	static List<string> FindObsoleteCalls(CSharpCompilation compilation)
		=> FindMethodNames(compilation, static diagnostic => diagnostic.Id is "MCTM104");

	static List<string> FindMethodNames(CSharpCompilation compilation, Func<Diagnostic, bool> isMatch)
		=> [.. compilation.GetDiagnostics()
			.Where(isMatch)
			.Select(static diagnostic => diagnostic.Location.SourceTree!.GetRoot().FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<MethodDeclarationSyntax>()!.Identifier.Text)
			.Distinct(StringComparer.Ordinal)];
}