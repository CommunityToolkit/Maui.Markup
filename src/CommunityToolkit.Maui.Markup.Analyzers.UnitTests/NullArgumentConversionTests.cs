using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NullArgumentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NullArgumentCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// What a parameter's type doesn't show: .NET MAUI's conversions from a null item of a Shell
[TestFixture]
public class NullArgumentConversionTests
{
	const string itemMessage = "'Items' doesn't allow a null item in 'items'. To add an item only sometimes, choose between two whole lists: isNew ? [first, second] : [first]. With no other item: isNew ? [item] : [].";

	[Test]
	public async Task Argument_NullColorForABrush_ReportsNothing()
	{
		foreach (var nullable in new[] { "enable", "disable" })
		{
			// Arrange
			var test = CreateTest(CreateSource("border.Stroke(flag ? Colors.Red : null);", nullable), nullable);

			// Act & Assert
			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}

	[TestCase("shell.Items(flag ? new ShellContent() : {|#0:null|});")]
	[TestCase("shell.Items(flag ? page : {|#0:null|});")]
	[TestCase("shell.Items(flag ? new Tab() : {|#0:null|});")]
	[TestCase("shell.Items(flag ? new FlyoutItem() : {|#0:null|});")]
	[TestCase("shell.Items(flag ? new MenuItem() : {|#0:null|});")]
	[TestCase("shell.Items(new ShellContent(), flag ? new ShellContent() : {|#0:null|});")]
	[TestCase("shell.Items({|#0:(ShellContent)null|});")]
	[TestCase("shell.Items({|#0:(MenuItem)null|});")]
	[TestCase("tabBar.Items(flag ? new ShellContent() : {|#0:null|});")]
	[TestCase("tabBar.Items(flag ? page : {|#0:null|});")]
	[TestCase("tab.Items(flag ? page : {|#0:null|});")]
	public async Task Argument_NullShellItemThatMauiWouldConvert_ReportsError(string statement)
	{
		foreach (var nullable in new[] { "enable", "disable" })
		{
			// Arrange
			var test = await CreateShellTest(CreateSource(statement, nullable), nullable);
			test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage(itemMessage));

			// Act & Assert
			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}

	[TestCase("shell.Items(flag ? new ShellContent() : [|null|]);", "shell.Items(flag ? [new ShellContent()] : []);")]
	[TestCase("shell.Items(flag ? [|null|] : page);", "shell.Items(flag ? [] : [page]);")]
	[TestCase("var same = shell.Items({|#0:(ShellContent)null|});", "var same = shell;")]
	public async Task Fix_NullShellItem_ChoosesBetweenListsOrRemovesTheCall(string before, string after)
	{
		foreach (var lineEnding in new[] { "\n", "\r\n" })
		{
			// Arrange
			var test = await CreateShellTest(CreateSource(before, "disable").ReplaceLineEndings(lineEnding), "disable");
			test.FixedCode = CreateSource(after, "disable").ReplaceLineEndings(lineEnding);
			// `[|code|]` alone means the first message, and an item of a list has another one
			if (before.Contains("{|#0:", StringComparison.Ordinal))
			{
				test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage(itemMessage));
			}

			// Act & Assert
			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}

	[TestCase("new TabBar { Items = { flag ? new ShellContent() : null } }")]
	[TestCase("new Shell { Items = { (MenuItem)null } }")]
	public async Task ObjectInitializer_WithANullShellItem_StaysAnInitializer(string creation)
	{
		// Arrange
		var source = CreateInitializerSource(creation);
		var test = new CSharpCodeFixVerifier<ObjectInitializerAnalyzer, ObjectInitializerCodeFixProvider>.Test { TestCode = source, FixedCode = source };
		await NullArgumentStandInAssembly.TakeMarkupsPlace(test, TestContext.CurrentContext.CancellationToken);

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("[|new Border|] { Stroke = flag ? Brush.Red : null }", "new Border().Stroke(flag ? Brush.Red : null)")]
	[TestCase("[|new Border|] { Stroke = flag ? Colors.Red : null }", "new Border().Stroke(flag ? Colors.Red : null)")]
	[TestCase("[|new Shadow|] { Brush = accent is null ? null : Brush.Red }", "new Shadow().Brush(accent is null ? null : Brush.Red)")]
	public async Task ObjectInitializer_WithBrushes_BecomesACall(string before, string after)
	{
		// Arrange
		var test = new CSharpCodeFixVerifier<ObjectInitializerAnalyzer, ObjectInitializerCodeFixProvider>.Test
		{
			TestCode = CreateInitializerSource(before),
			FixedCode = CreateInitializerSource(after),
			MarkupOptions = MarkupOptions.UseFirstDescriptor
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	static string CreateInitializerSource(string creation)
		=> $$"""
			#nullable disable
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			using Microsoft.Maui.Graphics;

			class App
			{
				object Build(bool flag, Color accent) => {{creation}};
			}
			""";

	static string CreateSource(string statement, string nullable)
		=> $$"""
			#nullable {{nullable}}
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			using Microsoft.Maui.Graphics;

			class App
			{
				void Build(Border border, Shell shell, TabBar tabBar, Tab tab, ContentPage page, bool flag)
				{
					{{statement}}
				}
			}
			""".ReplaceLineEndings("\n");

	static Test CreateTest(string source, string nullable) => new()
	{
		TestCode = source,
		// The compiler's own nullable warnings would be in the way, and the same code runs with "disable", which shows any other compiler error
		CompilerDiagnostics = nullable is "enable" ? CompilerDiagnostics.None : CompilerDiagnostics.Errors
	};

	// Markup has no Items method for a Shell yet
	static async Task<Test> CreateShellTest(string source, string nullable)
	{
		var test = CreateTest(source, nullable);
		await NullArgumentStandInAssembly.TakeMarkupsPlace(test, TestContext.CurrentContext.CancellationToken);

		return test;
	}
}