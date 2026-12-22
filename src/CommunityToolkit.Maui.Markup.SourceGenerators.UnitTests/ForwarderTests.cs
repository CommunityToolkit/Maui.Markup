using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// The TextAlignmentExtensions_<MauiType> classes that 9.0.0 generated into every app, which now call the DLL
[TestFixture]
class ForwarderTests
{
	const string forwarderFileName = "TextAlignmentForwarders.g.cs";
	const string markupNamespaceName = "CommunityToolkit.Maui.Markup";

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
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(""));

		// Assert
		var expected = ForwardersOfNineDotZeroList.Select(static forwarder => $"{forwarder.NamespaceName}.TextAlignmentExtensions_{forwarder.ControlName}.{forwarder.MethodName}");
		var actual = GetForwarderMethods(output).Select(static method => $"{method.ContainingNamespace}.{method.ContainingType.Name}.{method.Name}");

		Assert.That(actual, Is.EquivalentTo(expected));
	}

	[Test]
	public void Forwarders_AreNotExtensionMethods()
	{
		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(""));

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
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(""));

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
	public void AppControlNamedLikeAMauiControl_GetsItsOwnClass(string accessibility, string name) => AssertAppControlGetsItsOwnClass(accessibility, name);

	// An app that has a class of that name, but gets no methods for it, keeps the forwarder
	[Test]
	public void AppControlThatDerivesFromTheMauiControlOfTheSameName_KeepsTheForwarder()
	{
		// Arrange
		var source = AppModeHost.App("public class Label : Microsoft.Maui.Controls.Label { }");

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));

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
			+ $"namespace Demo {{ }}\nnamespace {markupNamespaceName} {{ static class {className} {{ public static void Limit(this {controlName} control) {{ }} }} }}\n";

		// Act & Assert
		AppModeHost.AssertCalls(source,
			($"new {controlName}().Limit()", className),
			($"new {controlName}().TextCenter()", $"{controlName}Extensions"));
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
			[GeneratorTestHost.Parse(stubs.ToString(), "Stubs.cs")],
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

	[Test]
	public void UnrelatedEdit_ReusesTheForwarders()
	{
		// Arrange
		var compilation = AppModeHost.Compile(AppModeHost.App("public class Badge : View { }"))
			.AddSyntaxTrees(GeneratorTestHost.Parse("class Unrelated { }", "Unrelated.cs"));
		var unrelatedTree = compilation.SyntaxTrees.Single(static tree => tree.FilePath is "Unrelated.cs");
		var driver = GeneratorTestHost.CreateDriver().RunGenerators(compilation);

		// Act
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(unrelatedTree, GeneratorTestHost.Parse("class Unrelated { void Run() { } }", "Unrelated.cs")));

		// Assert
		var result = driver.GetRunResult().Results.Single(static generatorResult => generatorResult.Generator.GetGeneratorType() == typeof(TextAlignmentExtensionsGenerator));
		var outputs = result.TrackedSteps["Forwarders"].SelectMany(static step => step.Outputs).ToList();

		using (Assert.EnterMultipleScope())
		{
			Assert.That(outputs.Select(static output => output.Reason), Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(result.TrackedOutputSteps["SourceOutput"].SelectMany(static step => step.Outputs).Select(static output => output.Reason),
				Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	static void AssertAppControlGetsItsOwnClass(string accessibility, string name)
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
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		var forwardedClassNames = GetForwarderMethods(output).Select(static method => method.ContainingType.Name).Distinct().ToList();

		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(result.Results.Select(static generatorResult => generatorResult.Exception), Is.All.Null);
			Assert.That(forwardedClassNames, Has.Count.EqualTo(controlNames.Length - 1).And.No.Member(className));
			Assert.That(output.GetTypeByMetadataName($"{markupNamespaceName}.{className}")?.DeclaredAccessibility.ToString().ToLowerInvariant(), Is.EqualTo(accessibility));
		}

		// The app's control, MAUI's control of the same name, and another of MAUI's
		AppModeHost.AssertCalls(source,
			($"new Demo.{name}().TextCenter()", className),
			($"new Microsoft.Maui.Controls.{name}().TextCenter()", $"{name}Extensions"),
			($"new Microsoft.Maui.Controls.{otherControlName}().TextCenter()", $"{otherControlName}Extensions"));
	}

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