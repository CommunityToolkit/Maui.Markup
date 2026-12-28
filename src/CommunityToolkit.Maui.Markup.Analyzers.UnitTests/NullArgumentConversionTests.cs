using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.NullArgumentAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.NullArgumentCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// What a parameter's type doesn't show: .NET MAUI's conversions from a null Color, and from a null item of a Shell
[TestFixture]
public class NullArgumentConversionTests
{
	const string borderMessage = "A null Color for 'Stroke' crashes the app on Windows, because .NET MAUI makes a brush without a color from it. Choose between brushes: isActive ? Brush.Red : null.";
	const string shadowMessage = "A null Color for 'Brush' crashes the app on Android, because .NET MAUI makes a brush without a color from it. Choose between brushes: isActive ? Brush.Red : null.";
	const string itemMessage = "'Items' doesn't allow a null item in 'items'. To add an item only sometimes, choose between two lists: isNew ? [item] : [].";

	[TestCase("border.Stroke(flag ? Colors.Red : {|#0:null|});", borderMessage)]
	[TestCase("border.Stroke(flag ? {|#0:null|} : Colors.Red);", borderMessage)]
	[TestCase("border.Stroke((flag ? Colors.Red : {|#0:null|})!);", borderMessage)]
	[TestCase("border.Stroke({|#0:(Color)null|});", borderMessage)]
	[TestCase("border.Stroke({|#0:default(Color)|});", borderMessage)]
	[TestCase("border.Stroke(flag ? Brush.Red : {|#0:(Color)null|});", borderMessage)]
	[TestCase("border.Stroke(kind switch { 1 => Colors.Red, _ => {|#0:null|} });", borderMessage)]
	[TestCase("border.Stroke(flag ? Colors.Red : {|#0:null|}, Colors.Blue);", borderMessage)]
	[TestCase("border.Stroke(Brush.Red, flag ? Colors.Red : {|#0:null|});", borderMessage)]
	[TestCase("BorderExtensions.Stroke(border, flag ? Colors.Red : {|#0:null|});", borderMessage)]
	[TestCase("shadow.Brush(flag ? Colors.Red : {|#0:null|});", shadowMessage)]
	[TestCase("shadow.Brush(flag ? {|#0:null|} : accent);", shadowMessage)]
	[TestCase("shadow.Brush(flag ? accent : {|#0:null|}, Colors.Blue);", shadowMessage)]
	[TestCase("shadow.Brush(Colors.Blue, flag ? accent : {|#0:null|});", shadowMessage)]
	public async Task Argument_NullColorThatCrashes_ReportsError(string statement, string message)
	{
		foreach (var nullable in new[] { "enable", "disable" })
		{
			// Arrange
			var test = CreateTest(CreateSource(statement, nullable), nullable);
			test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage(message));

			// Act & Assert
			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
	}

