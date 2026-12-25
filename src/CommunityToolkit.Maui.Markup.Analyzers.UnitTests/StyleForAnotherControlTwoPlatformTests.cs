using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class StyleForAnotherControlTwoPlatformTests
{
	[Test]
	public async Task FixAll_TypeNameNeedsNamespaceOnOnePlatform_WritesItOnBoth()
	{
		// Arrange
		const string fileName = "AppStyles.cs";
		const string labelStyle = "\tpublic static Style LabelStyle { get; } = new Style<Label>((Label.FontSizeProperty, 12d), (Label.MaxLinesProperty, 2));\n";
		const string buttonStyle = "\tpublic static Style ButtonStyle { get; } = new Style<Microsoft.Maui.Controls.Button>((Microsoft.Maui.Controls.Button.FontSizeProperty, 12d));\n";
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			#if ANDROID
			using Android.Widget;
			#endif
			static class AppStyles
			{

			""" + labelStyle + """
			}
			class MainPage : ContentPage
			{
				Microsoft.Maui.Controls.Button saveButton = new Microsoft.Maui.Controls.Button().Style(AppStyles.LabelStyle);
			}
			#if ANDROID
			namespace Android.Widget { class Button; }
			#endif
			""";
		using var workspace = new AdhocWorkspace();
		var solution = workspace.CurrentSolution;
		foreach (var platform in new[] { "ANDROID", "MACCATALYST" })
		{
			var projectInfo = await ObjectInitializerWorkspace.CreateProjectInfo($"App({platform})", platform);
			solution = solution.AddProject(projectInfo).AddDocument(DocumentId.CreateNewId(projectInfo.Id), fileName, SourceText.From(code), filePath: fileName);
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace, new StyleForAnotherControlAnalyzer(), new StyleForAnotherControlCodeFixProvider(), StyleForAnotherControlCodeFixProvider.EquivalenceKeyPrefix + "global::Microsoft.Maui.Controls.Button_AppStyles.LabelStyle");

		// Assert
		var fixedTexts = await Task.WhenAll(workspace.CurrentSolution.Projects.Select(static async project => (await project.Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString()));
		Assert.That(fixedTexts, Has.Length.EqualTo(2).And.All.EqualTo(code.Replace(labelStyle, labelStyle + buttonStyle, StringComparison.Ordinal).Replace("AppStyles.LabelStyle", "AppStyles.ButtonStyle", StringComparison.Ordinal)));
	}
}