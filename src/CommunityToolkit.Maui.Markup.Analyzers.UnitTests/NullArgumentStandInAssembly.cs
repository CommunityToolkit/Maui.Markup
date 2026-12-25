using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Compiles methods into an assembly that takes Markup's place in an analyzer test.</summary>
static class NullArgumentStandInAssembly
{
	// Stroke for Border and Brush for Shadow come with #613, and Items for Shell with #562. Once those are in, these tests use the real methods.
	const string source =
		"""
		using System;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Controls.Shapes;

		namespace CommunityToolkit.Maui.Markup;

		// The analyzers know Markup's assembly by this type
		public static class TypedBindingExtensions;

		public static class StandInExtensions
		{
			public static TBorder Stroke<TBorder>(this TBorder border, Brush? stroke) where TBorder : Border
			{
				border.Stroke = stroke;
				return border;
			}

			public static TBorder Stroke<TBorder>(this TBorder border, Brush? light, Brush? dark) where TBorder : Border => border;

			public static TShadow Brush<TShadow>(this TShadow shadow, Brush? brush) where TShadow : Shadow
			{
				shadow.Brush = brush;
				return shadow;
			}

			public static TShadow Brush<TShadow>(this TShadow shadow, Brush? light, Brush? dark) where TShadow : Shadow => shadow;

		}

		// A class of its own, as in Markup: a constraint doesn't tell two Stroke methods apart
		public static class ShapeStandInExtensions
		{
			public static TShape Stroke<TShape>(this TShape shape, Brush stroke) where TShape : Shape
			{
				shape.Stroke = stroke;
				return shape;
			}

			public static TVisualElement Background<TVisualElement>(this TVisualElement element, Brush backgroundBrush) where TVisualElement : VisualElement => element;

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