using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// An app for two platforms has each file in two projects, and Fix All merges their changes. Where they differ, Roslyn writes conflict markers into the file.
[TestFixture]
public class ObjectInitializerTwoPlatformTests
{
	const string fileName = "MainPage.cs";

	[Test]
	public async Task FixAll_DirectiveBetweenChildren_ConvertsBothPlatformsWithoutConflict()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new ScrollView
					{
						Content = new VerticalStackLayout
						{
							Spacing = 8,
							Children =
							{
								new Label { Text = "Welcome" },
			#if MACCATALYST
								new Label { Text = "Drag a file here" },
			#endif
								new Button { Text = "Save" }
							}
						}
					};
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"Welcome\" }", "new Label().Text(\"Welcome\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"Drag a file here\" }", "new Label().Text(\"Drag a file here\")", StringComparison.Ordinal)
			.Replace("new Button { Text = \"Save\" }", "new Button().Text(\"Save\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_DirectiveInCallAfterInitializer_ChangesNothing()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new Button
					{
						Text = "Save",
						FontSize = 12
					}
			#if MACCATALYST
					.Width(40)
			#else
					.Width(60)
			#endif
					.Height(30);
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code));
	}

	[Test]
	public async Task FixAll_CallAddedByDirectiveBeforeSemicolon_ConvertsOnlyInnerObject()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new Border { Content = new Label { Text = "a" } }
			#if MACCATALYST
						.Padding(20)
			#endif
						;
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_CommentedCallAddedByDirective_ConvertsOnlyInnerObject()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new Border { Content = new Label { Text = "a" } }
			#if MACCATALYST
						// Room for the window's buttons
						.Padding(20)
			#endif
						;
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_CallAddedByDirectiveBeforeComma_ConvertsOtherObjects()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new Grid().Children(
						new Border { Content = new Label { Text = "a" } }
			#if MACCATALYST
						.Padding(20)
			#endif
						, new Button { Text = "b" });
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)
			.Replace("new Button { Text = \"b\" }", "new Button().Text(\"b\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_CallAddedByElseDirective_ConvertsOnlyInnerObjects()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new VerticalStackLayout
					{
						Spacing = 4,
						Children =
						{
							new Label { Text = "a" },
							new Entry { Text = "b" }
						}
					}
			#if !MACCATALYST
					.Padding(20)
			#endif
					;
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)
			.Replace("new Entry { Text = \"b\" }", "new Entry().Text(\"b\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_CallAddedByDirectiveAfterOtherCall_ConvertsOnlyInnerObject()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new Border
					{
						Content = new Label { Text = "a" }
					}.Row(1)
			#if MACCATALYST
					.Padding(20)
			#endif
					;
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_ArgumentAddedByDirective_ConvertsBothPlatforms()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new VerticalStackLayout().Children(
						new Label { Text = "a" }
			#if MACCATALYST
						, new Label { Text = "b" }
			#endif
						);
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"b\" }", "new Label().Text(\"b\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_ArgumentAddedByDirectiveAfterChain_ConvertsBothPlatforms()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new VerticalStackLayout().Children(
						new Label { Text = "a" }.Row(1),
						new Border().Content(new Label { Text = "c" })
			#if MACCATALYST
						, new Label { Text = "b" }
			#endif
						);
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"c\" }", "new Label().Text(\"c\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"b\" }", "new Label().Text(\"b\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_NestedArgumentAddedByDirective_ConvertsBothPlatforms()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new VerticalStackLayout().Children(
						new Label { Text = "a" }.Row(1),
						new Border().Content(new Label { Text = "c" })
			#if MACCATALYST
						, new Border().Content(new Label { Text = "b" })
			#endif
						);
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"c\" }", "new Label().Text(\"c\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"b\" }", "new Label().Text(\"b\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_LongNestedArgumentAddedByDirective_ConvertsBothPlatforms()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new VerticalStackLayout().Children(
						new Label { Text = "a" }.Row(1),
						new Border().Content(new VerticalStackLayout().Children(new Label { Text = "c" }, new Button().Text("x"))).Padding(3)
			#if MACCATALYST
						, new Border().Padding(4).Content(new VerticalStackLayout().Children(new Button().Text("x"), new Label { Text = "b" }))
			#endif
						);
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"c\" }", "new Label().Text(\"c\")", StringComparison.Ordinal)
			.Replace("new Label { Text = \"b\" }", "new Label().Text(\"b\")", StringComparison.Ordinal)));
	}


	[Test]
	public async Task FixAll_DirectiveAroundStatementBeforeAnother_ConvertsBothPlatforms()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					var buttons = new HorizontalStackLayout();
			#if MACCATALYST
					buttons.Add(new Button { Text = "Open in a new window" });
			#endif
					buttons.Add(new Button { Text = "Save" });
					Content = buttons;
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Button { Text = \"Open in a new window\" }", "new Button().Text(\"Open in a new window\")", StringComparison.Ordinal)
			.Replace("new Button { Text = \"Save\" }", "new Button().Text(\"Save\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_DirectiveBetweenChildrenWithCalls_ConvertsBothPlatforms()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Content = new Grid
					{
						Children =
						{
							new Label { Text = "Name" }.Row(0),
			#if MACCATALYST
							new Button { Text = "Drag a file here" }.Row(1),
			#endif
							new Entry { Text = "Brandon" }.Row(2)
						}
					};
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code
			.Replace("new Label { Text = \"Name\" }", "new Label().Text(\"Name\")", StringComparison.Ordinal)
			.Replace("new Button { Text = \"Drag a file here\" }", "new Button().Text(\"Drag a file here\")", StringComparison.Ordinal)
			.Replace("new Entry { Text = \"Brandon\" }", "new Entry().Text(\"Brandon\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_TypeNameNeedsNamespaceOnOnePlatform_WritesItOnBoth()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			#if ANDROID
			using Android.Widget;
			#endif
			class MainPage : ContentPage
			{
				public MainPage()
				{
					Microsoft.Maui.Controls.Button saveButton = new() { Text = "Save" };
					Content = saveButton;
				}
			}
			#if ANDROID
			namespace Android.Widget { class Button; }
			#endif
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code.Replace("new() { Text = \"Save\" }", "new Microsoft.Maui.Controls.Button().Text(\"Save\")", StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_ObjectThatOnlyOnePlatformConverts_StaysOnBothPlatforms()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					DataTemplate? saveTemplate = null;
			#if MACCATALYST
					saveTemplate = new DataTemplate();
			#endif
					var tabs = new TabbedPage { Children = { new ContentPage { Title = "Name" }, new TabbedPage { ItemTemplate = saveTemplate } } };
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code.Replace(
			"new TabbedPage { Children = { new ContentPage { Title = \"Name\" }, new TabbedPage { ItemTemplate = saveTemplate } } }",
			"new TabbedPage().Children(new ContentPage().Title(\"Name\"), new TabbedPage { ItemTemplate = saveTemplate })",
			StringComparison.Ordinal)));
	}

	[Test]
	public async Task FixAll_EachPlatformKeepsAnotherObject_WritesSameTextOnBoth()
	{
		// Arrange
		const string code = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			class MainPage : ContentPage
			{
				public MainPage()
				{
					DataTemplate? nameTemplate = new DataTemplate();
					DataTemplate? saveTemplate = new DataTemplate();
			#if MACCATALYST
					nameTemplate = null;
			#else
					saveTemplate = null;
			#endif
					var tabs = new TabbedPage { Children = { new TabbedPage { ItemTemplate = nameTemplate }, new TabbedPage { ItemTemplate = saveTemplate } } };
				}
			}
			""";

		// Act
		var fixedCode = await FixAllAsync(code);

		// Assert
		Assert.That(fixedCode, Is.EqualTo(code.Replace(
			"new TabbedPage { Children = { new TabbedPage { ItemTemplate = nameTemplate }, new TabbedPage { ItemTemplate = saveTemplate } } }",
			"new TabbedPage().Children(new TabbedPage { ItemTemplate = nameTemplate }, new TabbedPage().ItemTemplate(saveTemplate))",
			StringComparison.Ordinal)));
	}

	static async Task<string> FixAllAsync(string code)
	{
		using var workspace = new AdhocWorkspace();

		var solution = workspace.CurrentSolution;
		foreach (var platform in new[] { "ANDROID", "MACCATALYST" })
		{
			var projectInfo = await ObjectInitializerWorkspace.CreateProjectInfo($"App({platform})", platform);
			solution = solution
				.AddProject(projectInfo)
				.AddDocument(DocumentId.CreateNewId(projectInfo.Id), fileName, SourceText.From(code), filePath: fileName);
		}

		Assert.Multiple(() =>
		{
			Assert.That(workspace.TryApplyChanges(solution), Is.True);
			Assert.That(workspace.CurrentSolution.Projects.First().Documents.Single().GetLinkedDocumentIds(), Has.Length.EqualTo(1));
		});

		await ObjectInitializerWorkspace.FixAllAsync(workspace);

		var fixedTexts = await Task.WhenAll(workspace.CurrentSolution.Projects.Select(static async project => (await project.Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString()));
		Assert.That(fixedTexts.Distinct().Count(), Is.EqualTo(1));
		return fixedTexts[0];
	}
}