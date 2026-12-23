using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Runs MCTM007 and its fix over a snippet that uses MAUI and Markup. <c>[|new Label|]</c> marks an expected result.</summary>
static class ObjectInitializerVerifier
{
	const string usings =
		"""
		#nullable enable
		using System;
		using System.Collections.Generic;
		using System.Linq;
		using System.Threading.Tasks;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Controls.Shapes;
		using Microsoft.Maui.Graphics;
		using Microsoft.Maui.Layouts;
		using static CommunityToolkit.Maui.Markup.GridRowsColumns;


		""";

	/// <summary>Verifies the fix with both line endings, one result at a time and with Fix All in a document, a project and a solution.</summary>
	public static async Task VerifyFixAsync(string before, string after, Func<string, string>? editSource = null)
	{
		foreach (var lineEnding in new[] { "\n", "\r\n" })
		{
			var test = CreateTest(before.ReplaceLineEndings(lineEnding), after.ReplaceLineEndings(lineEnding), lineEnding, editSource);
			test.NumberOfFixAllIterations = 1;

			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}

	public static async Task VerifyNoDiagnosticAsync(string code, Func<string, string>? editSource = null, Action<CSharpCodeFixVerifier<ObjectInitializerAnalyzer, ObjectInitializerCodeFixProvider>.Test>? configure = null)
	{
		var source = usings.ReplaceLineEndings("\n") + code.ReplaceLineEndings("\n");
		source = editSource?.Invoke(source) ?? source;

		var test = new CSharpCodeFixVerifier<ObjectInitializerAnalyzer, ObjectInitializerCodeFixProvider>.Test
		{
			TestCode = source,
			FixedCode = source
		};
		configure?.Invoke(test);

		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	static CSharpCodeFixVerifier<ObjectInitializerAnalyzer, ObjectInitializerCodeFixProvider>.Test CreateTest(string before, string after, string lineEnding, Func<string, string>? editSource)
	{
		var header = usings.ReplaceLineEndings(lineEnding);
		header = editSource?.Invoke(header) ?? header;

		return new()
		{
			TestCode = header + before,
			FixedCode = header + after,
			MarkupOptions = MarkupOptions.UseFirstDescriptor
		};
	}
}