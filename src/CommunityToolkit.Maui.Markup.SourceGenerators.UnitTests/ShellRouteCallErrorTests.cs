using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class ShellRouteCallErrorTests
{
	// .NET MAUI's Shell reads a route from a Shell item only, so on anything else the call would do nothing
	[TestCase("this.Route(\"home\");", TestName = "Page in its own code")]
	[TestCase("new ContentPage().Route(\"home\");", TestName = "Page")]
	[TestCase("new Shell().Route(\"home\");", TestName = "Shell")]
	[TestCase("new Label().Route(\"home\");", TestName = "Control")]
	[TestCase("new MenuItem().Route(\"home\");", TestName = "Menu item")]
	[TestCase("new NavigationTile().Route(\"home\");", TestName = "Control with a Route property of its own")]
	public void Call_OnSomethingThatIsNotAShellItem_DoesNotCompile(string call)
	{
		// Arrange
		var page = GeneratorTestHost.Parse($$"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class NavigationTile : ContentView
			{
				public string Route { get; set; } = "";
			}

			class HomePage : ContentPage
			{
				void Build()
				{
					{{call}}
				}
			}
			""", "HomePage.cs");

		// Act
		var errors = GeneratorTestHost.CreateCompilation("App", [page]).GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(static diagnostic => diagnostic.Id);

		// Assert
		Assert.That(errors, Is.EqualTo(new[] { "CS0311" }));
	}
}
