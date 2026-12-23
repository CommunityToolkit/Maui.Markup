using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// The TextAlignmentExtensions_<MauiType> classes of 9.0.0, which now call the DLL, for code that still names one
[TestFixture]
class ForwarderTests
{
	const string forwarderFileName = "TextAlignmentForwarders.g.cs";
	const string markupNamespaceName = "CommunityToolkit.Maui.Markup";
	const string forwarderClassReference = $"static class NamesAForwarderClass {{ const string Name = nameof({markupNamespaceName}.TextAlignmentExtensions_Label); }}\n";

	static readonly string[] controlNames = ["Editor", "Entry", "EntryCell", "Label", "Picker", "SearchBar"];

	static readonly (string NamespaceSuffix, string[] MethodNames)[] methodsOfNineDotZero =
	[
		("", ["TextJustify", "TextStart", "TextCenterHorizontal", "TextEnd", "TextTop", "TextCenterVertical", "TextBottom", "TextCenter"]),
		(".LeftToRight", ["TextLeft", "TextRight"]),
		(".RightToLeft", ["TextLeft", "TextRight"])
	];

	static IEnumerable<(string ControlName, string NamespaceName, string MethodName)> ForwardersOfNineDotZeroList =>
		from controlName in controlNames
		from section in methodsOfNineDotZero
		from methodName in section.MethodNames
		select (controlName, markupNamespaceName + section.NamespaceSuffix, methodName);

	[Test]
	public void ForwardersOfNineDotZero_StillCompile()
	{
		// Arrange
		var forwarders = ForwardersOfNineDotZeroList.ToList();
		var calls = new StringBuilder("using Microsoft.Maui.Controls;\n#pragma warning disable CS0618\nstatic class Calls\n{\n");
		calls.Append(string.Concat(controlNames.Select(static name => $"static readonly {name} the{name} = new();\n")));
		for (var i = 0; i < forwarders.Count; i++)
		{
			var (controlName, namespaceName, methodName) = forwarders[i];
			calls.Append($"static void Call{i}() {{ global::{namespaceName}.TextAlignmentExtensions_{controlName}.{methodName}(textAlignmentControl: the{controlName}); }}\n");
		}

		var compilation = AppModeHost.Compile("").AddSyntaxTrees(GeneratorTestHost.Parse(calls.Append("}\n").ToString(), "Calls.cs"));

		// Act
		var (output, _) = GeneratorTestHost.Run(compilation);

		// Assert
		AppModeHost.AssertNoErrors(output);

		var callTree = output.SyntaxTrees.Single(static tree => tree.FilePath is "Calls.cs");
		var methods = callTree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
		var obsoletions = output.GetDiagnostics().Where(diagnostic => diagnostic.Location.SourceTree == callTree && diagnostic.Id == MarkupDiagnosticIds.TextAlignmentForwarder).ToList();

		using (Assert.EnterMultipleScope())
		{
			Assert.That(forwarders, Has.Count.EqualTo(72));

			for (var i = 0; i < forwarders.Count; i++)
			{
				var messages = obsoletions.Where(diagnostic => methods[i].Span.Contains(diagnostic.Location.SourceSpan))
					.Select(static diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
					.ToList();
				var expectedMessage = $"Use the {forwarders[i].MethodName}() extension method. This method will be removed in the .NET 12 release.";

				Assert.That(messages, Has.Count.EqualTo(1), methods[i].ToString());
				Assert.That(messages, Has.All.Contains(expectedMessage), methods[i].ToString());
			}
		}
	}

	[Test]
	public void ForwarderList_MatchesNineDotZero()
	{
		// Act
		var (output, _) = GeneratorTestHost.Run(CompileNamingAForwarderClass(""));

		// Assert
		var expected = ForwardersOfNineDotZeroList.Select(static forwarder => $"{forwarder.NamespaceName}.TextAlignmentExtensions_{forwarder.ControlName}.{forwarder.MethodName}");
		var actual = GetForwarderMethods(output).Select(static method => $"{method.ContainingNamespace}.{method.ContainingType.Name}.{method.Name}");

		Assert.That(actual, Is.EquivalentTo(expected));
	}

	[Test]
	public void Forwarders_AreNotExtensionMethods()
	{
		// Act
		var (output, _) = GeneratorTestHost.Run(CompileNamingAForwarderClass(""));

		// Assert
		var methods = GetForwarderMethods(output).ToList();

		using (Assert.EnterMultipleScope())
		{
			Assert.That(methods, Has.Count.EqualTo(72));
			Assert.That(methods.Where(static method => method.IsExtensionMethod), Is.Empty);
			Assert.That(methods.Select(static method => method.ContainingType.DeclaredAccessibility), Is.All.EqualTo(Accessibility.Internal));
			Assert.That(methods.Select(static method => method.Parameters.Single().Name), Is.All.EqualTo("textAlignmentControl"));
			Assert.That(methods.Where(static method => !method.ContainingType.GetAttributes().Any(static attribute => attribute.AttributeClass!.Name is "EditorBrowsableAttribute")), Is.Empty);
		}
	}

	[Test]
	public void Forwarders_CallTheDllMethodOfTheSameName()
	{
		// Act
		var (output, _) = GeneratorTestHost.Run(CompileNamingAForwarderClass(""));

		// Assert
		var expected = ForwardersOfNineDotZeroList.Select(static forwarder =>
		{
			var (controlName, namespaceName, methodName) = forwarder;
			var dllClassName = controlName + (namespaceName is markupNamespaceName ? "Extensions" : "TextAlignmentExtensions");

			return $"{namespaceName}.TextAlignmentExtensions_{controlName}.{methodName} => textAlignmentControl calls {namespaceName}.{dllClassName}.{methodName}";
		});
		var actual = GetForwarderMethods(output).Select(method => DescribeForwardedCall(output, method)).ToList();

		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(actual, Has.Count.EqualTo(72));
			Assert.That(actual, Is.EquivalentTo(expected));
		}
	}

