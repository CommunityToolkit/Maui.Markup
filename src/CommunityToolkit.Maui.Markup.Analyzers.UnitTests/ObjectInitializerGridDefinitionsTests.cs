using System.Globalization;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ObjectInitializerVerifier;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>MCTM007 on the row and column lists of a Grid.</summary>
[TestFixture]
public class ObjectInitializerGridDefinitionsTests
{
	const string shortNamesUsing = "using static CommunityToolkit.Maui.Markup.GridRowsColumns;";

	[Test]
	public async Task Fix_ListOfNewDefinitions_WritesLengthsOnOneLine()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					RowDefinitions =
					{
						new RowDefinition { Height = GridLength.Auto },
						new RowDefinition(80),
						new RowDefinition(),
						new() { Height = new GridLength(2, GridUnitType.Star) },
					},
					ColumnDefinitions = { new ColumnDefinition { Width = 100 }, new(GridLength.Star) },
					RowSpacing = 8,
					ColumnSpacing = 8,
					Children = { new Label() }
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid()
					.RowDefinitions(Auto, 80, Star, Stars(2))
					.ColumnDefinitions(100, Star)
					.RowSpacing(8)
					.ColumnSpacing(8)
					.Children(new Label());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[TestCase("new RowDefinitionCollection { new RowDefinition { Height = 5 }, new RowDefinition() }")]
	[TestCase("new RowDefinitionCollection() { new(5), new() }")]
	[TestCase("new RowDefinitionCollection(new RowDefinition(5), new RowDefinition())")]
	[TestCase("new() { new RowDefinition(5), new RowDefinition() }")]
	[TestCase("[new RowDefinition(5), new() { Height = GridLength.Star }]")]
	[TestCase("Rows.Define(5, Star)")]
	public async Task Fix_NewCollectionOrDefine_GridRuleRunsBeforeListAndNewCollectionRules(string collection)
	{
		// Arrange
		var before = $$"""class V { Grid Create() => [|new Grid|] { RowDefinitions = {{collection}} }; }""";
		const string after = """class V { Grid Create() => new Grid().RowDefinitions(5, Star); }""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NewCollectionWithCommentsOnSeparateLines_KeepsThemAndTheirLines()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					RowDefinitions =
						// the form
						new RowDefinitionCollection
						{
							new RowDefinition(GridLength.Auto), // title
							new RowDefinition() // body
						}
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid()
					.RowDefinitions(
						// the form
						Auto, // title
						Star // body
					);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_DefineWithCommentsBeforeTheCall_KeepsThem()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					RowDefinitions =
						// the form
						Rows.Define(Auto, Star)
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid()
					.RowDefinitions(
						// the form
						Auto, Star);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[TestCase("tr-TR")]
	[TestCase("de-DE")]
	[TestCase("az-Latn-AZ")]
	public async Task Fix_DecimalLengthsUnderCommaDecimalCulture_EmitsInvariantNumbers(string cultureName)
	{
		// Arrange
		var previousCulture = CultureInfo.CurrentCulture;
		var previousUICulture = CultureInfo.CurrentUICulture;
		CultureInfo.CurrentCulture = new CultureInfo(cultureName);
		CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		const string before = """class V { Grid Create() => [|new Grid|] { RowDefinitions = { new RowDefinition(80.5), new() { Height = new GridLength(2.5, GridUnitType.Star) }, new() { Height = new(1.5f, GridUnitType.Absolute) } } }; }""";
		const string after = """class V { Grid Create() => new Grid().RowDefinitions(80.5, Stars(2.5), 1.5f); }""";

		try
		{
			// Act & Assert
			await VerifyFixAsync(before, after);
		}
		finally
		{
			CultureInfo.CurrentCulture = previousCulture;
			CultureInfo.CurrentUICulture = previousUICulture;
		}
	}

	[TestCase("Repeat(Star, 4)")]
	[TestCase("[.. Repeat(Auto, count), Star]")]
	public async Task Fix_DefineWithRepeatedLength_MovesItAsItIs(string lengths)
	{
		// Arrange
		var before = $$"""class V { Grid Create(int count) => [|new Grid|] { RowDefinitions = Rows.Define({{lengths}}) }; }""";
		var after = $$"""class V { Grid Create(int count) => new Grid().RowDefinitions({{lengths}}); }""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[TestCase("new GridLength(1, GridUnitType.Star)", "Star")]
	[TestCase("new GridLength(1, GridUnitType.Auto)", "Auto")]
	[TestCase("new GridLength(1.5, GridUnitType.Star)", "Stars(1.5)")]
	[TestCase("new(3, GridUnitType.Star)", "Stars(3)")]
	[TestCase("new GridLength(1.0, GridUnitType.Star)", "Star")]
	[TestCase("new GridLength(sidebarWeight, GridUnitType.Star)", "Stars(sidebarWeight)")]
	[TestCase("new GridLength(\n\t\t2,\n\t\tGridUnitType.Star)", "Stars(2)")]
	[TestCase("Sizes.Star", "Sizes.Star")]
	[TestCase("new GridLength(50, GridUnitType.Absolute)", "50")]
	[TestCase("new GridLength(size)", "size")]
	[TestCase("isWide ? 200 : GridLength.Star", "isWide ? 200 : GridLength.Star")]
	[TestCase("isWide /* tablet */ ? 200 : 100", "isWide /* tablet */ ? 200 : 100")]
	public async Task Fix_ShortNamesInScope_WritesShortestLength(string height, string argument)
	{
		// Arrange
		var before = $$"""static class Sizes { public static readonly GridLength Star = new(3, GridUnitType.Star); } class V { const int sidebarWeight = 1; Grid Create(bool isWide, double size) => [|new Grid|] { RowDefinitions = { new RowDefinition { Height = {{height}} } } }; }""";
		var after = $$"""static class Sizes { public static readonly GridLength Star = new(3, GridUnitType.Star); } class V { const int sidebarWeight = 1; Grid Create(bool isWide, double size) => new Grid().RowDefinitions({{argument}}); }""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[TestCase("", "GridLength.Auto", "GridLength.Star")]
	[TestCase("using static Microsoft.Maui.GridLength;", "Auto", "Star")]
	public async Task Fix_WithoutMarkupsShortNames_AddsNoUsing(string usingDirective, string auto, string star)
	{
		// Arrange
		const string before = """class V { Grid Create() => [|new Grid|] { RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition(), new RowDefinition { Height = new(2, GridUnitType.Star) } } }; }""";
		var after = $$"""class V { Grid Create() => new Grid().RowDefinitions({{auto}}, {{star}}, new GridLength(2, GridUnitType.Star)); }""";

		// Act & Assert
		await VerifyFixAsync(before, after, source => source.Replace(shortNamesUsing, usingDirective, StringComparison.Ordinal));
	}

	[Test]
	public async Task Fix_CommentAfterEqualsSign_KeepsIt()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					RowDefinitions = // the form
					{
						new RowDefinition(5),
						new RowDefinition()
					}
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid()
					.RowDefinitions(  // the form
						5,
						Star);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CommentInFrontOfNewCollection_KeepsIt()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					RowDefinitions =
						// the form
						new RowDefinitionCollection { new RowDefinition(5), new RowDefinition() }
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid()
					.RowDefinitions(
						// the form
						5, Star);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CommentsBetweenDefinitions_KeepsThemAndTheirLines()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					Visual = VisualMarker.Default,
					RowDefinitions =
					{
						// the form
						new RowDefinition { Height = GridLength.Auto }, // title
						new RowDefinition { Height = GridLength.Star } // body
						//new RowDefinition { Height = 40 }
					},
					Children = { new Label() }
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid
				{
					Visual = VisualMarker.Default
				}
				.RowDefinitions(
					// the form
					Auto, // title
					Star // body
					//new RowDefinition { Height = 40 }
				)
				.Children(new Label());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ListTooLongForOneLine_KeepsItsLines()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					ColumnDefinitions =
					{
						new ColumnDefinition { Width = new GridLength(15, GridUnitType.Star) },
						new ColumnDefinition { Width = new GridLength(70, GridUnitType.Star) },
						new ColumnDefinition { Width = new GridLength(15, GridUnitType.Star) }
					}
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid()
					.ColumnDefinitions(
						new GridLength(15, GridUnitType.Star),
						new GridLength(70, GridUnitType.Star),
						new GridLength(15, GridUnitType.Star));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after, static source => source.Replace(shortNamesUsing, "", StringComparison.Ordinal));
	}

	[Test]
	public async Task Fix_LengthOverSeveralLines_IndentsItBelowItsRow()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create(bool wide) => [|new Grid|]
				{
					ColumnDefinitions =
					{
						new ColumnDefinition { Width = wide ? 200 : 100 },
						new ColumnDefinition
						{
							Width = wide
								? new GridLength(2, GridUnitType.Star)
								: new GridLength(1, GridUnitType.Star)
						},
						new ColumnDefinition(
							wide
								? 300
								: 150)
					}
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create(bool wide) => new Grid()
					.ColumnDefinitions(
						wide ? 200 : 100,
						wide
							? new GridLength(2, GridUnitType.Star)
							: new GridLength(1, GridUnitType.Star),
						wide
							? 300
							: 150);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[TestCase("[", "]")]
	[TestCase("new RowDefinitionCollection\n\t\t{", "}")]
	public async Task Fix_LengthOverSeveralLinesInNewCollection_IndentsItBelowItsRow(string open, string close)
	{
		// Arrange
		var before = $$"""
			class V
			{
				Grid Create(bool tall) => [|new Grid|]
				{
					RowDefinitions = {{open}}
						new RowDefinition
						{
							Height = tall
								? 200
								: 100
						},
						new RowDefinition { Height = 50 }
					{{close}}
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create(bool tall) => new Grid()
					.RowDefinitions(
						tall
							? 200
							: 100,
						50);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_DefineWithNamedRows_KeepsItsLines()
	{
		// Arrange
		const string before = """
			class V
			{
				enum Row { Title, Body }

				Grid Create(GridLength[] widths) => [|new Grid|]
				{
					RowDefinitions = Rows.Define(
						(Row.Title, 20), // title
						(Row.Body, Star)),
					ColumnDefinitions = GridRowsColumns.Columns.Define(widths)
				};
			}
			""";
		const string after = """
			class V
			{
				enum Row { Title, Body }

				Grid Create(GridLength[] widths) => new Grid()
					.RowDefinitions(
						(Row.Title, 20), // title
						(Row.Body, Star))
					.ColumnDefinitions(widths);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_DefineWithClosingParenthesisOnItsOwnLine_PutsItBehindTheLastRow()
	{
		// Arrange
		const string before = """
			class V
			{
				Grid Create() => [|new Grid|]
				{
					RowDefinitions = Rows.Define(
						20,
						Star
					)
				};
			}
			""";
		const string after = """
			class V
			{
				Grid Create() => new Grid()
					.RowDefinitions(
						20,
						Star);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_DefineWithCommentsBehindTheLastRow_KeepsThem()
	{
		// Arrange
		const string before = """
			class V
			{
				enum Row { Title, Body }

				Grid Create() => [|new Grid|]
				{
					RowDefinitions = Rows.Define(
						(Row.Title, 20), // title
						(Row.Body, Star) // body
						// (Row.Footer, 40)
					),
					Children = { new Label() }
				};
			}
			""";
		const string after = """
			class V
			{
				enum Row { Title, Body }

				Grid Create() => new Grid()
					.RowDefinitions(
						(Row.Title, 20), // title
						(Row.Body, Star) // body
						// (Row.Footer, 40)
					)
					.Children(new Label());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_QualifiedDefineWithConstant_MovesOnlyTheArguments()
	{
		// Arrange
		const string before = """
			static class Consts { public const int TabBarHeight = 60; }
			class V
			{
				enum Row { Header, TabBar }
				Grid Create() => [|new Grid|] { RowDefinitions = GridRowsColumns.Rows.Define((Row.Header, GridRowsColumns.Stars(0.4)), (Row.TabBar, Consts.TabBarHeight)) };
			}
			""";
		const string after = """
			static class Consts { public const int TabBarHeight = 60; }
			class V
			{
				enum Row { Header, TabBar }
				Grid Create() => new Grid().RowDefinitions((Row.Header, GridRowsColumns.Stars(0.4)), (Row.TabBar, Consts.TabBarHeight));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_OtherValues_MovesThemAsTheyAre()
	{
		// Arrange
		const string before = """
			class FormGrid : Grid { public FormGrid() => RowDefinitions.Add(new RowDefinition(9)); }
			static class AppRows { public static class Rows { public static RowDefinitionCollection Define(params ReadOnlySpan<GridLength> heights) => GridRowsColumns.Rows.Define(heights); } }
			class V
			{
				readonly RowDefinition named = new(5);
				Grid A() => [|new Grid|] { RowDefinitions = new RowDefinitionCollection { named, new RowDefinition() } };
				Grid B() => [|new Grid|] { RowDefinitions = Rows.Define("2*") };
				Grid C() => [|new FormGrid|] { RowDefinitions = [new RowDefinition(5)] };
				Grid D() => [|new FormGrid|] { RowDefinitions = Rows.Define(5) };
				Grid E() => [|new Grid|] { RowDefinitions = AppRows.Rows.Define(Auto, Star) };
				Grid F() => [|new Grid|]
				{
					ColumnDefinitions = Columns // label and input
						.Define(80, Star)
				};
			}
			""";
		const string after = """
			class FormGrid : Grid { public FormGrid() => RowDefinitions.Add(new RowDefinition(9)); }
			static class AppRows { public static class Rows { public static RowDefinitionCollection Define(params ReadOnlySpan<GridLength> heights) => GridRowsColumns.Rows.Define(heights); } }
			class V
			{
				readonly RowDefinition named = new(5);
				Grid A() => new Grid().RowDefinitions(new RowDefinitionCollection { named, new RowDefinition() });
				Grid B() => new Grid().RowDefinitions(Rows.Define("2*"));
				Grid C() => new FormGrid().RowDefinitions(5);
				Grid D() => new FormGrid().RowDefinitions(5);
				Grid E() => new Grid().RowDefinitions(AppRows.Rows.Define(Auto, Star));
				Grid F() => new Grid()
					.ColumnDefinitions(Columns // label and input
						.Define(80, Star));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_PageWithItsOwnStarAndAuto_WritesGridLengthMembers()
	{
		// Arrange
		const string before = """
			class V
			{
				static readonly GridLength Star = new(3, GridUnitType.Star);
				static readonly GridLength Auto = new(7);
				Grid Create() => [|new Grid|] { RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Star }, new RowDefinition() } };
			}
			""";
		const string after = """
			class V
			{
				static readonly GridLength Star = new(3, GridUnitType.Star);
				static readonly GridLength Auto = new(7);
				Grid Create() => new Grid().RowDefinitions(GridLength.Auto, GridLength.Star, GridLength.Star);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Analyze_AppsOwnRowDefinitionsMethod_ReportsNothing()
	{
		// Arrange
		const string code = """
			static class AppExtensions
			{
				public static Grid RowDefinitions(this Grid grid, params ReadOnlySpan<GridLength> heights)
				{
					foreach (var height in heights)
					{
						grid.RowDefinitions.Add(new RowDefinition(height));
						grid.RowDefinitions.Add(new RowDefinition(1));
					}

					return grid;
				}
			}
			class V
			{
				Grid Create() => new Grid { RowDefinitions = { new RowDefinition(5) } };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[TestCase("named, new RowDefinition()")]
	[TestCase("new RowDefinition().Bind(RowDefinition.HeightProperty, \"H\")")]
	[TestCase("new RowDefinition(5).Assign(out RowDefinition row)")]
	[TestCase("new RowDefinition { Height = 5, BindingContext = this }")]
	[TestCase("new RowDefinition(5) { Height = 6 }")]
	[TestCase("new RowDefinition { /* title */ Height = 5 }")]
	[TestCase("new RowDefinition {\n/// title\nHeight = 5 }")]
	[TestCase("new RowDefinition { Height = default }")]
	[TestCase("new RowDefinition { Height = dynamicLength }")]
	public async Task Analyze_AddedDefinitionIsMoreThanALength_ReportsNothing(string elements)
	{
		// Arrange
		var code = $$"""class V { RowDefinition named = new(5); Grid Create(dynamic dynamicLength) => new Grid { RowDefinitions = { {{elements}} } }; }""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[Test]
	public async Task Analyze_RowsAddedToGridSubclass_ReportsNothing()
	{
		// Arrange
		const string code = """
			class FormGrid : Grid { public FormGrid() => RowDefinitions.Add(new RowDefinition(9)); }
			class V
			{
				Grid Create() => new FormGrid { RowDefinitions = { new RowDefinition(5) } };
			}
			""";

		// Act & Assert
		await VerifyNoDiagnosticAsync(code);
	}

	[TestCase("en-US")]
	[TestCase("tr-TR")]
	[TestCase("de-DE")]
	public async Task Fix_EveryElementForm_BuildsSameGrid(string cultureName)
	{
		// Arrange
		var previousCulture = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo(cultureName);
		const string source = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui;
			using Microsoft.Maui.Controls;

			public static class Grids
			{
				public static Grid Create() => new Grid
				{
					RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition(80.5), new RowDefinition(), new() { Height = new GridLength(2.5, GridUnitType.Star) }, new(new GridLength(7)), new() { Height = "1.5*" } },
					ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition { Width = new(1, GridUnitType.Star) }, new ColumnDefinition(new GridLength(1, GridUnitType.Auto)) },
					RowSpacing = 1.5,
					ColumnSpacing = 2.5
				};
			}
			""";

		try
		{
			using var workspace = new AdhocWorkspace();
			var projectInfo = await ObjectInitializerWorkspace.CreateProjectInfo("Grids");
			var document = workspace.AddProject(projectInfo).AddDocument("Grids.cs", source);
			Assert.That(workspace.TryApplyChanges(document.Project.Solution), Is.True);
			var expected = Describe(await CreateGridAsync(workspace));

			// Act
			await ObjectInitializerWorkspace.FixAllAsync(workspace);
			var actual = Describe(await CreateGridAsync(workspace));

			// Assert
			var fixedSource = (await workspace.CurrentSolution.Projects.Single().Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString();
			Assert.Multiple(() =>
			{
				Assert.That(fixedSource, Does.Contain("new Grid()").And.Not.Contain("new RowDefinition"));
				Assert.That(actual, Is.EqualTo(expected));
				Assert.That(expected, Is.EqualTo("1 Auto, 80.5 Absolute, 1 Star, 2.5 Star, 7 Absolute, 1.5 Star | 1 Star, 1 Auto | 1.5 2.5"));
			});
		}
		finally
		{
			CultureInfo.CurrentCulture = previousCulture;
		}
	}

	static async Task<Grid> CreateGridAsync(Workspace workspace)
	{
		var compilation = await workspace.CurrentSolution.Projects.Single().GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
		using var stream = new MemoryStream();
		Assert.That(compilation.Emit(stream, cancellationToken: TestContext.CurrentContext.CancellationToken).Diagnostics.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		return (Grid)(Assembly.Load(stream.ToArray()).GetType("Grids")?.GetMethod("Create")?.Invoke(null, null) ?? throw new InvalidOperationException("No grid"));
	}

	static string Describe(Grid grid)
	{
		var rows = string.Join(", ", grid.RowDefinitions.Select(static row => FormattableString.Invariant($"{row.Height.Value} {row.Height.GridUnitType}")));
		var columns = string.Join(", ", grid.ColumnDefinitions.Select(static column => FormattableString.Invariant($"{column.Width.Value} {column.Width.GridUnitType}")));
		return FormattableString.Invariant($"{rows} | {columns} | {grid.RowSpacing} {grid.ColumnSpacing}");
	}
}