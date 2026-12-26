using System.Globalization;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.UnsupportedMenuItemAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.UnsupportedMenuItemCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.UnsupportedMenuItemCases;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.UnsupportedMenuItemSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class UnsupportedMenuItemCodeFixTests
{
	[TestCaseSource(typeof(UnsupportedMenuItemCases), nameof(UnsupportedMenuItemCases.Reported))]
	public async Task Fix_ReportedItem_UsesMenuFlyoutItem(string statements, string fixedStatements, string[] diagnostics)
	{
		// Arrange
		var source = CreatePage(statements, UnsupportedMenuItemCases.Members);
		var fixedSource = CreatePage(fixedStatements, UnsupportedMenuItemCases.Members);

		// Act & Assert
		await VerifyCodeFixAsync(source, CreateDiagnostics(diagnostics), fixedSource);
	}

	// Neither of these has a `using Microsoft.Maui.Controls;` that would name .NET MAUI's MenuFlyoutItem on its own
	[TestCase("using Item = Microsoft.Maui.Controls.MenuItem; using ContentPage = Microsoft.Maui.Controls.ContentPage; using MenuItem = Microsoft.Maui.Controls.MenuItem; using MenuBarItem = Microsoft.Maui.Controls.MenuBarItem;", "menu.Items({|#0:new Item|}());", "menu.Items(new Microsoft.Maui.Controls.MenuFlyoutItem());")]
	[TestCase("using Controls = Microsoft.Maui.Controls; using ContentPage = Microsoft.Maui.Controls.ContentPage; using MenuItem = Microsoft.Maui.Controls.MenuItem; using MenuBarItem = Microsoft.Maui.Controls.MenuBarItem;", "menu.Items({|#0:new Controls::MenuItem|}(), {|#1:new Controls.ToolbarItem|}());", "menu.Items(new Controls::MenuFlyoutItem(), new Controls.MenuFlyoutItem());")]
	public async Task Fix_AliasOrNoUsingDirective_NamesMauiMenuFlyoutItem(string usings, string statements, string fixedStatements)
	{
		// Arrange
		string[] diagnostics = statements.Contains("{|#1:", StringComparison.Ordinal) ? ["0:MenuItem", "1:ToolbarItem"] : ["0:MenuItem"];

		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statements, usings: usings), CreateDiagnostics(diagnostics), CreatePage(fixedStatements, usings: usings));
	}

	[Test]
	public async Task Fix_AppHasItsOwnMenuFlyoutItem_NamesMauiMenuFlyoutItem()
	{
		// Arrange
		const string members = "class MenuFlyoutItem { }";

		// Act & Assert
		await VerifyCodeFixAsync(
			CreatePage("menu.Items({|#0:new MenuItem|}());", members),
			CreateDiagnostics(["0:MenuItem"]),
			CreatePage("menu.Items(new Microsoft.Maui.Controls.MenuFlyoutItem());", members));
	}

	[Test]
	public async Task Fix_AppHidesTheMicrosoftNamespace_StartsTheNameAtTheGlobalNamespace()
	{
		// Arrange
		const string members = "class MenuFlyoutItem { } class Microsoft { }";

		// Act & Assert
		await VerifyCodeFixAsync(
			CreatePage("menu.Items({|#0:new MenuItem|}());", members),
			CreateDiagnostics(["0:MenuItem"]),
			CreatePage("menu.Items(new global::Microsoft.Maui.Controls.MenuFlyoutItem());", members));
	}

	[TestCase("menu.Items({|#0:new ToolbarItem|} { Order = ToolbarItemOrder.Secondary });", "ToolbarItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|} { Priority = 1 });", "ToolbarItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|}(\"New\", \"new.png\", () => { }));", "ToolbarItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|}().Order(ToolbarItemOrder.Primary));", "ToolbarItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|}().BadgeText(\"1\"));", "ToolbarItem")]
	[TestCase("menu.Items({|#0:new SwipeItem|} { BackgroundColor = Microsoft.Maui.Graphics.Colors.Red });", "SwipeItem")]
	[TestCase("menu.Items({|#0:new SwipeItem|}().Invoke(item => item.Invoked += (_, _) => { }));", "SwipeItem")]
	[TestCase("menu.Items(new SwipeItem[] { {|#0:new SwipeItem|}() });", "SwipeItem")]
	[TestCase("menu.Items({|#0:new SwipeItem|}().Bind(nameof(ViewModel.Name)));", "SwipeItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|}().Text(\"New\").Bind(nameof(ViewModel.Name)));", "ToolbarItem")]
	[TestCase("menu.Items({|#0:new SwipeItem|}().Bind(SwipeItem.IsVisibleProperty, static (ViewModel viewModel) => viewModel.IsShown));", "SwipeItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|}().Invoke(item => Show(item)));", "ToolbarItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|}().Invoke(item => item.Describe()));", "ToolbarItem")]
	public async Task Fix_WouldNotCompileOrDoSomethingElse_IsNotOffered(string statements, string typeName)
	{
		// Arrange
		const string members = """
			static void Show(MenuItem item) { }
			static void Show(MenuFlyoutItem item) { }

			class ViewModel
			{
				public string Name { get; } = "";
				public bool IsShown { get; }
			}
			""";
		var source = CreatePage(statements, members) + """

			static class AppExtensions
			{
				public static void Describe(this Microsoft.Maui.Controls.MenuItem item) { }
				public static void Describe(this Microsoft.Maui.Controls.MenuFlyoutItem item) { }
			}
			""";

		// Act & Assert
		await VerifyNoCodeFixAsync(source, CreateDiagnostics(["0:" + typeName]));
	}

	[TestCase("var item = {|#1:new ToolbarItem|}(); item.Order = ToolbarItemOrder.Primary; menu.Items({|#0:item|});", "ToolbarItem")]
	[TestCase("ToolbarItem item = {|#1:new ToolbarItem|}(); menu.Items({|#0:item|}); ToolbarItems.Add(item);", "ToolbarItem")]
	[TestCase("ToolbarItem item = {|#1:new ToolbarItem|}(), other = new ToolbarItem(); menu.Items({|#0:item|}); ToolbarItems.Add(other);", "ToolbarItem")]
	[TestCase("var item = {|#1:new SwipeItem|}(); item.Bind(nameof(Title)); menu.Items({|#0:item|});", "SwipeItem")]
	public async Task Fix_LocalIsUsedAsItsOwnType_IsNotOffered(string statements, string typeName)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(CreatePage(statements), CreateDiagnostics(["0:1:" + typeName]));
	}

	[TestCase("item.Clicked += (sender, e) => ((ToolbarItem)sender!).Text = \"Unpin\"")]
	[TestCase("item.Clicked += (sender, e) => { if (sender is ToolbarItem pin) { pin.Text = \"Unpin\"; } }")]
	[TestCase("item.Clicked += (sender, e) => { if (sender is ToolbarItem { Text: \"Pin\" }) { } }")]
	[TestCase("item.Clicked += (sender, e) => { if (sender is ToolbarItem) { } }")]
	[TestCase("item.Clicked += (sender, e) => { if (sender is not ToolbarItem) { return; } }")]
	[TestCase("item.Clicked += (sender, e) => { var pin = sender as ToolbarItem; }")]
	[TestCase("item.Clicked += (sender, e) => { var text = sender switch { ToolbarItem => \"Pin\", _ => \"\" }; }")]
	[TestCase("item.Clicked += (sender, e) => { switch (sender) { case ToolbarItem: item.Text = \"Unpin\"; break; } }")]
	public async Task Fix_HandlerExpectsTheCreatedType_IsNotOffered(string handler)
	{
		// Arrange
		var source = CreatePage("menu.Items({|#0:new ToolbarItem|}().Invoke(item => " + handler + "));");

		// Act & Assert
		await VerifyNoCodeFixAsync(source, CreateDiagnostics(["0:ToolbarItem"]));
	}

	[TestCase("var item = {|#1:new ToolbarItem|}();\n#if ANDROID\nitem.Order = ToolbarItemOrder.Secondary;\n#endif\nmenu.Items({|#0:item|});", "0:1:ToolbarItem")]
	[TestCase("var item = {|#1:new ToolbarItem|}();\n#if ANDROID\nToolbarItems.Add(item);\n#else\nmenu.Items({|#0:item|});\n#endif", "0:1:ToolbarItem")]
	[TestCase("menu.Items({|#0:new ToolbarItem|}\n{\n#if ANDROID\nPriority = 1,\n#endif\n});", "0:ToolbarItem")]
	public async Task Fix_CodeForAnotherPlatformUsesTheItem_IsNotOffered(string statements, string diagnostic)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(CreatePage(statements), CreateDiagnostics([diagnostic]));
	}

	[TestCase("\n#if !ANDROID\nmenu.Items({|#0:new MenuItem|}());\n#else\nmenu.Items(new MenuItem());\n#endif", "\n#if !ANDROID\nmenu.Items(new MenuFlyoutItem());\n#else\nmenu.Items(new MenuItem());\n#endif", "0:MenuItem")]
	[TestCase("var item = {|#1:new MenuItem|}(); menu.Items({|#0:item|});\n#if ANDROID\nnumber++;\n#endif\n", "var item = new MenuFlyoutItem(); menu.Items(item);\n#if ANDROID\nnumber++;\n#endif\n", "0:1:MenuItem")]
	public async Task Fix_CodeForAnotherPlatformLeavesTheItemAlone_UsesMenuFlyoutItem(string statements, string fixedStatements, string diagnostic)
	{
		// Act & Assert
		await VerifyCodeFixAsync(CreatePage(statements), CreateDiagnostics([diagnostic]), CreatePage(fixedStatements));
	}

	[Test]
	public async Task FixAll_ItemsInTwoFiles_ChangesOnlyTheOnesThatCanChange()
	{
		// Arrange
		const string second = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class Second
			{
				MenuBarItem Create()
				{
					var item = {|#3:new ToolbarItem|}();
					return new MenuBarItem().Items({|#2:item|}).Items({|#4:item|});
				}
			}
			""";
		const string fixedSecond = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class Second
			{
				MenuBarItem Create()
				{
					var item = new MenuFlyoutItem();
					return new MenuBarItem().Items(item).Items(item);
				}
			}
			""";

		var test = new Test
		{
			TestCode = CreatePage("menu.Items({|#0:new MenuItem|}(), {|#1:new ToolbarItem|}().Order(ToolbarItemOrder.Primary), {|#5:new SwipeItem|}());"),
			FixedCode = CreatePage("menu.Items(new MenuFlyoutItem(), {|#1:new ToolbarItem|}().Order(ToolbarItemOrder.Primary), new MenuFlyoutItem());"),
			CodeActionEquivalenceKey = UnsupportedMenuItemCodeFixProvider.UseMenuFlyoutItemEquivalenceKey
		};
		test.TestState.Sources.Add(second);
		test.FixedState.Sources.Add(fixedSecond);
		test.ExpectedDiagnostics.AddRange(CreateDiagnostics(["0:MenuItem", "1:ToolbarItem", "2:3:ToolbarItem", "4:3:ToolbarItem", "5:SwipeItem"]));
		test.FixedState.ExpectedDiagnostics.AddRange(CreateDiagnostics(["1:ToolbarItem"]));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Fix_TurkishCulture_WritesTheSameCodeAndTitle(string culture)
	{
		// Arrange
		var (previousCulture, previousUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);

		try
		{
			// Act & Assert
			await VerifyCodeFixAsync(
				CreatePage("ToolbarItem item = {|#1:new ToolbarItem|}(); menu.Items({|#0:item|});"),
				CreateDiagnostics(["0:1:ToolbarItem"]),
				CreatePage("MenuFlyoutItem item = new MenuFlyoutItem(); menu.Items(item);"));

			// Assert
			Assert.That(CodeFixResources.UseMenuFlyoutItemTitle, Is.EqualTo("Use MenuFlyoutItem"));
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}
}