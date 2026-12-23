using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>MCTM007's fix writes calls to Markup methods, and MCTM003 warns about a call that sets a hidden property. The fix must never write such a call.</summary>
[TestFixture]
public class ObjectInitializerHiddenPropertyTests
{
	// Look-alikes of CommunityToolkit.Maui's Expander and Popup and of Syncfusion's ButtonBase, SfChip, SfButton and SfSwitch.
	// Only SfChip and SfButton are opted in, so the generated CornerRadius() doesn't know that SfSwitch hides the property.
	const string controls =
		"""
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		[assembly: GenerateMarkupExtensions(typeof(SfChip))]
		[assembly: GenerateMarkupExtensions(typeof(SfButton))]

		public class Expander : ContentView
		{
			public static new readonly BindableProperty ContentProperty = BindableProperty.Create(nameof(Content), typeof(IView), typeof(Expander));
			public new IView? Content { get => (IView?)GetValue(ContentProperty); set => SetValue(ContentProperty, value); }
		}

		public class Popup : ContentView
		{
			public static new readonly BindableProperty MarginProperty = BindableProperty.Create(nameof(Margin), typeof(Thickness), typeof(Popup), default(Thickness));
			public static new readonly BindableProperty HeightRequestProperty = BindableProperty.Create(nameof(HeightRequest), typeof(double), typeof(Popup), 0.0);
			public static new readonly BindableProperty HorizontalOptionsProperty = BindableProperty.Create(nameof(HorizontalOptions), typeof(LayoutOptions), typeof(Popup), default(LayoutOptions));
			public new Thickness Margin { get => (Thickness)GetValue(MarginProperty); set => SetValue(MarginProperty, value); }
			public new double HeightRequest { get => (double)GetValue(HeightRequestProperty); set => SetValue(HeightRequestProperty, value); }
			public new LayoutOptions HorizontalOptions { get => (LayoutOptions)GetValue(HorizontalOptionsProperty); set => SetValue(HorizontalOptionsProperty, value); }
		}

		public class ButtonBase : ContentView, ITextStyle
		{
			public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(ButtonBase), 0.0);
			public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(ButtonBase));
			public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
			public Color TextColor { get => (Color)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }
			public Microsoft.Maui.Font Font => default;
			public double CharacterSpacing => 0;
		}

		public class SfChip : ButtonBase;

		public class SfButton : ButtonBase
		{
			public static new readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(SfButton), 0.0);
			public static new readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(SfButton));
			public new double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
			public new Color TextColor { get => (Color)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }
		}

		public class SfSwitch : ButtonBase
		{
			public static new readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(SfSwitch), 0.0);
			public static new readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(SfSwitch));
			public new double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
			public new Color TextColor { get => (Color)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }
		}
		""";

	[TestCase("new Expander { Content = new Label { Text = \"a\" } }", "new Expander { Content = new Label().Text(\"a\") }")]
	[TestCase("new Expander { Padding = 5, Content = new Label() }", "new Expander { Padding = 5, Content = new Label() }")]
	[TestCase("new Expander { Padding = 5 }", "new Expander().Padding(5)")]
	[TestCase("new Popup { Margin = 5, Content = new Label() }", "new Popup { Margin = 5 }.Content(new Label())")]
	[TestCase("new Popup { HeightRequest = 5 }", "new Popup { HeightRequest = 5 }")]
	[TestCase("new Popup { HorizontalOptions = LayoutOptions.Center }", "new Popup { HorizontalOptions = LayoutOptions.Center }")]
	[TestCase("new Popup { VerticalOptions = LayoutOptions.Center }", "new Popup().CenterVertical()")]
	[TestCase("new SfChip { CornerRadius = 8, TextColor = Colors.Red }", "new SfChip().CornerRadius(8).TextColor(Colors.Red)")]
	[TestCase("new SfButton { TextColor = Colors.Red }", "new SfButton().TextColor(Colors.Red)")]
	[TestCase("new SfSwitch { CornerRadius = 8 }", "new SfSwitch { CornerRadius = 8 }")]
	[TestCase("new SfSwitch { TextColor = Colors.Red }", "new SfSwitch { TextColor = Colors.Red }")]
	public async Task FixAll_ControlHidesAProperty_WritesNoCallThatMCTM003Reports(string creation, string expectedCreation)
	{
		// Arrange
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(SourceText.From($"{controls}\npublic class Views {{ public object Create() => {creation}; public Label CreateLabel() => new Label {{ Text = \"b\" }}; }}"));
		await ObjectInitializerWorkspace.AddGeneratedDocumentsAsync(workspace, new GenerateMarkupExtensionsGenerator());

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		// Assert
		var compilation = await workspace.CurrentSolution.Projects.Single().GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
		var warnings = await compilation.WithAnalyzers([new HiddenPropertyAnalyzer()]).GetAllDiagnosticsAsync(TestContext.CurrentContext.CancellationToken);
		Assert.Multiple(() =>
		{
			Assert.That(compilation.SyntaxTrees.First().ToString(), Does.EndWith($"public object Create() => {expectedCreation}; public Label CreateLabel() => new Label().Text(\"b\"); }}"));
			Assert.That(warnings.Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning), Is.Empty);
		});
	}
}