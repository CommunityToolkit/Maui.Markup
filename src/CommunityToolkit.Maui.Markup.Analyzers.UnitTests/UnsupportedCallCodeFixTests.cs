using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ShellCallSources;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.UnsupportedCallSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class UnsupportedCallCodeFixTests
{
	static readonly TestCaseData[] fixes =
	[
		// A statement
		new("datePicker.{|MCTM022:IsOpen|}(true);", "if (!OperatingSystem.IsMacCatalyst())\n{\n\tdatePicker.IsOpen(true);\n}"),
		new("this.timePicker.{|MCTM022:IsOpen|}(shouldOpen);", "if (!OperatingSystem.IsMacCatalyst())\n{\n\tthis.timePicker.IsOpen(shouldOpen);\n}"),
		new("picker.{|MCTM022:IsOpen|}(false);", "if (!OperatingSystem.IsMacCatalyst())\n{\n\tpicker.IsOpen(false);\n}"),
		// A lambda that returns nothing
		new("new Button().OnClicked((_, _) => datePicker.{|MCTM022:IsOpen|}(true));", "new Button().OnClicked((_, _) => { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); } });"),
		new("new Button().OnClicked(async (_, _) => this.datePicker.{|MCTM022:IsOpen|}(await GetIsOpen()));", "new Button().OnClicked(async (_, _) => { if (!OperatingSystem.IsMacCatalyst()) { this.datePicker.IsOpen(await GetIsOpen()); } });"),
		// A lambda that returns a value, and a chain
		new("Func<DatePicker> open = () => datePicker.{|MCTM022:IsOpen|}(true);", "Func<DatePicker> open = () => datePicker.Invoke(datePicker => { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); } });"),
		new("new TimePicker().{|MCTM022:IsOpen|}(true).Format(\"t\");", "new TimePicker().Invoke(timePicker => { if (!OperatingSystem.IsMacCatalyst()) { timePicker.IsOpen(true); } }).Format(\"t\");"),
		new("new DatePicker().{|MCTM022:IsOpen|}(shouldOpen);", "new DatePicker().Invoke(datePicker => { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(shouldOpen); } });")
	];

	[TestCaseSource(nameof(fixes))]
	public async Task Fix_InALibrary_WritesCodeThatNoBuildReports(string code, string fixedCode)
	{
		// Act & Assert
		await VerifyFixAsync(CreatePage(code), CreatePage(fixedCode), null);
		await VerifyFixAsync(CreatePage(code), CreatePage(fixedCode), "MACCATALYST");
		foreach (var symbol in PlatformSymbols)
		{
			await UnsupportedCallSources.VerifyAsync(CreatePage(fixedCode), symbol);
		}
	}

	[TestCase("if (OperatingSystem.IsMacCatalyst()) { datePicker.{|MCTM022:IsOpen|}(true); }", null)]
	[TestCase("#if MACCATALYST\ndatePicker.{|MCTM022:IsOpen|}(true);\n#endif", "MACCATALYST")]
	public async Task Fix_CodeForMacCatalystOnly_IsNotOffered(string code, string? symbol)
	{
		// Act & Assert
		await VerifyFixAsync(CreatePage(code), CreatePage(code), symbol);
	}

	[Test]
	public async Task FixAll_AppForFourPlatforms_ChangesEveryProjectTheSameWay()
	{
		// Arrange
		var code = """
			using System;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class BookingPage : ContentPage
			{
				public BookingPage()
				{
					var datePicker = new DatePicker();
					datePicker.IsOpen(true);
					this.Content(new VerticalStackLayout
					{
						new Button().OnClicked((_, _) => datePicker.IsOpen(true)),
						new TimePicker().IsOpen(true),
						new Picker().IsOpen(false).IsEnabled(true)
					});
				}
			}
			""".ReplaceLineEndings("\n");
		var fixedCode = code
			.Replace("		datePicker.IsOpen(true);\n", "		if (!OperatingSystem.IsMacCatalyst())\n		{\n			datePicker.IsOpen(true);\n		}\n", StringComparison.Ordinal)
			.Replace("=> datePicker.IsOpen(true))", "=> { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); } })", StringComparison.Ordinal)
			.Replace("new TimePicker().IsOpen(true)", "new TimePicker().Invoke(timePicker => { if (!OperatingSystem.IsMacCatalyst()) { timePicker.IsOpen(true); } })", StringComparison.Ordinal)
			.Replace("new Picker().IsOpen(false)", "new Picker().Invoke(picker => { if (!OperatingSystem.IsMacCatalyst()) { picker.IsOpen(false); } })", StringComparison.Ordinal);
		using var workspace = new AdhocWorkspace();
		var solution = workspace.CurrentSolution;
		foreach (var symbol in PlatformSymbols.OfType<string>())
		{
			var project = await ObjectInitializerWorkspace.CreateProjectInfo($"App {symbol}", symbol);
			solution = solution.AddProject(project).AddDocument(DocumentId.CreateNewId(project.Id), "BookingPage.cs", SourceText.From(code), filePath: "BookingPage.cs");
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);

		// Act
		await FixAllRunner.FixAllAsync(workspace, UnsupportedCallCodeFixProvider.LimitCallEquivalenceKey, new UnsupportedCallCodeFixProvider(), new UnsupportedCallAnalyzer());

		// Assert
		using (Assert.EnterMultipleScope())
		{
			foreach (var project in workspace.CurrentSolution.Projects)
			{
				var text = await project.Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken);
				Assert.That(text.ToString(), Is.EqualTo(fixedCode), project.Name);
			}
		}
	}
}