	[TestCase("public", "Label")]
	[TestCase("public", "Editor")]
	[TestCase("internal", "Picker")]
	[TestCase("internal", "SearchBar")]
	public void AppControlNamedLikeAMauiControl_GetsItsOwnClass(string accessibility, string name)
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			{{accessibility}} class {{name}} : View, ITextAlignment
			{
				public TextAlignment HorizontalTextAlignment { get; set; }

				public TextAlignment VerticalTextAlignment { get; set; }
			}
			""");
		var className = $"TextAlignmentExtensions_{name}";
		var otherControlName = name is "Label" ? "Entry" : "Label";

		// Act
		var (output, result) = GeneratorTestHost.Run(CompileNamingAForwarderClass(source));

		// Assert
		var forwardedClassNames = GetForwarderMethods(output).Select(static method => method.ContainingType.Name).Distinct().ToList();

		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(result.Results.Select(static generatorResult => generatorResult.Exception), Is.All.Null);
			Assert.That(forwardedClassNames, Has.Count.EqualTo(controlNames.Length - 1).And.No.Member(className));
			Assert.That(output.GetTypeByMetadataName($"{markupNamespaceName}.{className}")?.DeclaredAccessibility.ToString().ToLowerInvariant(), Is.EqualTo(accessibility));
		}

		// The app's control by method and by class name, MAUI's control of the same name, and another of MAUI's
		AppModeHost.AssertCalls(source,
			($"new Demo.{name}().TextCenter()", className),
			($"{className}.TextCenter(new Demo.{name}())", className),
			($"new Microsoft.Maui.Controls.{name}().TextCenter()", $"{name}Extensions"),
			($"new Microsoft.Maui.Controls.{otherControlName}().TextCenter()", $"{otherControlName}Extensions"));
	}

	// An app that has a class of that name, but gets no methods for it, keeps the forwarder
	[Test]
	public void AppControlThatDerivesFromTheMauiControlOfTheSameName_KeepsTheForwarder()
	{
		// Arrange
		var source = AppModeHost.App("public class Label : Microsoft.Maui.Controls.Label { }");

		// Act
		var (output, _) = GeneratorTestHost.Run(CompileNamingAForwarderClass(source));

		// Assert
		AppModeHost.AssertNoErrors(output);
		Assert.That(GetForwarderMethods(output).Select(static method => method.ContainingType.Name), Has.Member("TextAlignmentExtensions_Label"));
	}

	// Both get a class named after their full name, so nothing else has the name of the forwarder class
	[Test]
	public void TwoAppControlsNamedLikeAMauiControl_KeepTheForwarder()
	{
		// Arrange
		const string label = "class Label : View, ITextAlignment { public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } }";
		var source = AppModeHost.App($"public class Page {{ public {label} }} public class Card {{ public {label} }}");

		// Act
		var (output, _) = GeneratorTestHost.Run(CompileNamingAForwarderClass(source));

		// Assert
		AppModeHost.AssertNoErrors(output);
		Assert.That(GetForwarderMethods(output).Select(static method => method.ContainingType.Name), Has.Member("TextAlignmentExtensions_Label"));
	}

	// An app may add its own extensions to Markup's namespace, under a name that the DLL now uses too
	[TestCase("EntryExtensions", "Entry")]
	[TestCase("LabelExtensions", "Label")]
	public void AppClassNamedLikeAMarkupClass_DoesNotBreakTheForwarders(string className, string controlName)
	{
		// Arrange
		var source = AppModeHost.Usings
			+ $"namespace Demo {{ }}\nnamespace {markupNamespaceName} {{ static class {className} {{ public static void Limit(this {controlName} control) {{ }} }} }}\n"
			+ forwarderClassReference;

		// Act & Assert
		AppModeHost.AssertCalls(source,
			($"new {controlName}().Limit()", className),
			($"new {controlName}().TextCenter()", $"{controlName}Extensions"));
	}

	[TestCase("")]
	[TestCase("// TextAlignmentExtensions_Label.TextCenter(label)")]
	[TestCase("class Text { const string Name = \"TextAlignmentExtensions_Label\"; }")]
	[TestCase("/// <summary>Not <c>TextAlignmentExtensions_Label</c></summary>\nclass Documented { }")]
	[TestCase("static class TextAlignmentExtensions_Gauge { static string Name => nameof(TextAlignmentExtensions_Gauge); }")]
	[TestCase("namespace Demo { class Label : View, ITextAlignment { public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } } }")]
	public void CodeThatNamesNoClassOfNineDotZero_GetsNoForwarders(string declaration)
	{
		// Arrange
		var parseOptions = GeneratorTestHost.ParseOptions.WithDocumentationMode(DocumentationMode.Diagnose);
		var compilation = AppModeHost.Compile(AppModeHost.Usings + declaration, parseOptions: parseOptions);

		// Act
		var (output, _) = GeneratorTestHost.Run(compilation, parseOptions);

		// Assert
		AppModeHost.AssertNoErrors(output);
		Assert.That(output.SyntaxTrees.Where(static tree => tree.FilePath.EndsWith(forwarderFileName, StringComparison.Ordinal)), Is.Empty);
	}

	[TestCase("", "TextAlignmentExtensions_Label.TextCenter(new Label())", "")]
	[TestCase("", "global::CommunityToolkit.Maui.Markup.TextAlignmentExtensions_Label.TextCenter(new Label())", "")]
	[TestCase("", "@TextAlignmentExtensions_Label.TextCenter(new Label())", "")]
	[TestCase("using static CommunityToolkit.Maui.Markup.TextAlignmentExtensions_Label;", "TextCenter(new Label())", "")]
	[TestCase("global using static CommunityToolkit.Maui.Markup.TextAlignmentExtensions_Label;", "TextCenter(new Label())", "")]
	[TestCase("using Alignment = CommunityToolkit.Maui.Markup.TextAlignmentExtensions_Label;", "Alignment.TextCenter(new Label())", "")]
	[TestCase("", "CommunityToolkit.Maui.Markup.LeftToRight.TextAlignmentExtensions_Label.TextLeft(new Label())", ".LeftToRight")]
	[TestCase("", "CommunityToolkit.Maui.Markup.RightToLeft.TextAlignmentExtensions_Label.TextRight(new Label())", ".RightToLeft")]
	[TestCase("using static CommunityToolkit.Maui.Markup.RightToLeft.TextAlignmentExtensions_Label;", "TextLeft(new Label())", ".RightToLeft")]
	public void CodeThatNamesAClassOfNineDotZero_CompilesWithEveryForwarder(string usingDirective, string call, string namespaceSuffix)
	{
		// Arrange
		// A global using has to come before every other one
		var source = $"{usingDirective}\n{AppModeHost.Usings}static class Calls {{ static void Call() => {call}; }}\n";

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		var callTree = output.SyntaxTrees.Single(static tree => tree.FilePath is "App.cs");
		var invocation = callTree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Single();
		var target = output.GetSemanticModel(callTree).GetSymbolInfo(invocation).Symbol;

		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(GetForwarderMethods(output).Count(), Is.EqualTo(72));
			Assert.That(target?.ContainingType.ToDisplayString(), Is.EqualTo($"{markupNamespaceName}{namespaceSuffix}.TextAlignmentExtensions_Label"));
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Id == MarkupDiagnosticIds.TextAlignmentForwarder), Has.Exactly(1).Items);
		}
	}

	// A cref to a missing class is a new warning, which fails a build that treats warnings as errors
	[TestCase("/// <see cref=\"TextAlignmentExtensions_Label\"/>\nclass Documented { }")]
	[TestCase("/** <see cref=\"TextAlignmentExtensions_Label.TextCenter{TAssignable}(TAssignable)\"/> */\nclass Documented { }")]
	[TestCase("class Documented\n{\n\t/// <seealso cref=\"CommunityToolkit.Maui.Markup.RightToLeft.TextAlignmentExtensions_Entry.TextLeft\"/>\n\tvoid Run() { }\n}")]
	public void CrefThatNamesAClassOfNineDotZero_Resolves(string declaration)
	{
		// Arrange
		var parseOptions = GeneratorTestHost.ParseOptions.WithDocumentationMode(DocumentationMode.Diagnose);
		var compilation = AppModeHost.Compile(AppModeHost.Usings + declaration, parseOptions: parseOptions);

		// Act
		var (output, _) = GeneratorTestHost.Run(compilation, parseOptions);

		// Assert
		var appTree = output.SyntaxTrees.Single(static tree => tree.FilePath is "App.cs");

		Assert.That(output.GetDiagnostics().Where(diagnostic => diagnostic.Location.SourceTree == appTree && diagnostic.Severity >= DiagnosticSeverity.Warning), Is.Empty);
	}

	[Test]
	public void NameInAFileAddedLater_AddsTheForwarders()
	{
		// Arrange
		var compilation = AppModeHost.Compile("");
		var driver = GeneratorTestHost.CreateDriver().RunGenerators(compilation);
		var treeCountWithoutAName = driver.GetRunResult().GeneratedTrees.Count(static tree => tree.FilePath.EndsWith(forwarderFileName, StringComparison.Ordinal));
		var namingTree = CreateTreeThatNamesAForwarderClass();

		// Act
		driver = driver.RunGenerators(compilation.AddSyntaxTrees(namingTree));
		var treeCountWithAName = driver.GetRunResult().GeneratedTrees.Count(static tree => tree.FilePath.EndsWith(forwarderFileName, StringComparison.Ordinal));
		driver = driver.RunGenerators(compilation);
		var treeCountAfterRemovingIt = driver.GetRunResult().GeneratedTrees.Count(static tree => tree.FilePath.EndsWith(forwarderFileName, StringComparison.Ordinal));

		// Assert
		Assert.That((treeCountWithoutAName, treeCountWithAName, treeCountAfterRemovingIt), Is.EqualTo((0, 1, 0)));
	}

	[Test]
	public void TypeThatMauiNoLongerHas_IsLeftOut()
	{
		// Arrange
		// A MAUI without EntryCell, with what the forwarders call
		var remainingControlNames = controlNames.Where(static name => name is not "EntryCell").ToList();
		var stubs = new StringBuilder();
		foreach (var controlName in remainingControlNames)
		{
			stubs.Append($"namespace Microsoft.Maui.Controls {{ public class {controlName} {{ }} }}\n");
			foreach (var (namespaceSuffix, methodNames) in methodsOfNineDotZero)
			{
				var className = controlName + (namespaceSuffix.Length is 0 ? "Extensions" : "TextAlignmentExtensions");
				var methods = string.Concat(methodNames.Select(methodName => $"public static T {methodName}<T>(this T control) where T : global::Microsoft.Maui.Controls.{controlName} => control; "));
				stubs.Append($"namespace {markupNamespaceName}{namespaceSuffix} {{ public static class {className} {{ {methods} }} }}\n");
			}
		}

		var compilation = CSharpCompilation.Create(
			"App",
			[GeneratorTestHost.Parse(stubs.ToString(), "Stubs.cs"), CreateTreeThatNamesAForwarderClass()],
			GeneratorTestHost.References.Where(static reference => !Path.GetFileName(reference.Display)!.StartsWith("Microsoft.Maui", StringComparison.Ordinal)
				&& !Path.GetFileName(reference.Display)!.StartsWith("CommunityToolkit", StringComparison.Ordinal)),
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		// Act
		var (output, _) = GeneratorTestHost.Run(compilation);

		// Assert
		AppModeHost.AssertNoErrors(output);
		Assert.That(
			GetForwarderMethods(output).Select(static method => method.ContainingType.Name).Distinct(),
			Is.EquivalentTo(remainingControlNames.Select(static name => $"TextAlignmentExtensions_{name}")));
	}

	static SyntaxTree CreateTreeThatNamesAForwarderClass() => GeneratorTestHost.Parse(forwarderClassReference, "Naming.cs");

	static CSharpCompilation CompileNamingAForwarderClass(string source) => AppModeHost.Compile(source).AddSyntaxTrees(CreateTreeThatNamesAForwarderClass());

	static string DescribeForwardedCall(Compilation output, IMethodSymbol forwarder)
	{
		var declaration = (MethodDeclarationSyntax)forwarder.DeclaringSyntaxReferences.Single().GetSyntax();
		var forwarderName = $"{forwarder.ContainingNamespace}.{forwarder.ContainingType.Name}.{forwarder.Name}";

		if (declaration.ExpressionBody?.Expression is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax memberAccess } invocation)
		{
			return $"{forwarderName} calls nothing: {declaration.ExpressionBody}";
		}

		var target = output.GetSemanticModel(declaration.SyntaxTree).GetSymbolInfo(invocation).Symbol;

		return $"{forwarderName} => {memberAccess.Expression} calls {target?.ContainingNamespace}.{target?.ContainingType.Name}.{target?.Name}";
	}

	static IEnumerable<IMethodSymbol> GetForwarderMethods(Compilation output)
	{
		var forwarderTree = output.SyntaxTrees.Single(static tree => tree.FilePath.EndsWith(forwarderFileName, StringComparison.Ordinal));
		var semanticModel = output.GetSemanticModel(forwarderTree);

		return forwarderTree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
			.Select(method => semanticModel.GetDeclaredSymbol(method) ?? throw new InvalidOperationException($"No symbol for {method}"))
			.ToImmutableArray();
	}
}