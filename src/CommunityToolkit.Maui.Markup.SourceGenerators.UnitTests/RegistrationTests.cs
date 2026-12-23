using System.Reflection;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class RegistrationTests
{
	const string fileName = "MarkupPropertyRegistrations.g.cs";

	static readonly (string Type, string Name)[] registeredProperties =
	[
		("Aspect", "Aspect"),
		("FontAttributes", "FontAttributes"),
		("string", "FontFamily"),
		("double", "FontSize"),
		("bool", "IsOpaque"),
		("Thickness", "Padding"),
		("string", "Placeholder"),
		("Color", "PlaceholderColor"),
		("SafeAreaEdges", "SafeAreaEdges"),
		("ImageSource", "Source"),
		("string", "Text"),
		("Color", "TextColor")
	];

	[Test]
	public void RegistersThePropertiesShippedSettersLookUp()
	{
		// Arrange
		var members = string.Concat(registeredProperties.Select(static property => BindableMember(property.Type, property.Name, "Card")));
		var source = AppModeHost.App($"[GenerateMarkupExtensions]\npublic class Card : View\n{{\n{members}}}");

		// Act
		var registrations = GetRegistrations(source);

		// Assert
		Snapshot.AssertMatches(Path.Combine("AppMode", "Registrations.txt"), registrations);
	}

	// A type test loads the type, so the first setter would load every control of the list
	[Test]
	public void ControlsOfAnotherAssembly_AreFoundByNameAndGenericOnesByType()
	{
		// Arrange
		var library = AppModeHost.CompileLibrary("UiLibrary", otherLibrary);

		// Act
		var registrations = AppModeHost.GetMarkupFiles(GeneratorTestHost.Run(AppModeHost.Compile(otherLibraryApp, [library])).Result).Single(static file => file.HintName is fileName).SourceText.ToString();

		// Assert
		Snapshot.AssertMatches(Path.Combine("AppMode", "RegistrationsOfAnotherAssembly.txt"), registrations);
	}

	// Type.FullName has no @, so a name with one would never match
	[Test]
	public void ControlInAKeywordNamespace_IsFoundByItsReflectionName()
	{
		// Arrange
		var library = AppModeHost.CompileLibrary("UiLibrary", AppModeHost.Usings + $"namespace UiLibrary.@event;\npublic class @object : View\n{{\n{BindableMember("string", "Text", "@object")}}}\n");

		// Act
		var registrations = AppModeHost.GetMarkupFiles(GeneratorTestHost.Run(AppModeHost.Compile(AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(UiLibrary.@event.@object))]"), [library])).Result).Single(static file => file.HintName is fileName).SourceText.ToString();

		// Assert
		Assert.That(registrations, Does.Contain("\"UiLibrary.event.object\" => "));
	}

	[Test]
	public void FindProperty_FindsEveryRegisteredProperty()
	{
		// Arrange
		using var libraryImage = new MemoryStream();
		using var appImage = new MemoryStream();
		var library = GeneratorTestHost.Run(AppModeHost.Compile(otherLibrary, assemblyName: "UiLibrary")).Output;
		library.Emit(libraryImage);
		GeneratorTestHost.Run(AppModeHost.Compile(otherLibraryApp, [MetadataReference.CreateFromImage(libraryImage.ToArray())])).Output.Emit(appImage);

		var context = new AssemblyLoadContext(nameof(FindProperty_FindsEveryRegisteredProperty), isCollectible: true);
		var libraryAssembly = context.LoadFromStream(new MemoryStream(libraryImage.ToArray()));
		var appAssembly = context.LoadFromStream(new MemoryStream(appImage.ToArray()));
		var findProperty = appAssembly.GetType("CommunityToolkit.Maui.Markup.MarkupPropertyRegistrations")!.GetMethod("FindProperty", BindingFlags.NonPublic | BindingFlags.Static)!;
		Type[] controlTypes =
		[
			libraryAssembly.GetType("UiLibrary.Gauge")!,
			libraryAssembly.GetType("UiLibrary.Panel+Header")!,
			libraryAssembly.GetType("UiLibrary.ListBase`1")!.MakeGenericType(typeof(string)),
			appAssembly.GetType("Demo.Card")!
		];

		// Act
		var foundProperties = controlTypes.Select(controlType => findProperty.Invoke(null, [controlType, "Text"])).ToList();
		var unknownProperties = controlTypes.Select(controlType => findProperty.Invoke(null, [controlType, "TextColor"])).Append(findProperty.Invoke(null, [typeof(Microsoft.Maui.Controls.View), "Text"])).ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(foundProperties, Is.EqualTo(controlTypes.Select(static controlType => controlType.GetField("TextProperty")!.GetValue(null))));
			Assert.That(foundProperties, Has.None.Null);
			Assert.That(unknownProperties, Has.All.Null);
		}
	}

	// Whatever the initializer does, every launch of the app pays for
	[Test]
	public void ModuleInitializer_IsTheSameForOneControlAndForMany()
	{
		// Arrange
		var card = $"[GenerateMarkupExtensions]\npublic class Card : View\n{{\n{BindableMember("string", "Text", "Card")}}}\n";
		var badge = $"[GenerateMarkupExtensions]\npublic class Badge : View\n{{\n{BindableMember("string", "Text", "Badge")}{BindableMember("Color", "TextColor", "Badge")}}}\n";

		// Act
		var initializerForOneControl = GetModuleInitializer(GetRegistrations(AppModeHost.App(card)));
		var initializerForTwoControls = GetModuleInitializer(GetRegistrations(AppModeHost.App(card + badge)));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(initializerForTwoControls, Is.EqualTo(initializerForOneControl));
			Assert.That(initializerForOneControl, Does.Not.Contain("Demo"));
		}
	}

	// Markup's setters already set the MAUI property, which this one hides
	[Test]
	public void PropertyThatHidesAMauiProperty_IsNotRegistered()
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			[GenerateMarkupExtensions]
			public class Card : ContentView
			{
			{{BindableMember("Thickness", "Padding", "Card", "new")}}
			}
			""");

		// Act
		var files = GetFiles(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Has.No.Member(fileName));
	}

	[TestCase("int", "Text")]
	[TestCase("float", "FontSize")]
	[TestCase("Brush", "TextColor")]
	[TestCase("Thickness?", "Padding")]
	[TestCase("UriImageSource", "Source")]
	public void PropertyOfAnotherType_IsNotRegistered(string type, string name)
	{
		// Arrange
		var source = AppModeHost.App($"[GenerateMarkupExtensions]\npublic class Card : View\n{{\n{BindableMember(type, name, "Card")}}}");

		// Act
		var files = GetFiles(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Has.No.Member(fileName));
	}

	[TestCase("public string Text { get; set; } = \"\";")]
	[TestCase("static readonly BindableProperty TextProperty = null!; public string Text { get; set; } = \"\";")]
	[TestCase("internal static readonly BindableProperty TextProperty = null!; public string Text { get; set; } = \"\";")]
	[TestCase("public BindableProperty TextProperty = null!; public string Text { get; set; } = \"\";")]
	[TestCase("public static readonly object TextProperty = null!; public string Text { get; set; } = \"\";")]
	[TestCase("[System.Obsolete(\"Gone\", true)] public static readonly BindableProperty TextProperty = null!; public string Text { get; set; } = \"\";")]
	// A read-only property: SetValue would do nothing, so the setter should keep throwing
	[TestCase("public static readonly BindableProperty TextProperty = null!; public string Text { get; private set; } = \"\";")]
	[TestCase("public static readonly BindableProperty TextProperty = null!; public string Text { get; init; } = \"\";")]
	public void PropertyWithoutAUsableBindableProperty_IsNotRegistered(string members)
	{
		// Arrange
		var source = AppModeHost.App($"[GenerateMarkupExtensions]\npublic class Card : View {{ {members} }}");

		// Act
		var files = GetFiles(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Has.No.Member(fileName));
	}

	[Test]
	public void BaseTypeOfTwoControls_IsRegisteredOnce()
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			public class ButtonBase : View
			{
			{{BindableMember("string", "Text", "ButtonBase")}}
			}

			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase { }

			[GenerateMarkupExtensions]
			public class SfChip : ButtonBase { }
			""");

		// Act
		var registrations = GetRegistrations(source);

		// Assert
		Assert.That(GetRegisteredTypes(registrations), Is.EqualTo(new[] { "global::Demo.ButtonBase" }));
	}

	// The setters look from the control's own type up, so each type keeps its property
	[Test]
	public void PropertyThatHidesAnotherControlsProperty_IsRegisteredForBoth()
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			public class SfView : View
			{
			{{BindableMember("Thickness", "Padding", "SfView")}}
			}

			[GenerateMarkupExtensions]
			public class ButtonBase : SfView
			{
			{{BindableMember("Thickness", "Padding", "ButtonBase", "new")}}
			}
			""");

		// Act
		var registrations = GetRegistrations(source);

		// Assert
		Assert.That(GetRegisteredTypes(registrations), Is.EqualTo(new[] { "global::Demo.ButtonBase", "global::Demo.SfView" }));
	}

	[Test]
	public void GenericBase_RegistersTheClosedTypeOnce()
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			public class ListBase<T> : View
			{
			{{BindableMember("string", "Text", "ListBase<T>")}}
			}

			[GenerateMarkupExtensions]
			public class Names : ListBase<string> { }

			[GenerateMarkupExtensions]
			public class MaybeNames : ListBase<string?> { }
			""");

		// Act
		var registrations = GetRegistrations(source);

		// Assert
		Assert.That(GetRegisteredTypes(registrations), Is.EqualTo(new[] { "global::Demo.ListBase<string>" }));
	}

	// The field is in another generator's output, which the Markup generator can't see
	[Test]
	public void BindableProperty_RegistersTheFieldThatItsGeneratorAdds()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public partial class Card : View
			{
				[CommunityToolkit.Maui.BindableProperty]
				public partial string Text { get; set; }
			}
			""");

		// Act
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source), otherGenerators: [new BindableFieldGenerator().AsSourceGenerator()]);

		// Assert
		AppModeHost.AssertNoErrors(output);
		var file = AppModeHost.GetMarkupFiles(result).Single(static source => source.HintName is fileName);
		Assert.That(GetRegisteredTypes(file.SourceText.ToString()), Is.EqualTo(new[] { "global::Demo.Card" }));
	}

	[Test]
	public void NothingToRegister_EmitsNoFile()
	{
		// Arrange
		var source = AppModeHost.App("[GenerateMarkupExtensions] public class Card : ContentView { public int Depth { get; set; } }");

		// Act
		var files = GetFiles(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Is.EqualTo(new[] { "Demo_Card_MarkupExtensions.g.cs" }));
	}

	// The app's copy of the registration class must not clash with the one that the library shows it
	[Test]
	public void LibraryWithInternalsVisibleTo_AlsoRegistersWithoutAWarning()
	{
		// Arrange
		var library = AppModeHost.CompileLibrary("UiLibrary", AppModeHost.Usings +
			$$"""
			[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("App")]
			[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Gauge))]

			namespace UiLibrary;

			public class Gauge : View
			{
			{{BindableMember("string", "Text", "Gauge")}}
			}
			""");
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Gauge))]");

		// Act
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source, [library]));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning), Is.Empty);
			Assert.That(AppModeHost.GetMarkupFiles(result).Select(static file => file.HintName), Is.EqualTo(new[] { fileName }));
		}
	}

	static readonly string otherLibrary = AppModeHost.Usings +
		$$"""
		namespace UiLibrary;

		public class Gauge : View
		{
		{{BindableMember("string", "Text", "Gauge")}}
		}

		public class Panel
		{
			public class Header : View
			{
			{{BindableMember("string", "Text", "Header")}}
			}
		}

		public class ListBase<T> : View
		{
		{{BindableMember("string", "Text", "ListBase<T>")}}
		}
		""";

	static readonly string otherLibraryApp = AppModeHost.App(
		$$"""
		[GenerateMarkupExtensions]
		public class Names : UiLibrary.ListBase<string> { }

		[GenerateMarkupExtensions]
		public class Card : View
		{
		{{BindableMember("string", "Text", "Card")}}
		}
		""",
		"[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Gauge))]\n[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Panel.Header))]");

	static string GetModuleInitializer(string registrations) => registrations[registrations.IndexOf("[global::System.Runtime.CompilerServices.ModuleInitializer]", StringComparison.Ordinal)..registrations.IndexOf("static global::Microsoft.Maui.Controls.BindableProperty? FindProperty(", StringComparison.Ordinal)];

	static string BindableMember(string type, string name, string owner, string modifier = "")
	{
		var ownerName = owner.Replace("<T>", "", StringComparison.Ordinal);

		return $$"""
			public static {{modifier}} readonly BindableProperty {{name}}Property = BindableProperty.Create("{{name}}", typeof({{type.TrimEnd('?')}}), typeof({{ownerName}}{{(owner == ownerName ? "" : "<>")}}));
			public {{modifier}} {{type}} {{name}} { get => ({{type}})GetValue({{name}}Property); set => SetValue({{name}}Property, value); }

			""";
	}

	static IReadOnlyList<GeneratedSourceResult> GetFiles(string source)
	{
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));
		AppModeHost.AssertNoErrors(output);

		return AppModeHost.GetMarkupFiles(result);
	}

	static string GetRegistrations(string source) => GetFiles(source).Single(static file => file.HintName is fileName).SourceText.ToString();

	static IEnumerable<string> GetRegisteredTypes(string registrations) => Regex.Matches(registrations, @"controlType != typeof\((.+)\) \?").Select(static match => match.Groups[1].Value);

	// Stands for CommunityToolkit.Maui's generator, which adds the field and the body of a [BindableProperty] property
	sealed class BindableFieldGenerator : IIncrementalGenerator
	{
		// Not as post-initialization output, which other generators can see
		public void Initialize(IncrementalGeneratorInitializationContext context) => context.RegisterSourceOutput(context.CompilationProvider, static (output, _) => output.AddSource("Card.Bindable.g.cs", SourceText.From(
			"""
			namespace Demo;

			public partial class Card
			{
				public static readonly Microsoft.Maui.Controls.BindableProperty TextProperty = null!;
				public partial string Text { get => ""; set { } }
			}
			""", System.Text.Encoding.UTF8)));
	}
}