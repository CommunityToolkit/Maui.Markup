using Microsoft.CodeAnalysis;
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
}