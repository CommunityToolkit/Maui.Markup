using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// Compiles an app's source with the packed generators, as a build of the app would
static class AppModeHost
{
	public const string Usings =
		"""
		using System;
		using System.Collections.Generic;
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		""";

	// A file of the app, in the namespace Demo
	public static string App(string declarations, string assemblyAttributes = "") => $"{Usings}{assemblyAttributes}\nnamespace Demo;\n\n{declarations}\n";

	public static CSharpCompilation Compile(string source, IEnumerable<MetadataReference>? additionalReferences = null, CSharpParseOptions? parseOptions = null, string assemblyName = "App") =>
		GeneratorTestHost.CreateCompilation(assemblyName, [GeneratorTestHost.Parse(source, "App.cs", parseOptions)], additionalReferences);

	public static MetadataReference CompileLibrary(string assemblyName, string source, params MetadataReference[] references)
	{
		var (output, _) = GeneratorTestHost.Run(Compile(source, references, assemblyName: assemblyName));

		using var assembly = new MemoryStream();
		var result = output.Emit(assembly);
		Assert.That(result.Diagnostics.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		return MetadataReference.CreateFromImage(assembly.ToArray());
	}

	/// <summary>The files that the app-mode generator adds, each under a line with its name. Fails when the result doesn't compile.</summary>
	public static string Generate(string source, IEnumerable<MetadataReference>? additionalReferences = null, CSharpParseOptions? parseOptions = null)
	{
		var (output, result) = GeneratorTestHost.Run(Compile(source, additionalReferences, parseOptions), parseOptions);

		AssertNoErrors(output);

		return Format(GetMarkupFiles(result));
	}

	public static IReadOnlyList<GeneratedSourceResult> GetMarkupFiles(GeneratorDriverRunResult result) =>
		[.. GetMarkupResult(result).GeneratedSources.OrderBy(static source => source.HintName, StringComparer.Ordinal)];

	/// <summary>What the app-mode generator reports and nothing suppresses. Fails when the generated code doesn't compile.</summary>
	public static IReadOnlyList<Diagnostic> Diagnose(Compilation compilation, IEnumerable<ISourceGenerator>? otherGenerators = null)
	{
		var (output, result) = GeneratorTestHost.Run(compilation, otherGenerators: otherGenerators);
		AssertNoErrors(output);

		return [.. GetMarkupResult(result).Diagnostics.Where(static diagnostic => !diagnostic.IsSuppressed)];
	}

	static GeneratorRunResult GetMarkupResult(GeneratorDriverRunResult result)
	{
		var markupResult = result.Results.Single(static generatorResult => generatorResult.Generator.GetGeneratorType() == typeof(GenerateMarkupExtensionsGenerator));
		Assert.That(markupResult.Exception, Is.Null);

		return markupResult;
	}

	public static void AssertNoErrors(Compilation compilation) =>
		Assert.That(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

	/// <summary>
	/// Generated files without errors prove little, because an ambiguous call or a call that binds to the wrong method only shows up where it is made.
	/// Each call must bind to a method of the named class without a warning, or not compile when the class is null.
	/// </summary>
	public static void AssertCalls(string source, params (string Call, string? ClassName)[] calls) => AssertCalls(source, null, null, calls);

	public static void AssertCalls(string source, IEnumerable<MetadataReference> additionalReferences, params (string Call, string? ClassName)[] calls) =>
		AssertCalls(source, additionalReferences, null, calls);

	public static void AssertCalls(string source, ISourceGenerator otherGenerator, params (string Call, string? ClassName)[] calls) =>
		AssertCalls(source, null, [otherGenerator], calls);

	static void AssertCalls(string source, IEnumerable<MetadataReference>? additionalReferences, IEnumerable<ISourceGenerator>? otherGenerators, (string Call, string? ClassName)[] calls)
	{
		var callSource = new StringBuilder(Usings).Append("using Demo;\n\nstatic class Calls\n{\n");
		for (var i = 0; i < calls.Length; i++)
		{
			callSource.Append($"static void Call{i}() {{ {calls[i].Call}; }}\n");
		}

		var compilation = Compile(source, additionalReferences).AddSyntaxTrees(GeneratorTestHost.Parse(callSource.Append("}\n").ToString(), "Calls.cs"));
		var (output, result) = GeneratorTestHost.Run(compilation, otherGenerators: otherGenerators);
		GetMarkupFiles(result);

		var callTree = output.SyntaxTrees.Single(static tree => tree.FilePath is "Calls.cs");
		var semanticModel = output.GetSemanticModel(callTree);
		var diagnostics = output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning).ToList();
		var methods = callTree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();

		Assert.That(diagnostics.Where(diagnostic => diagnostic.Location.SourceTree != callTree && diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		using (Assert.EnterMultipleScope())
		{
			for (var i = 0; i < calls.Length; i++)
			{
				var (call, className) = calls[i];
				var callDiagnostics = diagnostics.Where(diagnostic => diagnostic.Location.SourceTree == callTree && methods[i].Span.Contains(diagnostic.Location.SourceSpan)).ToList();

				if (className is null)
				{
					Assert.That(callDiagnostics.Select(static diagnostic => diagnostic.Severity), Has.Member(DiagnosticSeverity.Error), $"{call} must not compile");
					continue;
				}

				var invocation = methods[i].DescendantNodes().OfType<InvocationExpressionSyntax>().First();
				var symbol = semanticModel.GetSymbolInfo(invocation).Symbol;

				Assert.That(callDiagnostics, Is.Empty, call);
				Assert.That(symbol?.ContainingType.Name, Is.EqualTo(className), call);
			}
		}
	}

	public static string Format(IEnumerable<GeneratedSourceResult> sources) =>
		string.Concat(sources.Select(static source => $"// ---- {source.HintName}\n{source.SourceText}"));
}