using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NullArgumentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NullArgumentCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// Nulls for the methods of a Shell and its items, also where .NET MAUI would convert the null, and nulls for a brush
[TestFixture]
public class NullArgumentConversionTests
{
	const string itemMessage = "'Items' doesn't allow a null item in 'items'. To add an item only sometimes, choose between two whole lists: isNew ? [first, second] : [first]. With no other item: isNew ? [item] : [].";

	const string valueMessage = "'{method}' doesn't allow null for '{parameter}'. Pass a value, or remove the call.";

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
	[TestCase("shellContent.MenuItems(flag ? new MenuItem() : {|#0:null|});", "MenuItems", "menuItems")]
	public async Task Argument_NullShellItem_ReportsError(string statement, string methodName = "Items", string parameterName = "items")
	{
		foreach (var nullable in new[] { "enable", "disable" })
		{
			// Arrange
			var test = CreateTest(CreateSource(statement, nullable), nullable);
			test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage(itemMessage.Replace("'Items'", $"'{methodName}'", StringComparison.Ordinal).Replace("'items'", $"'{parameterName}'", StringComparison.Ordinal)));

			// Act & Assert
			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}

	[TestCase("shell.CurrentItem({|#0:null|});", "CurrentItem", "currentItem")]
	[TestCase("shell.CurrentItem({|#0:(ShellContent)null|});", "CurrentItem", "currentItem")]
	[TestCase("tabBar.CurrentItem(flag ? tab : {|#0:null|});", "CurrentItem", "currentItem")]
	[TestCase("tab.CurrentItem({|#0:null|});", "CurrentItem", "currentItem")]
	[TestCase("tab.Route({|#0:null|});", "Route", "route")]
	[TestCase("shell.RegisterRoute<ContentPage>({|#0:null|});", "RegisterRoute", "route")]
	[TestCase("shellContent.ShellContentQueryParameter({|#0:null|}, 5);", "ShellContentQueryParameter", "name")]
	public async Task Argument_NullForAShellMethod_ReportsError(string statement, string methodName, string parameterName)
	{
		foreach (var nullable in new[] { "enable", "disable" })
		{
			// Arrange
			var test = CreateTest(CreateSource(statement, nullable), nullable);
			test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage(valueMessage.Replace("{method}", methodName, StringComparison.Ordinal).Replace("{parameter}", parameterName, StringComparison.Ordinal)));

			// Act & Assert
			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}

	[TestCase("tab.Icon(null);")]
	[TestCase("tab.Title(null);")]
	[TestCase("shellContent.Content(null);")]
	[TestCase("shellContent.ContentTemplate(null);")]
	[TestCase("shellContent.QueryParameters(null, flag ? new ShellContentQueryParameter() : null);")]
	[TestCase("shellContent.ShellContentQueryParameter(\"id\", null);")]
	[TestCase("page.ShellBackgroundColor(null).ShellTitleView(null);")]
	public async Task Argument_NullThatAShellMethodAllows_ReportsNothing(string statement)
	{
		foreach (var nullable in new[] { "enable", "disable" })
		{
			// Arrange
			var test = CreateTest(CreateSource(statement, nullable), nullable);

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
			var test = CreateTest(CreateSource(before, "disable").ReplaceLineEndings(lineEnding), "disable");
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
				void Build(Border border, Shell shell, TabBar tabBar, Tab tab, ShellContent shellContent, ContentPage page, bool flag)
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
}