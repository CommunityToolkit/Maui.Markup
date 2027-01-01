using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NullArgumentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NullArgumentCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class NullArgumentCodeFixTests
{
	[TestCase("var tabs = page.Title(\"a\").ItemTemplate([|null|]).IsEnabled(true);", "var tabs = page.Title(\"a\").IsEnabled(true);")]
	[TestCase("var tabs = page.ItemTemplate([|null|]!);", "var tabs = page;")]
	[TestCase("var tabs = new TabbedPage()\n\t.Title(\"a\")\n\t.ItemTemplate([|null|])\n\t.IsEnabled(true);", "var tabs = new TabbedPage()\n\t.Title(\"a\")\n\t.IsEnabled(true);")]
	[TestCase("var tabs = new TabbedPage()\n\t.Title(\"a\")\n\t.ItemTemplate([|(DataTemplate)null|]);", "var tabs = new TabbedPage()\n\t.Title(\"a\");")]
	[TestCase("page.Title(\"a\").ItemTemplate([|null|]);", "page.Title(\"a\");")]
	[TestCase("page.Title(\"a\");\npage.ItemTemplate([|null|]);\npage.IsEnabled(true);", "page.Title(\"a\");\npage.IsEnabled(true);")]
	public async Task Fix_Null_RemovesTheCall(string before, string after)
	{
		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NullOnThisInASubclass_RemovesTheWholeStatement()
	{
		// Arrange
		var before = NullArgumentSources.CreateSource("class Tabs : TabbedPage\n{\n\tpublic Tabs()\n\t{\n\t\tthis.ItemTemplate([|null|]);\n\t\tthis.IsEnabled(true);\n\t}\n}");
		var after = NullArgumentSources.CreateSource("class Tabs : TabbedPage\n{\n\tpublic Tabs()\n\t{\n\t\tthis.IsEnabled(true);\n\t}\n}");
		var test = new Test { TestCode = before, FixedCode = after };

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("var tabs = page.Title(\"a\").ItemTemplate(flag ? template : [|null|]).IsEnabled(true);", "var tabs = page.Title(\"a\").Invoke(multiPage => { if (flag) { multiPage.ItemTemplate(template); } }).IsEnabled(true);")]
	[TestCase("var tabs = new TabbedPage()\n\t.ItemTemplate(flag\n\t\t? template\n\t\t: [|null|])\n\t.Title(\"a\");", "var tabs = new TabbedPage()\n\t.Invoke(multiPage => { if (flag) { multiPage.ItemTemplate(template); } })\n\t.Title(\"a\");")]
	[TestCase("page.ItemTemplate((flag ? template : [|null|])!);", "page.Invoke(multiPage => { if (flag) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page?.ItemTemplate(flag ? template : [|null|]);", "page?.Invoke(multiPage => { if (flag) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(item is DataTemplate rows ? rows : [|null|]);", "page.Invoke(multiPage => { if (item is DataTemplate rows) { multiPage.ItemTemplate(rows); } });")]
	[TestCase("var multiPage = template; page.ItemTemplate(flag ? multiPage : [|null|]);", "var multiPage = template; page.Invoke(multiPage1 => { if (flag) { multiPage1.ItemTemplate(multiPage); } });")]
	[TestCase("var multiPage = new TabbedPage(); multiPage.ItemTemplate(flag ? template : [|null|]);", "var multiPage = new TabbedPage(); multiPage.Invoke(multiPage => { if (flag) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(flag ? [|null|] : template);", "page.Invoke(multiPage => { if (!flag) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(!flag ? [|null|] : template);", "page.Invoke(multiPage => { if (flag) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(item is null ? [|null|] : template);", "page.Invoke(multiPage => { if (item is not null) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(item == null ? [|null|] : template);", "page.Invoke(multiPage => { if (item != null) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(flag || kind > 1 ? [|null|] : template);", "page.Invoke(multiPage => { if (!(flag || kind > 1)) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(item != null ? [|null|] : template);", "page.Invoke(multiPage => { if (item == null) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(item is not null ? [|null|] : template);", "page.Invoke(multiPage => { if (item is null) { multiPage.ItemTemplate(template); } });")]
	[TestCase("page.ItemTemplate(item is Label ? [|null|] : template);", "page.Invoke(multiPage => { if (item is not Label) { multiPage.ItemTemplate(template); } });")]
	public async Task Fix_OneSideIsNull_MakesTheCallOnlyWithAValue(string before, string after)
	{
		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[TestCase("label.Behaviors(flag ? behavior : [|null|]);", "label.Behaviors(flag ? [behavior] : []);")]
	[TestCase("label.Behaviors(flag ? [|null|] : behavior);", "label.Behaviors(flag ? [] : [behavior]);")]
	[TestCase("label.Behaviors([flag ? behavior : [|null|]]);", "label.Behaviors(flag ? [behavior] : []);")]
	[TestCase("label.Behaviors((flag ? behavior : [|null|])!);", "label.Behaviors(flag ? [behavior] : []);")]
	[TestCase("label.Effects(flag ? effect : [|null|]);", "label.Effects(flag ? [effect] : []);")]
	[TestCase("label.FormattedText(flag ? span : [|null|]).Bold();", "label.FormattedText(flag ? [span] : []).Bold();")]
	[TestCase("labelStyle.Add(flag ? behavior : [|null|]);", "labelStyle.Add(flag ? [behavior] : []);")]
	[TestCase("labelStyle.Add(flag ? [|null|] : trigger);", "labelStyle.Add(flag ? [] : [trigger]);")]
	[TestCase("label.RemoveDynamicResources(flag ? Label.TextProperty : [|null|]);", "label.RemoveDynamicResources(flag ? [Label.TextProperty] : []);")]
	[TestCase("page?.Children(flag ? inbox : [|null|]);", "page?.Children(flag ? [inbox] : []);")]
	[TestCase("label.Behaviors(flag ? behavior : [|null|]).Effects(flag ? [|null|] : effect).FormattedText(flag ? span : [|null|]);", "label.Behaviors(flag ? [behavior] : []).Effects(flag ? [] : [effect]).FormattedText(flag ? [span] : []);")]
	[TestCase("label.FormattedText(flag\n\t? new Span\n\t{\n\t\tText = \"a\"\n\t}\n\t: [|null|]);", "label.FormattedText(flag\n\t? [new Span\n\t{\n\t\tText = \"a\"\n\t}]\n\t: []);")]
	[TestCase("label.FormattedText([flag\n\t? [|null|]\n\t: span]);", "label.FormattedText(flag\n\t? []\n\t: [span]);")]
	public async Task Fix_ConditionalItem_UsesAnEmptyList(string before, string after)
	{
		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[TestCase("label.Behaviors(behavior, flag ? behavior : [|null|]);", TestName = "OneItemOfSeveral")]
	[TestCase("label.Behaviors([behavior, flag ? behavior : [|null|]]);", TestName = "OneItemOfSeveralInBrackets")]
	[TestCase("label.Behaviors(flag ? behavior /* digits */ : [|null|]);", TestName = "CommentInTheList")]
	[TestCase("label.Behaviors(flag ? [behavior, [|null|]] : []);", TestName = "NullInAChosenList")]
	[TestCase("page.Children(new Page[] { [|null|] });", TestName = "ItemOfAnArray")]
	[TestCase("page.Children(new[] { flag ? inbox : [|null|] });", TestName = "ConditionalItemOfAnArray")]
	[TestCase("label.DynamicResource(Label.TextProperty, [|null|]);", TestName = "MoreArguments")]
	[TestCase("MultiPageExtensions.ItemTemplate(page, [|null|]);", TestName = "StaticCall")]
	[TestCase("page?.ItemTemplate([|null|]);", TestName = "NullConditionalAccess")]
	[TestCase("_ = new ToStringConverter([|null|]);", TestName = "Constructor")]
	[TestCase("page.ItemTemplate(kind switch { 1 => template, _ => [|null|] });", TestName = "Switch")]
	[TestCase("page.ItemTemplate(flag ? template : kind > 1 ? template : [|null|]);", TestName = "NestedCondition")]
	[TestCase("page.ItemTemplate(flag ? [|null|] : kind > 1 ? template : [|null|]);", TestName = "NestedConditionAfterNull")]
	[TestCase("page.Title(\"a\")\n\t// No template yet\n\t.ItemTemplate([|null|]);", TestName = "CommentAbove")]
	[TestCase("page.Title(\"a\")\n\t.ItemTemplate([|null|]) // later\n\t.IsEnabled(true);", TestName = "CommentBehind")]
	[TestCase("page.ItemTemplate(flag ? template /* rows */ : [|null|]);", TestName = "CommentInTheCondition")]
	[TestCase("page.Title(\"a\")\n#if DEBUG\n\t.IsEnabled(true)\n#endif\n\t.ItemTemplate([|null|]);", TestName = "Directive")]
	[TestCase("Action reset = () => page.ItemTemplate([|null|]);", TestName = "ActionLambda")]
	[TestCase("if (flag)\n\tpage.ItemTemplate([|null|]);", TestName = "IfWithoutBraces")]
	[TestCase("if (flag)\n\tpage.ItemTemplate([|null|]);\npage.IsEnabled(true);", TestName = "IfWithoutBracesBeforeAnotherStatement")]
	[TestCase("page.ItemTemplate(int.TryParse(\"1\", out var number) ? template : [|null|]).Opacity(number);", TestName = "VariableUsedLater")]
	public async Task Fix_WouldLoseCodeOrNotCompile_OffersNothing(string statement)
	{
		// Arrange
		var source = NullArgumentSources.CreateStatementSource(statement);

		// Act & Assert
		await VerifyNoCodeFixAsync(source);
	}

	// The error for the null is gone after a fix, so it must not make room for one that the fix adds
	[TestCase("if (flag)\n\tpage.ItemTemplate([|null|]);", TestName = "IfWithoutBracesWithNullableErrors")]
	[TestCase("page.ItemTemplate(int.TryParse(\"1\", out var number) ? template : [|null|]).Opacity(number);", TestName = "VariableUsedLaterWithNullableErrors")]
	public async Task Fix_NullableWarningsAsErrors_OffersNothingThatWouldNotCompile(string statement)
	{
		// Arrange
		var source = NullArgumentSources.CreateStatementSource(statement, "enable");
		var test = new Test
		{
			TestCode = source,
			FixedCode = source,
			// The null is a compiler error here too, which the test markup doesn't list
			CompilerDiagnostics = CompilerDiagnostics.None
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[Test]
	public async Task Fix_AwaitInTheCondition_OffersNothing()
	{
		// Arrange
		var source = NullArgumentSources.CreateSource("async Task Build(TabbedPage page, DataTemplate template, Task<bool> isWide) => page.ItemTemplate(await isWide ? template : [|null|]);");

		// Act & Assert
		await VerifyNoCodeFixAsync(source);
	}

	[Test]
	public async Task Fix_NullableEnabled_LeavesNoCompilerWarning()
	{
		// Arrange
		const string before =
			"""
			#nullable enable
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class App
			{
				TabbedPage Build(DataTemplate? template) => new TabbedPage()
					.ItemTemplate(template is null ? [|null|] : template);
			}
			""";
		const string after =
			"""
			#nullable enable
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class App
			{
				TabbedPage Build(DataTemplate? template) => new TabbedPage()
					.Invoke(multiPage => { if (template is not null) { multiPage.ItemTemplate(template); } });
			}
			""";

		// Act & Assert
		var test = new Test
		{
			TestState = { Sources = { before }, ExpectedDiagnostics = { DiagnosticResult.CompilerError("CS8604").WithSpan(8, 17, 8, 51) } },
			FixedState = { Sources = { after }, InheritanceMode = StateInheritanceMode.Explicit }
		};
		test.FixedState.AdditionalReferences.AddRange(test.TestState.AdditionalReferences);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	// An app for two platforms has each file in two projects. Where their fixed texts differ, Roslyn writes conflict markers into the file.
	[Test]
	public async Task FixAll_SeveralCallsInOneChainOnTwoPlatforms_FixesAllWithoutConflict()
	{
		// Arrange
		const string fileName = "App.cs";
		const string code =
			"""
			#nullable disable
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class App
			{
				object Build(Page inbox) => new TabbedPage()
					.ItemTemplate(null)
					.CurrentPage(null)
			#if ANDROID
					.IsEnabled(true)
			#endif
					.Children(inbox, new TabbedPage().ItemTemplate(null).Title("Topics"))
					.CurrentPage(null);
			}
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
		await ObjectInitializerWorkspace.FixAllAsync(workspace, new NullArgumentAnalyzer(), new NullArgumentCodeFixProvider(), NullArgumentCodeFixProvider.RemoveCallEquivalenceKey);

		// Assert
		var fixedTexts = await Task.WhenAll(workspace.CurrentSolution.Projects.Select(static async project => (await project.Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString()));
		Assert.That(fixedTexts, Has.Length.EqualTo(2).And.All.EqualTo(
			"""
			#nullable disable
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class App
			{
				object Build(Page inbox) => new TabbedPage()
			#if ANDROID
					.IsEnabled(true)
			#endif
					.Children(inbox, new TabbedPage().Title("Topics"));
			}
			"""));
	}

	static async Task VerifyFixAsync(string before, string after)
	{
		foreach (var lineEnding in new[] { "\n", "\r\n" })
		{
			var test = new Test
			{
				TestCode = NullArgumentSources.CreateStatementSource(before).ReplaceLineEndings(lineEnding),
				FixedCode = NullArgumentSources.CreateStatementSource(after).ReplaceLineEndings(lineEnding)
			};

			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}
}