using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TextMethodCompileErrorTests
{
	// CS1061 and CS1929: no such method for the type. CS0311: the type doesn't meet the constraint. CS0121: ambiguous.
	[TestCase("new Picker().Underline();", "CS0311", "CS1061", "CS1929")]
	[TestCase("new Picker().Uppercase();", "CS0311", "CS1061", "CS1929")]
	[TestCase("new ToolbarItem().FontFamily(\"x\");", "CS0311", "CS1061", "CS1929")]
	[TestCase("new Button().Hyperlink(new System.Uri(\"https://example.com/\"));", "CS0311", "CS1061", "CS1929")]
	[TestCase("new Span().Style(null);", "CS0121")]
	public void Call_UnsupportedByTheType_DoesNotCompile(string statement, params string[] expectedIds)
	{
		// Arrange
		var source = GeneratorTestHost.Parse($$"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			static class Calls { static void Call() { {{statement}} } }
			""", "Calls.cs");

		// Act
		var errors = GeneratorTestHost.CreateCompilation("App", [source]).GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).ToList();

		// Assert
		Assert.That(errors.Select(static error => error.Id).ToList(), Has.Count.EqualTo(1).And.All.AnyOf(expectedIds));
	}
}