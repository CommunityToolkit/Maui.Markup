using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

public static partial class CSharpCodeFixVerifier<TAnalyzer, TCodeFix>
	where TAnalyzer : DiagnosticAnalyzer, new()
	where TCodeFix : CodeFixProvider, new()
{
	internal class Test : CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
	{
		public Test()
		{
			ReferenceAssemblies = TestReferenceAssemblies.Current;

			// MCTM018 has one descriptor per message, so `[|code|]` alone doesn't say which one is meant
			MarkupOptions = MarkupOptions.UseFirstDescriptor;

			Type[] typesForAssembliesUnderTest =
			[
				typeof(Microsoft.Maui.Controls.Application), // Microsoft.Maui.Controls
				typeof(Microsoft.Maui.Controls.Xaml.Extensions), // Microsoft.Maui.Controls.Xaml
				typeof(Microsoft.Maui.IView), // Microsoft.Maui
				typeof(Microsoft.Maui.Graphics.Color), // Microsoft.Maui.Graphics
				typeof(CommunityToolkit.Maui.Markup.TypedBindingExtensions) // CommunityToolkit.Maui.Markup
			];

			foreach (var type in typesForAssembliesUnderTest)
			{
				TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(type.Assembly.Location));
			}

			SolutionTransforms.Add((solution, projectId) =>
			{
				ArgumentNullException.ThrowIfNull(solution);

				if (solution.GetProject(projectId) is not Project project)
				{
					throw new ArgumentException("Invalid ProjectId");
				}

				var compilationOptions = project.CompilationOptions ?? throw new InvalidOperationException($"{nameof(project.CompilationOptions)} cannot be null");
				compilationOptions = compilationOptions.WithSpecificDiagnosticOptions(
					compilationOptions.SpecificDiagnosticOptions.SetItems(CSharpVerifierHelper.NullableWarnings));

				return solution.WithProjectCompilationOptions(projectId, compilationOptions);
			});
		}

		public IReadOnlyList<Type> SourceGenerators { get; init; } = [];

		/// <summary>The symbol of the platform that the project is compiled for, such as <c>IOS</c>. Without one, the project is a <c>net11.0</c> library.</summary>
		public string? PlatformSymbol { get; init; }

		protected override IEnumerable<Type> GetSourceGenerators() => SourceGenerators;

		protected override ParseOptions CreateParseOptions() => ((CSharpParseOptions)base.CreateParseOptions()).WithPreprocessorSymbols(PlatformSymbol is null ? Array.Empty<string>() : [PlatformSymbol]);
	}
}