	[TestCase("border.Stroke(null);")]
	[TestCase("border.Stroke((Brush)null);")]
	[TestCase("border.Stroke(flag ? Brush.Red : null);")]
	[TestCase("shadow.Brush(flag ? new SolidColorBrush(accent) : null);")]
	[TestCase("border.Stroke(Colors.Red);")]
	[TestCase("border.Stroke(flag ? Colors.Red : accent, Colors.Blue);")]
	[TestCase("Color none = null; border.Stroke(none);")]
	[TestCase("border.Stroke((SolidPaint)null);")]
	[TestCase("border.Background(flag ? Colors.Red : null);")]
	[TestCase("border.Stroke((GlowBrush)(flag ? Colors.Red : null));")]
	[TestCase("shape.Stroke(flag ? Colors.Red : null);")]
	[TestCase("shape.Background((SolidPaint)null);")]
	[TestCase("shadow.Own(flag ? Colors.Red : null);")]
	public async Task Argument_NullThatIsHarmlessOrNotWritten_ReportsNothing(string statement)
	{
		foreach (var nullable in new[] { "enable", "disable" })
		{
			// Arrange
			var test = CreateTest(CreateSource(statement, nullable), nullable);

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

	[TestCase("border.Stroke(flag ? Colors.Red : [|null|]);", "border.Stroke(flag ? Brush.Red : null);")]
	[TestCase("border.Stroke(flag ? [|null|] : Colors.Red);", "border.Stroke(flag ? null : Brush.Red);")]
	[TestCase("shadow.Brush(flag ? accent : [|null|]);", "shadow.Brush(flag ? new SolidColorBrush(accent) : null);")]
	[TestCase("border.Stroke((flag ? Colors.Red : [|null|])!);", "border.Stroke(flag ? Brush.Red : null);")]
	[TestCase("border.Stroke(flag ? Colors.Red : [|(Color)null|]);", "border.Stroke(flag ? Brush.Red : null);")]
	[TestCase("border.Stroke(flag\n\t? Colors.Red\n\t: [|null|]).ToString();", "border.Stroke(flag\n\t? Brush.Red\n\t: null).ToString();")]
	[TestCase("border.Stroke(flag ? Colors.Red : [|null|], flag ? [|null|] : accent);", "border.Stroke(flag ? Brush.Red : null, flag ? null : new SolidColorBrush(accent));")]
	[TestCase("BorderExtensions.Stroke(border, flag ? Colors.Red : [|null|]);", "BorderExtensions.Stroke(border, flag ? Brush.Red : null);")]
	// The app's own Red can be another color than Brush.Red
	[TestCase("border.Stroke(flag ? AppColors.Red : [|null|]);", "border.Stroke(flag ? new SolidColorBrush(AppColors.Red) : null);")]
	public async Task Fix_NullColor_ChoosesBetweenBrushes(string before, string after)
	{
		foreach (var lineEnding in new[] { "\n", "\r\n" })
		{
			// Arrange
			var test = CreateTest(CreateSource(before, "disable").ReplaceLineEndings(lineEnding), "disable");
			test.FixedCode = CreateSource(after, "disable").ReplaceLineEndings(lineEnding);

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

	[Test]
	public async Task FixAll_NullColorsInSeveralCalls_UsesBrushesInAll()
	{
		// Arrange
		var test = CreateTest(CreateSource("border.Stroke(flag ? Colors.Red : [|null|]);\n\t\tshadow.Brush(flag ? [|null|] : accent);", "disable"), "disable");
		test.FixedCode = CreateSource("border.Stroke(flag ? Brush.Red : null);\n\t\tshadow.Brush(flag ? null : new SolidColorBrush(accent));", "disable");
		test.CodeActionEquivalenceKey = NullArgumentCodeFixProvider.UseBrushEquivalenceKey;
		test.NumberOfFixAllIterations = 1;

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("border.Stroke([|(Color)null|]);", TestName = "BareNull")]
	[TestCase("Color? maybe = flag ? accent : null; border.Stroke(flag ? maybe : [|null|]);", TestName = "ColorThatCanBeNull")]
	[TestCase("border.Stroke(kind switch { 1 => Colors.Red, _ => [|null|] });", TestName = "Switch")]
	[TestCase("border.Stroke(flag ? kind > 1 ? accent : Colors.Red : [|null|]);", TestName = "NestedCondition")]
	[TestCase("border.Stroke(flag ? kind > 1 ? accent : [|null|] : Colors.Red);", TestName = "NullInANestedCondition")]
	[TestCase("border.Stroke(flag ? Colors.Red : /* no line */ [|null|]);", TestName = "Comment")]
	public async Task Fix_Color_OffersNothing(string statement)
	{
		// Arrange
		var source = CreateSource(statement, "enable");
		var test = CreateTest(source, "enable");
		test.FixedCode = source;

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[Test]
	public async Task Fix_PageWithItsOwnBrushMember_OffersNothing()
	{
		// Arrange
		var source = CreateSource("border.Stroke(flag ? Colors.Red : [|null|]);", "disable").Replace("class App\n{", "class App\n{\n\tint Brush;", StringComparison.Ordinal);
		var test = CreateTest(source, "disable");
		test.FixedCode = source;

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Fix_ColorNameWithI_WritesInvariantCodeAndMessage(string cultureName)
	{
		// Arrange
		var (previousCulture, previousUICulture) = (System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture);
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = new(cultureName);

		try
		{
			var test = CreateTest(CreateSource("border.Stroke(flag ? Colors.Indigo : {|#0:null|});", "disable"), "disable");
			test.FixedCode = CreateSource("border.Stroke(flag ? Brush.Indigo : null);", "disable");
			test.CodeActionVerifier = (action, verifier) => verifier.Equal("Use a brush instead of a Color", action.Title);
			test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage(borderMessage));

			// Act & Assert
			await test.RunAsync(TestContext.CurrentContext.CancellationToken);
		}
		finally
		{
			(System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}

	// The fix writes Brush.Name for Colors.Name, so both have to be the same color
	[Test]
	public void NamedBrushes_HaveTheColorsOfTheSameNames()
	{
		// Arrange
		var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
		var colors = typeof(Microsoft.Maui.Graphics.Colors).GetFields(flags).Select(static field => (field.Name, Color: field.GetValue(null)))
			.Concat(typeof(Microsoft.Maui.Graphics.Colors).GetProperties(flags).Select(static property => (property.Name, Color: property.GetValue(null))))
			.ToDictionary(static color => color.Name, static color => color.Color, StringComparer.Ordinal);

		// Act
		var brushes = typeof(Microsoft.Maui.Controls.Brush).GetProperties(flags)
			.Select(static property => (property.Name, Brush: property.GetValue(null) as Microsoft.Maui.Controls.SolidColorBrush))
			.Where(brush => colors.ContainsKey(brush.Name))
			.ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(brushes, Has.Count.GreaterThan(100));
			foreach (var (name, brush) in brushes)
			{
				Assert.That(brush?.Color, Is.EqualTo(colors[name]), name);
			}
		}
	}

	[TestCase("new Border { Stroke = flag ? Colors.Red : null }")]
	[TestCase("new Border { Stroke = flag ? null : accent }")]
	[TestCase("new Border { Stroke = (flag ? Colors.Red : null)! }")]
	[TestCase("new Border { Stroke = flag ? Brush.Red : (Color)null }")]
	[TestCase("new Shadow { Brush = flag ? accent : null }")]
	public async Task ObjectInitializer_WithANullColor_StaysAnInitializer(string creation)
	{
		// Arrange
		var source = CreateInitializerSource(creation);
		var test = new CSharpCodeFixVerifier<ObjectInitializerAnalyzer, ObjectInitializerCodeFixProvider>.Test { TestCode = source, FixedCode = source };

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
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
			using Microsoft.Maui.Controls.Shapes;
			using Microsoft.Maui.Graphics;

			class App
			{
				void Build(Border border, Shadow shadow, Shape shape, Shell shell, TabBar tabBar, Tab tab, ContentPage page, Color accent, bool flag, int kind)
				{
					{{statement}}
				}
			}

			class GlowBrush : SolidColorBrush
			{
				public static implicit operator GlowBrush(Color color) => color is null ? null : new GlowBrush { Color = color };
			}

			static class AppColors
			{
				public static Color Red => Colors.Crimson;
			}

			static class AppExtensions
			{
				public static Shadow Own(this Shadow shadow, Brush brush) => shadow;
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