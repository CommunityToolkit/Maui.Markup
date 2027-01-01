using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class ObjectInitializerAnalyzerTests
{
	// A Warning would stop the build of every app that treats warnings as errors, so it waits for the .NET 12 release.
	[Test]
	public void SupportedDiagnostics_ObjectInitializer_AreInfoAndOnByDefault()
	{
		// Act
		var diagnostics = new ObjectInitializerAnalyzer().SupportedDiagnostics;

		// Assert
		Assert.That(diagnostics, Has.Length.EqualTo(2));
		Assert.Multiple(() =>
		{
			foreach (var diagnostic in diagnostics)
			{
				Assert.That(diagnostic.Id, Is.EqualTo("MCTM007"));
				Assert.That(diagnostic.DefaultSeverity, Is.EqualTo(DiagnosticSeverity.Info));
				Assert.That(diagnostic.Category, Is.EqualTo("Usage"));
				Assert.That(diagnostic.IsEnabledByDefault, Is.True);
				Assert.That(diagnostic.HelpLinkUri, Is.EqualTo("https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#mctm007"));
			}
		});
	}

	// The benchmark runs this one
	[Test]
	public async Task Analyze_PageWithManyObjectInitializers_ReportsThoseItCanConvert()
	{
		// Arrange
		var sections = string.Concat(Enumerable.Range(0, 25).Select(static index =>
			$$"""

				View CreateSection{{index}}() => [|new Border|]
				{
					Padding = 12,
					Content = [|new VerticalStackLayout|]
					{
						Spacing = 8,
						Children =
						{
							[|new Label|] { Text = "Name", FontSize = 16, TextColor = Colors.Black },
							[|new Entry|] { Keyboard = Keyboard.Text, Placeholder = "Enter a name" },
							[|new Grid|]
							{
								ColumnSpacing = 4,
								Children =
								{
									[|new Image|] { HeightRequest = 24, WidthRequest = 24 },
									[|new Button|] { Text = "Save", HorizontalOptions = LayoutOptions.End }
								}
							}
						}
					}
				};

			"""));
		var test = new CSharpCodeFixVerifier<ObjectInitializerAnalyzer, EmptyCodeFixProvider>.Test
		{
			TestCode = $$"""
				using CommunityToolkit.Maui.Markup;
				using Microsoft.Maui;
				using Microsoft.Maui.Controls;
				using Microsoft.Maui.Graphics;

				class SettingsPage : ContentPage
				{
				{{sections}}
				}
				""",
			MarkupOptions = MarkupOptions.UseFirstDescriptor
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}