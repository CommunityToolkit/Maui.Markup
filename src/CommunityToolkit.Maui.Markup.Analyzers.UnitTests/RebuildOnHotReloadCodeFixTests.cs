using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.RebuildOnHotReloadAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.RebuildOnHotReloadCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.RebuildOnHotReloadSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class RebuildOnHotReloadCodeFixTests
{
	[Test]
	public async Task NotPartialFix_MakesTheClassAndItsContainingTypesPartial()
	{
		// Arrange
		var source = Source("""
			public class Outer
			{
				[RebuildOnHotReload]
				public sealed class {|#0:Page|} : ContentPage
				{
					public Page() => Content = new Label();
				}
			}
			""");
		var fixedSource = Source("""
			public partial class Outer
			{
				[RebuildOnHotReload]
				public sealed partial class Page : ContentPage
				{
					public Page() => Content = new Label();
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("NotPartial", 0, "Page", "Page"));
	}

	[Test]
	public async Task NotPartialFix_ChangesEveryFileOfTheClass()
	{
		// Arrange
		var page = Source("[RebuildOnHotReload] class {|#0:Page|} : ContentPage { }");
		var constructor = "using Microsoft.Maui.Controls;\nnamespace Demo;\nclass Page { public Page() => Content = new Label(); }";
		var fixedPage = Source("[RebuildOnHotReload] partial class Page : ContentPage { }");
		var fixedConstructor = "using Microsoft.Maui.Controls;\nnamespace Demo;\npartial class Page { public Page() => Content = new Label(); }";
		var test = new Test
		{
			TestCode = page,
			FixedCode = fixedPage,
			CompilerDiagnostics = CompilerDiagnostics.None
		};
		test.TestState.Sources.Add(constructor);
		test.FixedState.Sources.Add(fixedConstructor);
		test.ExpectedDiagnostics.Add(Expected("NotPartial", 0, "Page", "Page"));

		// Act
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);

		// Assert
		await AssertGetsRebuildAsync(fixedPage, fixedConstructor);
	}

	[Test]
	public async Task NotPartialFix_FixesEveryClassAtOnce()
	{
		// Arrange
		var source = Source("""
			class Outer
			{
				[RebuildOnHotReload] public class {|#0:First|} : ContentPage { public First() => Content = new Label(); }
				[RebuildOnHotReload] public class {|#1:Second|} : ContentPage { public Second() => Content = new Label(); }
			}
			""");
		var fixedSource = Source("""
			partial class Outer
			{
				[RebuildOnHotReload] public partial class First : ContentPage { public First() => Content = new Label(); }
				[RebuildOnHotReload] public partial class Second : ContentPage { public Second() => Content = new Label(); }
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("NotPartial", 0, "First", "First"), Expected("NotPartial", 1, "Second", "Second"));
	}

	// It would inherit the rebuild of its base page, but not a second run of its own OnAppearing
	[Test]
	public async Task NotPartialFix_ForAPageThatFillsTheViewOfItsBasePageInOnAppearing_RunsOnAppearingAgain()
	{
		// Arrange
		const string basePage = """
			[RebuildOnHotReload]
			partial class BasePage : ContentPage
			{
				protected Label title = new();
				public BasePage() => Content = title;
			}
			""";
		var source = Source($$"""
			{{basePage}}
			[RebuildOnHotReload]
			class {|#0:Page|} : BasePage
			{
				protected override void OnAppearing() => title.Text = "a";
			}
			""");
		var fixedSource = Source($$"""
			{{basePage}}
			[RebuildOnHotReload]
			partial class Page : BasePage
			{
				protected override void OnAppearing() => title.Text = "a";
			}
			""");

		// Act
		await VerifyCodeFixAsync(source, [Expected("NotPartial", 0, "Page", "Page")], fixedSource);

		// Assert
		Assert.That(await AssertGetsRebuildAsync(fixedSource), Does.Contain("this.OnAppearing();"));
	}

	[Test]
	public async Task FileLocalFix_RemovesFile()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			file partial class {|#0:Page|} : ContentPage
			{
				public Page() => Content = new Label();
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => Content = new Label();
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("FileLocalClass", 0, "Page"));
	}

	[Test]
	public async Task FileLocalTypeUsedFix_RemovesFileFromThatType()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => Content = new Label().Row({|#0:Row|}.Top);
			}

			file enum Row { Top }
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => Content = new Label().Row(Row.Top);
			}

			enum Row { Top }
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("FileLocalTypeUsed", 0, "Page", "Row"));
	}

	[Test]
	public async Task FileLocalFix_WithAnotherTypeOfThatName_IsNotOffered()
	{
		// Arrange
		var page = Source("[RebuildOnHotReload] file partial class {|#0:Page|} : ContentPage { public Page() => Content = new Label(); }");
		var other = "namespace Demo;\nclass Page { }";
		var test = new Test
		{
			TestCode = page,
			FixedCode = page
		};
		test.TestState.Sources.Add(other);
		test.FixedState.Sources.Add(other);
		test.ExpectedDiagnostics.Add(Expected("FileLocalClass", 0, "Page"));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	// Without file, the other file would use the type of this one instead of its own, or wouldn't compile
	[TestCase("file static class Sizes { public static double Title => 20; }", "new Label().FontSize({|#0:Sizes|}.Title)", "Sizes", "using Other; namespace Demo; class Card { public double Size => Sizes.Title; }")]
	[TestCase("file static class TitleExtensions { public static Label Big(this Label label) => label.FontSize(20); }", "new Label().{|#0:Big|}()", "TitleExtensions", "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; namespace Demo; class Card { public Label Title => new Label().Big(); } file static class CardExtensions { public static Label Big(this Label label) => label.FontSize(30); }")]
	public async Task FileLocalTypeUsedFix_ThatChangesWhatAnotherFileUses_IsNotOffered(string type, string content, string typeName, string otherFile)
	{
		// Arrange
		var page = Source($"{type} [RebuildOnHotReload] partial class Page : ContentPage {{ public Page() => Content = {content}; }}");
		var test = new Test
		{
			TestCode = page,
			FixedCode = page
		};
		foreach (var source in new[] { otherFile, "namespace Other; static class Sizes { public static double Title => 30; }" })
		{
			test.TestState.Sources.Add(source);
			test.FixedState.Sources.Add(source);
		}

		test.ExpectedDiagnostics.Add(Expected("FileLocalTypeUsed", 0, "Page", typeName));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[Test]
	public async Task ParameterFix_KeepsEveryParameterInAField()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int clicks;

				public Page(string title, int count)
				{
					Title = title;
					var text = {|#0:title|} + count;
					Content = new Label().Text(title + text + nameof(title));
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int clicks;
				readonly string title;
				readonly int count;

				public Page(string title, int count)
				{
					this.title = title;
					this.count = count;
					Title = title;
					var text = title + count;
					Content = new Label().Text(title + text + nameof(title));
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_WithTheContentMethod_KeepsTheParameterInAField()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(string title) => this
					.Title(title)
					.Content(new Label().Text({|#0:title|}));
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string title;

				public Page(string title)
				{
					this.title = title;
					this
						.Title(title)
						.Content(new Label().Text(title));
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_TurnsAnExpressionBodyIntoABlock()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(string title) => Content = new Label()
					.Text({|#0:title|});
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string title;

				public Page(string title)
				{
					this.title = title;
					Content = new Label()
						.Text(title);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_FixesEveryClassAtOnce()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class First : ContentPage
			{
				public First(string title) => Content = new Label().Text({|#0:title|});
			}

			[RebuildOnHotReload]
			partial class Second : ContentPage
			{
				public Second(string title)
				{
					Content = new Label().Text({|#1:title|});
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class First : ContentPage
			{
				readonly string title;

				public First(string title)
				{
					this.title = title;
					Content = new Label().Text(title);
				}
			}

			[RebuildOnHotReload]
			partial class Second : ContentPage
			{
				readonly string title;

				public Second(string title)
				{
					this.title = title;
					Content = new Label().Text(title);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "First", "title"), Expected("KeepInField", 1, "Second", "title"));
	}

	[TestCase("readonly string _name = string.Empty; int _count;", "", "_title")]
	[TestCase("readonly string _name = string.Empty; int count;", "", "title")]
	[TestCase("static int _count; const string _name = \"a\";", "", "title")]
	[TestCase("readonly string _name = string.Empty;", "int clicks;", "title")]
	[TestCase("int clicks;", "int _clicks;", "_title")]
	[TestCase("readonly string _name = string.Empty;", "protected int Clicks;", "_title")]
	public async Task ParameterFix_NamesTheFieldLikeTheClassAndOtherwiseLikeTheProject(string fieldsOfOtherClass, string fieldsOfPage, string expectedName)
	{
		// Arrange
		var assignment = expectedName is "title" ? "this.title = title;" : $"{expectedName} = title;";
		var pageFields = fieldsOfPage.Length is 0 ? "" : $"\n\t{fieldsOfPage}";
		var newField = fieldsOfPage.Length is 0 ? $"\n\treadonly string {expectedName};\n" : $"\n\treadonly string {expectedName};";
		var source = Source($$"""
			class Settings
			{
				{{fieldsOfOtherClass}}
			}

			[RebuildOnHotReload]
			partial class Page : ContentPage
			{{{pageFields}}
				public Page(string title)
				{
					Content = new Label().Text({|#0:title|});
				}
			}
			""").ReplaceLineEndings();
		var fixedSource = Source($$"""
			class Settings
			{
				{{fieldsOfOtherClass}}
			}

			[RebuildOnHotReload]
			partial class Page : ContentPage
			{{{pageFields}}{{newField}}
				public Page(string title)
				{
					{{assignment}}
					Content = new Label().Text(title);
				}
			}
			""").ReplaceLineEndings();

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	// .NET MAUI generates a private field for each x:Name in XAML
	[Test]
	public async Task ParameterFix_DoesNotNameTheFieldLikeThoseOfGeneratedFiles()
	{
		// Arrange
		var source = Source("""
			class Settings
			{
				int _count;
			}

			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(string title)
				{
					Content = new Label().Text({|#0:title|});
				}
			}
			""");
		var fixedSource = Source("""
			class Settings
			{
				int _count;
			}

			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _title;

				public Page(string title)
				{
					_title = title;
					Content = new Label().Text(title);
				}
			}
			""");
		var generated = ("MainPage.xaml.sg.cs", "partial class MainPage { private object header; private object footer; }");
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource
		};
		test.TestState.Sources.Add(generated);
		test.FixedState.Sources.Add(generated);
		test.ExpectedDiagnostics.Add(Expected("KeepInField", 0, "Page", "title"));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("class Card { readonly string _title = string.Empty; public override string ToString() => _title; }", "_title")]
	[TestCase("class CardBase { protected string _title = string.Empty; } class Card : CardBase { public override string ToString() => _title; }", "_title")]
	[TestCase("class Card { public override string ToString() => _title.ToString(); }", "_title1")]
	public async Task ParameterFix_ReusesTheNameOfAFieldOfANestedClassOnly(string nestedClasses, string expectedName)
	{
		// Arrange
		var source = Source($$"""
			partial class Outer
			{
				static readonly int _title = 1;
				readonly int _count = _title;

				[RebuildOnHotReload]
				partial class Page : ContentPage
				{
					public Page(string title)
					{
						Content = new Label().Text({|#0:title|});
					}

					{{nestedClasses}}
				}
			}
			""");
		var fixedSource = Source($$"""
			partial class Outer
			{
				static readonly int _title = 1;
				readonly int _count = _title;

				[RebuildOnHotReload]
				partial class Page : ContentPage
				{
					readonly string {{expectedName}};

					public Page(string title)
					{
						{{expectedName}} = title;
						Content = new Label().Text(title);
					}

					{{nestedClasses}}
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_WhenTheParameterChanges_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class Page : ContentPage { public Page(string title) { title += \"a\"; Content = new Label().Text({|#0:title|}); } }"), Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task MoveFix_MovesTheContentIntoAMethod()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "a";
					// The label shows its BindingContext
					Content = new Label()
						.Invoke(static label => {|#0:label.SetBinding(Label.TextProperty, static (string text) => text)|});
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "a";
					// The label shows its BindingContext
					Content = Build();
				}

				Label Build() => new Label()
					.Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text));
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_LeavesTheContentMethodInTheConstructor()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(object vm)
				{
					// Fills the grid
					var label = new Label();
					this
						.BindingContext(vm)
						.Title("a")
						.Content(new Grid
						{
							label.Invoke(static label => {|#0:label.SetBinding(Label.TextProperty, static (string text) => text)|})
						});
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(object vm)
				{
					this
						.BindingContext(vm)
						.Title("a")
						.Content(Build());
				}

				Grid Build()
				{
					// Fills the grid
					var label = new Label();
					return new Grid
					{
						label.Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text))
					};
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_ForAnExpressionBodyWithTheContentMethod_ReturnsTheContent()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => this.Content(new Label().Invoke(static label => {|#0:label.SetBinding(Label.TextProperty, static (string text) => text)|}));
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => this.Content(Build());

				Label Build() => new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text));
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_MovesTheContentMethodWithTheStatementsAfterIt()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					var label = new Label();
					this.Content(label);
					{|#0:label.SetBinding(Label.TextProperty, static (string text) => text)|};
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Build();
				}

				void Build()
				{
					var label = new Label();
					this.Content(label);
					label.SetBinding(Label.TextProperty, static (string text) => text);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	// Build() would run after Title("News"), and a method can't return the label before the statement that follows the chain
	[TestCase("var label = new Label { Text = Title }; this.Title(\"News\").Content(label.Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|}));")]
	[TestCase("var label = new Label(); this.Title(\"News\").Content(label); {|#0:label.SetBinding(Label.TextProperty, static (string text) => text)|};")]
	public async Task MoveFix_WhenTheContentMethodCannotTakeTheResultOfAMethod_IsNotOffered(string statements)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source($"[RebuildOnHotReload] partial class Page : ContentPage {{ public Page() {{ {statements} }} }}"), Expected("SetBindingWithLambda", 0, "Page"));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task MoveFix_TakesTheLocalsAndKeepsTheParameters(string cultureName)
	{
		// Arrange
		using var culture = new TypedBindingContextTypeCultureTests.CultureScope(cultureName);
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;

				public Page(string vm, string title)
				{
					_vm = vm;
					// Only the UI uses it
					var label = new Label().Text(vm + title);
					Content = label.Invoke(x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
				}

				void Build() { }
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;
				readonly string _title;

				public Page(string vm, string title)
				{
					_title = title;
					_vm = vm;
					Content = Build1();
				}

				Label Build1()
				{
					// Only the UI uses it
					var label = new Label().Text(this._vm + this._title);
					return label.Invoke(x => x.SetBinding(Label.TextProperty, static (string text) => text));
				}

				void Build() { }
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_MovesAnIfIntoAMethod()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(bool isLarge)
				{
					if (isLarge)
					{
						Content = new Label().Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
					}
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly bool isLarge;

				public Page(bool isLarge)
				{
					this.isLarge = isLarge;
					Build();
				}

				void Build()
				{
					if (this.isLarge)
					{
						Content = new Label().Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text));
					}
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[TestCase("readonly Label label; public Page() => Content = new Label().Assign(out label).Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});", TestName = "MoveFix_ThatAssignsAReadonlyField_IsNotOffered")]
	[TestCase("public Page(string title) { title += \"a\"; Content = new Label().Text(title).Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|}); }", TestName = "MoveFix_WhenTheParameterChanges_IsNotOffered")]
	public async Task MoveFix_ThatWouldNotCompileOrChangesWhatTheAppDoes_IsNotOffered(string members)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source($"[RebuildOnHotReload] partial class Page : ContentPage {{ {members} }}"), Expected("SetBindingWithLambda", 0, "Page"));
	}

	[TestCase("OtherWork", "public Page() { if (Width > 0) { {|#0:Focus()|}; Content = new Label(); } }", "Focus()")]
	[TestCase("AsyncMethod", "public Page() => Build(); async void Build() { {|#0:await LoadAsync()|}; Content = new Label(); }", "await LoadAsync()")]
	[TestCase("AsyncMethod", "public Page(string title) => Build(title); async void Build(string title) { {|#0:await LoadAsync()|}; Content = new Label().Text(title); }", "await LoadAsync()")]
	[TestCase("AsyncMethod", "async void Build() { {|#0:await LoadAsync()|}; Content = new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text)); }", "await LoadAsync()")]
	[TestCase("DifferentContent", "public Page(int count) => Content = new Label(); public Page(string name) => {|#0:Content = new Button()|};", "")]
	public async Task ReasonWithoutASafeFix_GetsNone(string reason, string members, string detail)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source($"[RebuildOnHotReload] partial class Page : ContentPage {{ {members} static System.Threading.Tasks.Task LoadAsync() => System.Threading.Tasks.Task.CompletedTask; }}"), Expected(reason, 0, "Page", detail));
	}

	[Test]
	public async Task MoveFix_KeepsTheTextOfStringsAndNameof()
	{
		// Arrange
		var source = Source(""""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;

				public Page(string vm)
				{
					_vm = vm;
					Content = new Label()
						.Text(nameof(vm) + vm + @"first
					second")
						.Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
				}
			}
			"""");
		var fixedSource = Source(""""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;

				public Page(string vm)
				{
					_vm = vm;
					Content = Build();
				}

				Label Build() => new Label()
					.Text("vm" + this._vm + @"first
					second")
					.Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text));
			}
			"""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_KeepsTheLineEndingsAndSpacesOfTheFile()
	{
		// Arrange
		var source = WithSpacesAndCarriageReturns(Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(string title) => Content = new Label()
					.Text(title)
					.Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
			}
			"""));
		var fixedSource = WithSpacesAndCarriageReturns(Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string title;

				public Page(string title)
				{
					this.title = title;
					Content = Build();
				}

				Label Build() => new Label()
					.Text(this.title)
					.Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text));
			}
			"""));

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));

		static string WithSpacesAndCarriageReturns(string code) => code.Replace("\t", "    ", StringComparison.Ordinal).ReplaceLineEndings("\r\n");
	}

	[Test]
	public async Task NoContent_GetsNoFix()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class {|#0:Page|} : ContentPage { }"), Expected("NoContent", 0, "Page"));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task ParameterFix_InAClassWithUnderscoreFields_NamesTheFieldLikeThem(string cultureName)
	{
		// Arrange
		using var culture = new TypedBindingContextTypeCultureTests.CultureScope(cultureName);
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int _clicks;

				public Page(in string info) => Content = new Label().Text({|#0:info|});
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int _clicks;
				readonly string _info;

				public Page(in string info)
				{
					_info = info;
					Content = new Label().Text(info);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "info"));
	}

	[Test]
	public async Task ParameterFix_WhenTheBaseClassHasAMemberOfThatName_UsesAnotherName()
	{
		// Arrange
		var source = Source("""
			class BasePage : ContentPage
			{
				protected readonly string title = "";
			}

			[RebuildOnHotReload]
			partial class Page : BasePage
			{
				public Page(string title) => Content = new Label().Text({|#0:title|});
			}
			""");
		var fixedSource = Source("""
			class BasePage : ContentPage
			{
				protected readonly string title = "";
			}

			[RebuildOnHotReload]
			partial class Page : BasePage
			{
				readonly string _title;

				public Page(string title)
				{
					_title = title;
					Content = new Label().Text(title);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_InANestedClass_IgnoresTheParameterOfTheOuterPrimaryConstructor()
	{
		// Arrange
		var source = Source("""
			public partial class Outer(string info)
			{
				public string Info => info;

				[RebuildOnHotReload]
				sealed partial class Page : ContentPage
				{
					public Page(string info) => Content = new Label().Text({|#0:info|});
				}
			}
			""");
		var fixedSource = Source("""
			public partial class Outer(string info)
			{
				public string Info => info;

				[RebuildOnHotReload]
				sealed partial class Page : ContentPage
				{
					readonly string info;

					public Page(string info)
					{
						this.info = info;
						Content = new Label().Text(info);
					}
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "info"));
	}

	[Test]
	public async Task ParameterFix_WithSeveralConstructors_AssignsOneFieldInEachThatCallsNoOtherOne()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(string title)
				{
					Content = new Label().Text({|#0:title|});
				}

				public Page(string title, int count)
				{
					Content = new Label().Text(title);
				}

				public Page() : this("a") { }
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string title;

				public Page(string title)
				{
					this.title = title;
					Content = new Label().Text(title);
				}

				public Page(string title, int count)
				{
					this.title = title;
					Content = new Label().Text(title);
				}

				public Page() : this("a") { }
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_WhenAConstructorLacksTheParameter_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class Page : ContentPage { public Page(string title) => Content = new Label().Text({|#0:title|}); public Page() => Content = new Label().Text(\"a\"); }"), Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task LocalFix_KeepsTheStateThatOtherCodeUsesRightAfterItsDeclaration()
	{
		// Arrange
		var source = Source("""
			class Model
			{
				public string Title = "a";
			}

			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					var model = new Model(); // the context
					BindingContext = model;
					Content = new Label().Text({|#0:model|}.Title);
				}
			}
			""");
		var fixedSource = Source("""
			class Model
			{
				public string Title = "a";
			}

			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly Model model;

				public Page()
				{
					var model = new Model(); // the context
					this.model = model;
					BindingContext = model;
					Content = new Label().Text(model.Title);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "model"));
	}

	[Test]
	public async Task LocalFix_WhenTheLocalIsAssignedAgain_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class Page : ContentPage { public Page() { var names = new System.Collections.Generic.List<string>(); BindingContext = names; Content = new Label().Text({|#0:names|}.Count.ToString()); names = new(); } }"), Expected("KeepInField", 0, "Page", "names"));
	}

	[Test]
	public async Task ViewInHandlerFix_TurnsEveryLocalViewOfTheHandlerIntoAField()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					var first = new Label();
					var second = new Label { Text = "b" };

					PropertyChanged += (_, _) =>
					{
						{|#0:first|}.Text = "a";
						second.Text = "b";
						Application.Current?.Quit();
					};

					Content = new VerticalStackLayout
					{
						Children = { first, second }
					};
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly Label first;
				readonly Label second;

				public Page()
				{
					first = new Label();
					second = new Label { Text = "b" };

					PropertyChanged += (_, _) =>
					{
						first.Text = "a";
						second.Text = "b";
						Application.Current?.Quit();
					};

					Content = new VerticalStackLayout
					{
						Children = { first, second }
					};
				}
			}
			""");

		// Act
		await VerifyCodeFixAsync(source, [Expected("ViewInHandler", 0, "Page", "first")], fixedSource);
		var generated = await AssertGetsRebuildAsync(fixedSource);

		// Assert: the page subscribes once, and the handler reads the fields, which hold the newest views
		Assert.That(generated, Does.Contain("this.first = new Label()").Or.Contain("first = new Label()").And.Not.Contains("PropertyChanged"));
	}

	[Test]
	public async Task ViewInHandlerFix_WithTheContentMethod_TurnsTheViewIntoAField()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					var label = new Label();
					this
						.OnLoaded(() => {|#0:label|}.Text = "a")
						.Content(label);
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly Label label;

				public Page()
				{
					label = new Label();
					this
						.OnLoaded(() => label.Text = "a")
						.Content(label);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("ViewInHandler", 0, "Page", "label"));
	}

	[Test]
	public async Task ViewInHandlerFix_InAClassWithUnderscoreFields_RenamesTheUses()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int _count;

				public Page()
				{
					var label = new Label();
					SizeChanged += (_, _) => { {|#0:label|}.Text = nameof(label); _count++; };
					Content = label;
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int _count;
				readonly Label _label;

				public Page()
				{
					_label = new Label();
					SizeChanged += (_, _) => { _label.Text = "label"; _count++; };
					Content = _label;
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("ViewInHandler", 0, "Page", "label"));
	}

	[Test]
	public async Task MoveFix_MovesAllStatementsThatBuildTheUI()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					var inner = new VerticalStackLayout();
					inner.Spacing = 1;

					// Fills the outer layout
					var outer = new Grid();
					outer.Add(inner);
					Title = "a";
					outer.Add(new Label().Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|}));
					Content = outer;
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "a";
					Build();
				}

				void Build()
				{
					var inner = new VerticalStackLayout();
					inner.Spacing = 1;

					// Fills the outer layout
					var outer = new Grid();
					outer.Add(inner);
					outer.Add(new Label().Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text)));
					Content = outer;
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_WithOtherWorkBetweenTheStatements_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class Page : ContentPage { public Page() { var label = new Label(); Application.Current?.Quit(); Content = label.Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|}); } }"), Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task BaseClassFix_AddsTheAttributeAndPartialToTheBaseClass()
	{
		// Arrange
		const string page = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			namespace Demo;

			[RebuildOnHotReload]
			partial class {|#0:Page|} : BasePage<int>
			{
				public Page() => ((Label)Content).Text = "a";
			}
			""";
		const string basePage = """
			using Microsoft.Maui.Controls;

			namespace Demo;

			class BasePage<T> : ContentPage
			{
				public BasePage() => Content = new Label();
			}
			""";
		const string fixedBasePage = """
			using Microsoft.Maui.Controls;
			using CommunityToolkit.Maui.Markup;

			namespace Demo;

			[RebuildOnHotReload]
			partial class BasePage<T> : ContentPage
			{
				public BasePage() => Content = new Label();
			}
			""";
		var test = new Test
		{
			TestCode = page,
			FixedCode = page.Replace("{|#0:Page|}", "Page", StringComparison.Ordinal)
		};
		test.TestState.Sources.Add(basePage);
		test.FixedState.Sources.Add(fixedBasePage);
		test.ExpectedDiagnostics.Add(Expected("BaseClassWithoutAttribute", 0, "Page", "BasePage<int>"));

		// Act
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);

		// Assert
		await AssertGetsRebuildAsync(page.Replace("{|#0:Page|}", "Page", StringComparison.Ordinal), fixedBasePage);
	}

	// Build() would run after the statement that reads the view, so the field would still be null there
	[Test]
	public async Task MoveFix_WhenAStatementInBetweenReadsAViewThatItCreates_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class Page : ContentPage { Grid grid; public Page() { grid = new Grid { HeightRequest = 44 }; {|#0:grid.SetBinding(IsVisibleProperty, static (bool isShown) => isShown)|}; HeightRequest = grid.HeightRequest; Content = grid; } }"), Expected("SetBindingWithLambda", 0, "Page"));
	}

	// Build() would run after the statement in between, so the label would show "News" instead of the value from before
	[TestCase("var label = new Label { Text = Title }; Title = \"News\";")]
	[TestCase("var label = new Label { Text = title }; title = \"News\";")]
	[TestCase("var label = new Label { Text = model.Name }; model.Name = \"News\";")]
	[TestCase("var label = CreateLabel(); title = \"News\";")]
	[TestCase("var label = CreateLabel(); AutomationId = ChangeTitle();")]
	public async Task MoveFix_WhenAStatementInBetweenChangesAValueThatTheUIReadBefore_IsNotOffered(string statements)
	{
		// Arrange
		var source = Source($$"""
			class Model { public string Name { get; set; } = "a"; }

			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly Model model = new();
				string title = "a";

				public Page()
				{
					{{statements}}
					{|#0:label.SetBinding(IsVisibleProperty, static (bool isShown) => isShown)|};
					Content = label;
				}

				Label CreateLabel() => new() { Text = title };

				string ChangeTitle() => title = "News";
			}
			""");

		// Act & Assert
		await VerifyNoCodeFixAsync(source, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_WhenAStatementInBetweenChangesAValueThatTheUIReadsAfterwards_IsOffered()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					var grid = new Grid();
					Title = "News";
					var label = new Label { Text = Title };
					{|#0:label.SetBinding(IsVisibleProperty, static (bool isShown) => isShown)|};
					grid.Children.Add(label);
					Content = grid;
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "News";
					Build();
				}

				void Build()
				{
					var grid = new Grid();
					var label = new Label { Text = Title };
					label.SetBinding(IsVisibleProperty, static (bool isShown) => isShown);
					grid.Children.Add(label);
					Content = grid;
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_WhenAStatementInBetweenOnlySetsAValue_IsOffered()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				Grid grid;

				public Page()
				{
					grid = new Grid { HeightRequest = 44 };
					grid.HeightRequest = 45;
					{|#0:grid.SetBinding(IsVisibleProperty, static (bool isShown) => isShown)|};
					HeightRequest = 44;
					Content = grid;
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				Grid grid;

				public Page()
				{
					HeightRequest = 44;
					Build();
				}

				void Build()
				{
					grid = new Grid { HeightRequest = 44 };
					grid.HeightRequest = 45;
					grid.SetBinding(IsVisibleProperty, static (bool isShown) => isShown);
					Content = grid;
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	// The test compiles nullable warnings as errors, so a fix that leaves one fails
	[Test]
	public async Task MoveFix_ThatMovesTheAssignmentOfNonNullableMembers_SaysThatTheMethodSetsThem()
	{
		// Arrange
		var source = Source("""
			#nullable enable
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				Label titleLabel;
				Entry? searchEntry;
				Entry NameEntry { get; set; }
				Label statusLabel = new();

				public Page()
				{
					titleLabel = new Label();
					{|#0:titleLabel.SetBinding(Label.TextProperty, static (string text) => text)|};
					Content = new VerticalStackLayout { titleLabel, statusLabel, new Entry().Assign(out searchEntry), (NameEntry = new Entry()) };
				}
			}
			""");
		var fixedSource = Source("""
			#nullable enable
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				Label titleLabel;
				Entry? searchEntry;
				Entry NameEntry { get; set; }
				Label statusLabel = new();

				public Page()
				{
					Build();
				}

				[System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(titleLabel), nameof(NameEntry))]
				void Build()
				{
					titleLabel = new Label();
					titleLabel.SetBinding(Label.TextProperty, static (string text) => text);
					Content = new VerticalStackLayout { titleLabel, statusLabel, new Entry().Assign(out searchEntry), (NameEntry = new Entry()) };
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task LocalFix_WhenAnotherConstructorWouldLeaveTheFieldNull_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class Page : ContentPage { public Page() { } public Page(string query) { var names = new System.Collections.Generic.List<string> { query }; BindingContext = names; Content = new Label().Text({|#0:names|}.Count.ToString()); } }"), Expected("KeepInField", 0, "Page", "names"));
	}

	[Test]
	public async Task LocalFix_WhenTheOtherConstructorCallsThisOne_IsOffered()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() : this("a") { }

				public Page(string query)
				{
					var names = new System.Collections.Generic.List<string> { query };
					BindingContext = names;
					Content = new Label().Text({|#0:names|}.Count.ToString());
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly System.Collections.Generic.List<string> names;

				public Page() : this("a") { }

				public Page(string query)
				{
					var names = new System.Collections.Generic.List<string> { query };
					this.names = names;
					BindingContext = names;
					Content = new Label().Text(names.Count.ToString());
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "names"));
	}

	[TestCase("for (var index = 0; index < 5; index++)")]
	[TestCase("foreach (var name in new[] { \"a\", \"b\" })")]
	public async Task ViewInHandlerFix_ForAViewThatALoopCreates_IsNotOffered(string loop)
	{
		// Arrange
		var source = Source($$"""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					var stars = new VerticalStackLayout();
					{{loop}}
					{
						var star = new Label();
						SizeChanged += (_, _) => Update({|#0:star|});
						stars.Add(star);
					}

					Content = stars;
				}

				void Update(Label star)
				{
					star.Text = "a";
					Title = "rated";
				}
			}
			""");

		// Act & Assert
		await VerifyNoCodeFixAsync(source, Expected("ViewInHandler", 0, "Page", "star"));
	}

	[Test]
	public async Task ViewInHandlerFix_WhenAnotherConstructorWouldLeaveTheFieldNull_IsNotOffered()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class Page : ContentPage { public Page(string title) => AutomationId = title; public Page() { var picker = new DatePicker(); PropertyChanged += (_, _) => { {|#0:picker|}.IsVisible = true; Application.Current?.Quit(); }; Content = picker; } }"), Expected("ViewInHandler", 0, "Page", "picker"));
	}

	// The developer's IDE shows the Debug code, and the field must be there in a Release build too
	[Test]
	public async Task ParameterFix_WhenTheLastFieldIsInsideAnIfDirective_DeclaresTheFieldOutsideOfIt()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			sealed partial class Page : ContentPage
			{
			#if DEBUG
				readonly Label debugLabel = new();
			#endif

				public Page(string title)
				{
					Content = new Label().Text({|#0:title|});
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			sealed partial class Page : ContentPage
			{
				readonly string title;

			#if DEBUG
				readonly Label debugLabel = new();
			#endif

				public Page(string title)
				{
					this.title = title;
					Content = new Label().Text(title);
				}
			}
			""");
		var test = new Test
		{
			TestCode = source,
			FixedCode = fixedSource
		};
		test.SolutionTransforms.Add(static (solution, projectId) => solution.GetProject(projectId) is Project { ParseOptions: CSharpParseOptions options }
			? solution.WithProjectParseOptions(projectId, options.WithPreprocessorSymbols("DEBUG"))
			: solution);
		test.ExpectedDiagnostics.Add(Expected("KeepInField", 0, "Page", "title"));

		// Act
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);

		// Assert
		Assert.That(await GetErrorsOfReleaseBuildAsync(fixedSource), Is.Empty);
	}

	[Test]
	public async Task ParameterFix_WithCommentsAtTheEndOfLines_LeavesEachCommentOnItsLine()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int count; // number of changes

				public Page(string title)
				{ // set up
					Content = new Label().Text({|#0:title|} + count);
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int count; // number of changes
				readonly string title;

				public Page(string title)
				{ // set up
					this.title = title;
					Content = new Label().Text(title + count);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_WithACommentBehindTheBraceOfTheClass_LeavesItThere()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{ // the page
				public Page(string title) => Content = new Label().Text({|#0:title|});
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{ // the page
				readonly string title;

				public Page(string title)
				{
					this.title = title;
					Content = new Label().Text(title);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("KeepInField", 0, "Page", "title"));
	}

	[Test]
	public async Task MoveFix_WithACommentBehindTheLastStatement_WritesItOnceAndKeepsTheBlankLine()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "a";
					var label = new Label();

					Content = label.Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|}); // done
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "a";

					Content = Build(); // done
				}

				Label Build()
				{
					var label = new Label();

					return label.Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text));
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	static async Task<IEnumerable<Diagnostic>> GetErrorsOfReleaseBuildAsync(string source)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var test = new Test();
		var references = await test.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, cancellationToken);
		var compilation = CSharpCompilation.Create(
			"App",
			[CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview), cancellationToken: cancellationToken)],
			[.. references, .. test.TestState.AdditionalReferences],
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		return compilation.GetDiagnostics(cancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error);
	}

	// The testing library checks that the fixed code compiles and has no MCTM024 left
	static async Task VerifyFixAsync(string source, string fixedSource, params DiagnosticResult[] expected)
	{
		await VerifyCodeFixAsync(source, expected, fixedSource);
		await AssertGetsRebuildAsync(fixedSource);
	}

	// Compiles the sources as a Debug app does, with the real source generator
	static async Task<string> AssertGetsRebuildAsync(params string[] sources)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var test = new Test();
		var references = await test.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, cancellationToken);
		var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);
		var compilation = CSharpCompilation.Create(
			"App",
			sources.Select(source => CSharpSyntaxTree.ParseText(source, parseOptions, cancellationToken: cancellationToken)),
			[.. references, .. test.TestState.AdditionalReferences],
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		CSharpGeneratorDriver.Create([new RebuildOnHotReloadGenerator().AsSourceGenerator()], parseOptions: parseOptions).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, cancellationToken);

		var attributedClasses = output.GetSymbolsWithName(static _ => true, SymbolFilter.Type, cancellationToken)
			.OfType<INamedTypeSymbol>()
			.Where(static type => type.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "RebuildOnHotReloadAttribute"))
			.ToList();

		Assert.Multiple(() =>
		{
			Assert.That(output.GetDiagnostics(cancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(attributedClasses, Is.Not.Empty);
			Assert.That(attributedClasses.Select(static type => type.AllInterfaces.Any(static implemented => implemented.Name is "__IRebuildOnHotReload")), Has.All.True);
			// A class with a problem gets a file too, whose init accessor is empty and which doesn't run OnAppearing
			Assert.That(output.SyntaxTrees.Skip(sources.Length).Select(static tree => tree.ToString().ReplaceLineEndings("\n")).Where(static text => !text.Contains("this.OnAppearing();", StringComparison.Ordinal)), Has.None.Contains("init\n{\n}\n"));
		});

		return string.Join("\n", output.SyntaxTrees.Skip(sources.Length).Select(static tree => tree.ToString()));
	}
}