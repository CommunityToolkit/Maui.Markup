using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// The alignment methods of an app's own ITextAlignment classes, which every app already has and which must not change
[TestFixture]
class AppTextAlignmentTests
{
	[TestCase("PublicAppControl", "public class PublicAppControl", "")]
	[TestCase("InternalAppControl", "class InternalAppControl", "")]
	[TestCase("GenericAppControl", "public class GenericAppControl<TItem, TValue>", " where TItem : class where TValue : struct")]
	public void AppControl_KeepsTheAlignmentMethodsOf9_0_0(string className, string declaration, string constraints)
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			{{declaration}} : View, ITextAlignment{{constraints}}
			{
				public TextAlignment HorizontalTextAlignment { get; set; }

				public TextAlignment VerticalTextAlignment { get; set; }
			}
			""");

		// Act
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		AppModeHost.AssertNoErrors(output);
		var generated = result.Results.SelectMany(static generatorResult => generatorResult.GeneratedSources)
			.Single(file => file.HintName == $"{className}TextAlignmentExtensions.g.cs");

		// The template is a raw string literal, so a checkout with CRLF line ends emits CRLF
		Snapshot.AssertMatches($"TextAlignment/{className}.txt", generated.SourceText.ToString().Replace("\r\n", "\n"));
	}

	[TestCase("", "", TestName = "AppControl_NoNamespace_GetsAlignmentMethodsThatCompile")]
	[TestCase("namespace Maui.Demo {", "}", TestName = "AppControl_NamespaceThatStartsWithMaui_GetsAlignmentMethodsThatCompile")]
	[TestCase("public class Outer {", "}", TestName = "AppControl_NestedInAClass_GetsAlignmentMethodsThatCompile")]
	public void AppControl_GetsAlignmentMethodsThatCompile(string containerStart, string containerEnd)
	{
		// Arrange
		var source = AppModeHost.Usings +
			$$"""
			{{containerStart}}
			public class AppControl : View, ITextAlignment
			{
				public TextAlignment HorizontalTextAlignment { get; set; }

				public TextAlignment VerticalTextAlignment { get; set; }
			}

			static class Calls
			{
				static AppControl Align(AppControl control) => control.TextCenter();
			}
			{{containerEnd}}
			""";

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		AppModeHost.AssertNoErrors(output);
	}
}