using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class AppThemeColorBindingCodeFixTests
{
	[TestCase("{|#0:label.AppThemeColorBinding(Label.TextColorProperty, Colors.Black, Colors.White)|};", "label.AppThemeBinding(Label.TextColorProperty, Colors.Black, Colors.White);")]
	[TestCase("{|#0:label.AppThemeColorBinding(Label.TextColorProperty, light: Colors.Black, dark: Colors.White)|}.Text(\"a\");", "label.AppThemeBinding(Label.TextColorProperty, light: Colors.Black, dark: Colors.White).Text(\"a\");")]
	[TestCase("{|#0:label.AppThemeColorBinding<Label>(Label.TextColorProperty, Colors.Black, Colors.White)|};", "label.AppThemeBinding(Label.TextColorProperty, Colors.Black, Colors.White);")]
	[TestCase("{|#0:CommunityToolkit.Maui.Markup.BindableObjectExtensions.AppThemeColorBinding(label, Label.TextColorProperty, Colors.Black, Colors.White)|};", "CommunityToolkit.Maui.Markup.BindableObjectExtensions.AppThemeBinding(label, Label.TextColorProperty, Colors.Black, Colors.White);")]
	[TestCase("new Grid().Children({|#0:new Label().AppThemeColorBinding(Label.TextColorProperty, Colors.Black, Colors.White)|});", "new Grid().Children(new Label().AppThemeBinding(Label.TextColorProperty, Colors.Black, Colors.White));")]
	[TestCase("optionalLabel?{|#0:.AppThemeColorBinding(Label.TextColorProperty, Colors.Black, Colors.White)|};", "optionalLabel?.AppThemeBinding(Label.TextColorProperty, Colors.Black, Colors.White);")]
	[TestCase("{|#0:label.AppThemeColorBinding(Label.TextColorProperty, new(0.1f, 0.2f, 0.3f), new(1f, 1f, 1f))|};", "label.AppThemeBinding(Label.TextColorProperty, new Color(0.1f, 0.2f, 0.3f), new(1f, 1f, 1f));")]
	[TestCase("{|#0:label.AppThemeColorBinding(Label.TextColorProperty, dark: new(1f, 1f, 1f), light: new(0.1f, 0.2f, 0.3f))|};", "label.AppThemeBinding(Label.TextColorProperty, dark: new Color(1f, 1f, 1f), light: new(0.1f, 0.2f, 0.3f));")]
	public async Task Fix_ObsoleteCall_CallsAppThemeBinding(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyFixAsync(CreateSource(call), CreateSource(fixedCall), 1);
	}

	[Test]
	public async Task Fix_TwoCallsInOneChain_FixesBothAndKeepsTheFormatting()
	{
		// Arrange
		const string chain = """
			{|#1:{|#0:label
						.AppThemeColorBinding(Label.TextColorProperty, Colors.Black, Colors.White)|} // the text
						.AppThemeColorBinding(VisualElement.BackgroundColorProperty, Colors.White, Colors.Black)|};
			""";
		const string fixedChain = """
			label
						.AppThemeBinding(Label.TextColorProperty, Colors.Black, Colors.White) // the text
						.AppThemeBinding(VisualElement.BackgroundColorProperty, Colors.White, Colors.Black);
			""";

		// Act & Assert
		await VerifyFixAsync(CreateSource(chain), CreateSource(fixedChain), 2);
	}

	static string CreateSource(string statement) => $$"""
		#nullable enable
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		class Views
		{
			void Build(Label label, Label? optionalLabel)
			{
				{{statement}}
			}
		}
		""";

	// The compiler reports MCTM101, so no analyzer runs
	static async Task VerifyFixAsync(string source, string fixedSource, int callCount)
	{
		var test = new CSharpCodeFixVerifier<EmptyDiagnosticAnalyzer, AppThemeColorBindingCodeFixProvider>.Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CompilerDiagnostics = CompilerDiagnostics.Warnings
		};

		test.ExpectedDiagnostics.AddRange(Enumerable.Range(0, callCount).Select(static location => DiagnosticResult.CompilerWarning(AppThemeColorBindingCodeFixProvider.DiagnosticId).WithLocation(location)));
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}