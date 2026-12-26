using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class RadioButtonGroupCallErrorTests
{
	// .NET MAUI throws ArgumentNullException when a group is set on a view that isn't a layout
	[TestCase("new ContentView().RadioButtonGroupName(\"size\");")]
	[TestCase("new Border().RadioButtonGroupSelectedValue(1);")]
	public void Call_OnAViewThatIsNotALayout_DoesNotCompile(string call)
	{
		// Arrange
		var page = GeneratorTestHost.Parse($$"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class OrderPage : ContentPage
			{
				void Build()
				{
					{{call}}
				}
			}
			""", "OrderPage.cs");

		// Act
		var errors = GeneratorTestHost.CreateCompilation("App", [page]).GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(static diagnostic => diagnostic.Id);

		// Assert
		Assert.That(errors, Is.EqualTo(new[] { "CS0311" }));
	}
}