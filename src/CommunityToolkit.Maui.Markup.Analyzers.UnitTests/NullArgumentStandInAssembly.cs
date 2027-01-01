using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Compiles methods into an assembly that takes Markup's place in an analyzer test.</summary>
static class NullArgumentStandInAssembly
{
	// Items for Shell comes with #562. Once it is in, these tests use the real methods.
	const string source =
		"""
		using System;
		using Microsoft.Maui.Controls;

		namespace CommunityToolkit.Maui.Markup;

		// The analyzers know Markup's assembly by this type
		public static class TypedBindingExtensions;

		public static class StandInExtensions
		{
			public static TShell Items<TShell>(this TShell shell, params ReadOnlySpan<ShellItem> items) where TShell : Shell
			{
				foreach (var item in items)
				{
					shell.Items.Add(item);
				}

				return shell;
			}

			public static TShellItem Items<TShellItem>(this TShellItem shellItem, params ReadOnlySpan<ShellSection> items) where TShellItem : ShellItem => shellItem;

			public static TShellSection Items<TShellSection>(this TShellSection shellSection, params ReadOnlySpan<ShellContent> items) where TShellSection : ShellSection => shellSection;
		}
		""";

	public static async Task TakeMarkupsPlace(AnalyzerTest<DefaultVerifier> test, CancellationToken cancellationToken)
	{
		var markup = test.TestState.AdditionalReferences.Single(static reference => Path.GetFileName(reference.Display) is "CommunityToolkit.Maui.Markup.dll");
		test.TestState.AdditionalReferences.Remove(markup);

		var referenceAssemblies = await test.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, cancellationToken);
		var compilation = CSharpCompilation.Create(
			"CommunityToolkit.Maui.Markup",
			[CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken)],
			[.. referenceAssemblies, .. test.TestState.AdditionalReferences],
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		using var stream = new MemoryStream();
		var result = compilation.Emit(stream, cancellationToken: cancellationToken);
		Assert.That(result.Success, Is.True, string.Join(Environment.NewLine, result.Diagnostics));

		test.TestState.AdditionalReferences.Add(MetadataReference.CreateFromImage(stream.ToArray()));
	}
}