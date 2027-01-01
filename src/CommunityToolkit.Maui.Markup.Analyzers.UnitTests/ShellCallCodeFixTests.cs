using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.ShellCallAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.ShellCallCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ShellCallSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class ShellCallCodeFixTests
{
	const string move = ShellCallCodeFixProvider.MoveCallEquivalenceKey;
	const string limit = ShellCallCodeFixProvider.LimitCallEquivalenceKey;
	const string remove = ShellCallCodeFixProvider.RemoveCallEquivalenceKey;
	const string removeNavigationPage = ShellCallCodeFixProvider.RemoveNavigationPageEquivalenceKey;

	// Before, after and the kind of fix. {|MCTM020:...|} marks what is reported in a library
	static readonly TestCaseData<string, string, string>[] fixes =
	[
		// From an item to the Shell
		new("this.Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300));", "this.FlyoutWidth(300).Items(new FlyoutItem());", move),
		new("this.Items(new FlyoutItem().Title(\"Home\").{|MCTM020:ShellFlyoutHeight|}(300).Items(new HomePage()), new FlyoutItem());", "this.FlyoutHeight(300).Items(new FlyoutItem().Title(\"Home\").Items(new HomePage()), new FlyoutItem());", move),
		new("this.Items(isAdmin ? [new FlyoutItem().{|MCTM020:ShellFlyoutBackdrop|}(Brush.Red), new HomePage()] : [new HomePage()]);", "this.FlyoutBackdrop(Brush.Red).Items(isAdmin ? [new FlyoutItem(), new HomePage()] : [new HomePage()]);", move),
		new("""
			this
				.FlyoutIsPresented(false)
				.Items(
					new FlyoutItem()
						.Title("Home") // the start page
						.{|MCTM020:ShellFlyoutWidth|}(300)
						.Items(new HomePage()));
			""", """
			this
				.FlyoutIsPresented(false)
				.FlyoutWidth(300)
				.Items(
					new FlyoutItem()
						.Title("Home") // the start page
						.Items(new HomePage()));
			""", move),
		// The next call must not become part of the comment
		new("this.Items(new FlyoutItem()\n\t.Title(\"Home\") // the start page\n\t.{|MCTM020:ShellFlyoutWidth|}(300).Icon(\"home.png\"));", "this.FlyoutWidth(300).Items(new FlyoutItem()\n\t.Title(\"Home\") // the start page\n\t.Icon(\"home.png\"));", move),
		// From a page to its own ShellContent
		new("new ShellContent().Title(\"Home\").Content(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red));", "new ShellContent().Title(\"Home\").ShellTabBarTitleColor(Colors.Red).Content(new HomePage());", move),
		new("new ShellContent().Content(new HomePage().{|MCTM020:ShellFlyoutItemIsVisible|}(false));", "new ShellContent().FlyoutItemIsVisible(false).Content(new HomePage());", move),
		new("new ShellContent().Content(new HomePage().{|MCTM020:Route|}(\"home\"));", "new ShellContent().Route(\"home\").Content(new HomePage());", move),
		new("this.Items(new HomePage().{|MCTM020:Route|}(\"home\"), new DetailPage());", "this.Items(((ShellContent)new HomePage()).Route(\"home\"), new DetailPage());", move),
		new("this.Items(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red).Padding(12).{|MCTM020:Route|}(\"home\"));", "this.Items(((ShellContent)new HomePage().Padding(12)).ShellTabBarTitleColor(Colors.Red).Route(\"home\"));", move),
		new("new Tab().Items(((ShellContent)new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red)).Route(\"home\"));", "new Tab().Items(((ShellContent)new HomePage()).Route(\"home\").ShellTabBarTitleColor(Colors.Red));", move),
		// To the platforms where it works
		new("new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300).Title(\"Home\");", "new FlyoutItem().Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } }).Title(\"Home\");", limit),
		new("new TabBar().{|MCTM020:ShellFlyoutHeight|}(300);", "new TabBar().Invoke(tabBar => { if (!OperatingSystem.IsAndroid()) { tabBar.ShellFlyoutHeight(300); } });", limit),
		new("new FlyoutItem().{|MCTM020:ShellFlyoutBackdrop|}(isAdmin ? Brush.Red : null);", "new FlyoutItem().Invoke(flyoutItem => { if (!OperatingSystem.IsWindows()) { flyoutItem.ShellFlyoutBackdrop(isAdmin ? Brush.Red : null); } });", limit),
		new("new ShellContent().{|MCTM020:ShellSearchHandler|}(search);", "new ShellContent().Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(search); } });", limit),
		new("double flyoutItem = 300; new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(flyoutItem);", "double flyoutItem = 300; new FlyoutItem().Invoke(flyoutItem1 => { if (OperatingSystem.IsIOS()) { flyoutItem1.ShellFlyoutWidth(flyoutItem); } });", limit),
		new("FlyoutItem? item = null; item?.{|MCTM020:ShellFlyoutWidth|}(300);", "FlyoutItem? item = null; item?.Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } });", limit),
		new("var item = new FlyoutItem();\nitem.{|MCTM020:ShellFlyoutWidth|}(300);", "var item = new FlyoutItem();\nif (OperatingSystem.IsIOS())\n{\n\titem.ShellFlyoutWidth(300);\n}", limit),
		new("var item = new FlyoutItem(); item.{|MCTM020:ShellFlyoutWidth|}(300);", "var item = new FlyoutItem(); if (OperatingSystem.IsIOS()) { item.ShellFlyoutWidth(300); }", limit),
		new("var item = new FlyoutItem();\nif (isAdmin)\n\titem.{|MCTM020:ShellFlyoutWidth|}(300);\nelse\n\titem.Title(\"Home\");", "var item = new FlyoutItem();\nif (isAdmin)\n\titem.Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } });\nelse\n\titem.Title(\"Home\");", limit),
		new("var item = new FlyoutItem();\nitem.{|MCTM020:ShellFlyoutBackdrop|}(\n\tBrush.Red);", "var item = new FlyoutItem();\nif (!OperatingSystem.IsWindows())\n{\n\titem.ShellFlyoutBackdrop(\n\t\tBrush.Red);\n}", limit),
		new("this.startItem.{|MCTM020:ShellFlyoutWidth|}(300);", "if (OperatingSystem.IsIOS())\n{\n\tthis.startItem.ShellFlyoutWidth(300);\n}", limit),
		// An event handler needs no Invoke, and one with an await can't have it
		new("new Button().OnClicked((_, _) => startItem.{|MCTM020:ShellFlyoutWidth|}(300));", "new Button().OnClicked((_, _) => { if (OperatingSystem.IsIOS()) { startItem.ShellFlyoutWidth(300); } });", limit),
		new("new Button().OnClicked(async (_, _) => startItem.{|MCTM020:ShellFlyoutWidth|}(await GetWidth()));", "new Button().OnClicked(async (_, _) => { if (OperatingSystem.IsIOS()) { startItem.ShellFlyoutWidth(await GetWidth()); } });", limit),
		new("Func<FlyoutItem> create = () => startItem.{|MCTM020:ShellFlyoutWidth|}(300);", "Func<FlyoutItem> create = () => startItem.Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } });", limit),
		// No object above it, and no platform where it works
		new("new Grid().{|MCTM020:ShellNavBarIsVisible|}(false).Padding(12);", "new Grid().Padding(12);", remove),
		new("this.{|MCTM020:ShellPresentationMode|}(PresentationMode.Modal);\nthis.Padding(12);", "this.Padding(12);", remove),
		// The next call must not become part of the comment
		new("new Grid()\n\t.Spacing(12) // as on every page\n\t.{|MCTM020:ShellNavBarIsVisible|}(false).Padding(24);", "new Grid()\n\t.Spacing(12) // as on every page\n\t.Padding(24);", remove),
		new("new SearchHandler().{|MCTM019:ShellBackgroundColor|}(Colors.Red).Placeholder(\"Search\");", "new SearchHandler().Placeholder(\"Search\");", remove),
		new("new ShellContent().Content({|MCTM019:new NavigationPage(new HomePage().Padding(12))|});", "new ShellContent().Content(new HomePage().Padding(12));", removeNavigationPage),
		new("new ShellContent().Content(\n\t// The start page\n\t{|MCTM019:new NavigationPage(new HomePage())|});", "new ShellContent().Content(\n\t// The start page\n\tnew HomePage());", removeNavigationPage),
		new("new ShellContent().ContentTemplate(() => {|MCTM019:new NavigationPage(new HomePage().Padding(12))|});", "new ShellContent().ContentTemplate(() => new HomePage().Padding(12));", removeNavigationPage)
	];

	[TestCaseSource(nameof(fixes))]
	public async Task Fix_InALibrary_WritesCodeThatNoBuildReports(string code, string fixedCode, string equivalenceKey)
	{
		// Act & Assert
		await VerifyFixAsync(CreateShell(code), CreateShell(fixedCode), equivalenceKey, null);
		foreach (var symbol in PlatformSymbols)
		{
			await VerifyAsync(CreateShell(fixedCode), symbol);
		}
	}

	[TestCase("ANDROID", "this.Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300));", "this.FlyoutWidth(300).Items(new FlyoutItem());", move)]
	[TestCase("ANDROID", "this.Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300));", "this.Items(new FlyoutItem().Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } }));", limit)]
	[TestCase("WINDOWS", "new FlyoutItem().{|MCTM020:ShellFlyoutBackdrop|}(Brush.Red);", "new FlyoutItem().Invoke(flyoutItem => { if (!OperatingSystem.IsWindows()) { flyoutItem.ShellFlyoutBackdrop(Brush.Red); } });", limit)]
	[TestCase("IOS", "new ShellContent().{|MCTM020:ShellSearchHandler|}(search);", "new ShellContent().Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(search); } });", limit)]
	[TestCase("MACCATALYST", "new ShellContent().Content(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red));", "new ShellContent().ShellTabBarTitleColor(Colors.Red).Content(new HomePage());", move)]
	[TestCase("ANDROID", "this\n#if ANDROID\n\t.FlyoutBackgroundColor(Colors.White)\n#endif\n\t.Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300));", "this\n#if ANDROID\n\t.FlyoutBackgroundColor(Colors.White)\n#endif\n\t.FlyoutWidth(300)\n\t.Items(new FlyoutItem());", move)]
	public async Task Fix_InAnAppsBuildForOnePlatform_WritesTheSameCodeAsInALibrary(string symbol, string code, string fixedCode, string equivalenceKey)
	{
		// Act & Assert
		await VerifyFixAsync(CreateShell(code), CreateShell(fixedCode), equivalenceKey, symbol);
		await VerifyFixAsync(CreateShell(code), CreateShell(fixedCode), equivalenceKey, null);
	}

	// Two items can have different values
	[TestCase("this.Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300), new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(200));", move)]
	[TestCase("this.FlyoutWidth(200).Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300));", move)]
	[TestCase("this.FlyoutWidth(200); this.Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300));", move)]
	[TestCase("new ShellContent().ShellTabBarTitleColor(Colors.Blue).Content(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red));", move)]
	[TestCase("this.Items(((ShellContent)new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red)).ShellTabBarTitleColor(Colors.Blue));", move)]
	// The Shell isn't in sight
	[TestCase("new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300);", move)]
	// Moved to the Shell, it would count for every page
	[TestCase("this.Items(new ShellContent().{|MCTM020:ShellBackButtonBehavior|}(new BackButtonBehavior()));", move)]
	[TestCase("this.Items(new TabBar().{|MCTM020:ShellItemTemplate|}(new DataTemplate()));", move)]
	// It works on no platform
	[TestCase("new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red);", limit)]
	// It works on other platforms, or an iOS bar changes without it
	[TestCase("new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300);", remove)]
	[TestCase("new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red);", remove)]
	[TestCase("new Tab().{|MCTM020:ShellFlyoutWidth|}(300);", remove)]
	// The comment would swallow the semicolon
	[TestCase("new Label()\n\t.Text(\"Home\") // the title\n\t.{|MCTM020:ShellBackgroundColor|}(Colors.Red);", remove)]
	// The comment is about the call, and would describe another one
	[TestCase("this.Items(new FlyoutItem()\n\t.Title(\"Home\")\n\t.{|MCTM020:ShellFlyoutWidth|}(300)); // wide enough for the names", move)]
	// The comment would go too
	[TestCase("// Opens from below\nthis.{|MCTM020:ShellPresentationMode|}(PresentationMode.Modal);", remove)]
	[TestCase("new Grid()\n\t// Its own bar\n\t.{|MCTM020:ShellNavBarIsVisible|}(false)\n\t.Padding(12);", remove)]
	[TestCase("this.Items(new FlyoutItem()\n\t.{|MCTM020:ShellFlyoutWidth|}(300) // wide enough for the names\n\t.Title(\"Home\"));", move)]
	[TestCase("new ShellContent().Content({|MCTM019:new NavigationPage(\n\t// The start page\n\tnew HomePage())|});", removeNavigationPage)]
	// Set in another way
	[TestCase("FlyoutWidth = 200; this.Items(new FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300));", move)]
	[TestCase("new ShellContent { Route = \"start\" }.Content(new HomePage().{|MCTM020:Route|}(\"home\"));", move)]
	[TestCase("var home = new ShellContent().Route(\"start\"); home.Content(new HomePage().{|MCTM020:Route|}(\"home\"));", move)]
	// The other page would get it too
	[TestCase("new ShellContent().Content(isAdmin ? new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red) : new DetailPage());", move)]
	[TestCase("new ShellContent().Content({|MCTM019:new NavigationPage()|});", removeNavigationPage)]
	[TestCase("new ShellContent().Content({|MCTM019:new NavigationPage(new HomePage()) { BarTextColor = Colors.Red }|});", removeNavigationPage)]
	[TestCase("new ShellContent().Content({|MCTM019:new AppNavigationPage()|});", removeNavigationPage)]
	public async Task Fix_WhereItCouldChangeSomethingElse_IsNotOffered(string code, string equivalenceKey)
	{
		// Act & Assert
		await VerifyFixAsync(CreateShell(code), CreateShell(code), equivalenceKey, null);
	}

	// The value would count on other platforms too, or the code wouldn't compile there
	[TestCase("this.Items(new FlyoutItem()\n#if ANDROID\n, new FlyoutItem().Title(\"Print\").{|MCTM020:ShellFlyoutWidth|}(300)\n#endif\n);")]
	[TestCase("new ShellContent().Content(new HomePage()\n#if ANDROID\n\t.Padding(12)\n\t.{|MCTM020:ShellTabBarTitleColor|}(Colors.Red)\n#endif\n);")]
	[TestCase("this.Items(new HomePage()\n\t.{|MCTM020:Route|}(\"home\")\n#if ANDROID\n\t.Padding(12)\n#endif\n);")]
	public async Task Fix_ThatWouldLeaveOrEnterAnIfDirective_IsNotOffered(string code)
	{
		// Act & Assert
		await VerifyFixAsync(CreateShell(code), CreateShell(code), move, "ANDROID");
	}

	[Test]
	public async Task Fix_ControlWithARouteOfItsOwn_OffersNoRemoval()
	{
		// Arrange
		var source = CreateShell("new NavigationTile().{|MCTM020:Route|}(\"details\");", "class NavigationTile : ContentView { public string? Route { get; set; } }");

		// Act & Assert
		await VerifyFixAsync(source, source, remove, null);
	}

	[TestCase("#if ANDROID\nnew FlyoutItem().{|MCTM020:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("new FlyoutItem()\n#if ANDROID\n\t.{|MCTM020:ShellFlyoutWidth|}(300)\n#endif\n\t.Title(\"Home\");")]
	public async Task Fix_InsideTheDirectiveForOnePlatform_OffersNoCheck(string code)
	{
		// Arrange
		var source = CreateShell(code);

		// Act & Assert
		await VerifyFixAsync(source, source, limit, "ANDROID");
	}

	[Test]
	public async Task Fix_WithoutUsingSystem_WritesTheFullName()
	{
		// Arrange
		const string before = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class Tabs { object A() => new TabBar().{|MCTM020:ShellFlyoutWidth|}(300); }";
		const string after = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class Tabs { object A() => new TabBar().Invoke(tabBar => { if (System.OperatingSystem.IsIOS()) { tabBar.ShellFlyoutWidth(300); } }); }";

		// Act & Assert
		await VerifyFixAsync(before, after, limit, null);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Fix_TurkishCulture_WritesTheSameNamesAndMessage(string culture)
	{
		// Arrange
		using var _ = new TypedBindingContextTypeCultureTests.CultureScope(culture);
		const string members = "class InboxItem : FlyoutItem;";
		var before = CreateShell("new InboxItem().{|#0:ShellFlyoutWidth|}(300.5);", members);
		var after = CreateShell("new InboxItem().Invoke(inboxItem => { if (OperatingSystem.IsIOS()) { inboxItem.ShellFlyoutWidth(300.5); } });", members);

		// Act & Assert
		await VerifyFixAsync(before, after, limit, null, Ignored("ShellFlyoutWidth", "InboxItem", "Android and Windows", "the Shell, or limit the call with OperatingSystem.IsIOS()"));
	}

	static readonly string loginPage = """
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		class LoginPage : ContentPage
		{
			readonly Color accentColor = Colors.Blue;

			public LoginPage()
			{
				this.Padding(12);
				this.{|MCTM020:ShellTabBarBackgroundColor|}(Colors.Red);
			}
		}
		""".ReplaceLineEndings("\n");

	static readonly string appShell = """
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		class AppShell : Shell
		{
			public AppShell() => this.Items(
				new ShellContent()
					.Title("Log in")
					.ContentTemplate<LoginPage>());
		}
		""".ReplaceLineEndings("\n");

	[Test]
	public async Task Fix_InAPageConstructor_MovesTheCallToTheShellContentInTheOtherFile()
	{
		// Arrange
		var test = new Test
		{
			CodeActionEquivalenceKey = move,
			// MCTM020 has two messages
			MarkupOptions = MarkupOptions.UseFirstDescriptor,
			TestState = { Sources = { loginPage, appShell } },
			FixedState =
			{
				Sources =
				{
					loginPage.Replace("\t\tthis.{|MCTM020:ShellTabBarBackgroundColor|}(Colors.Red);\n", "", StringComparison.Ordinal),
					appShell.Replace("\t\t\t.ContentTemplate", "\t\t\t.ShellTabBarBackgroundColor(Colors.Red)\n\t\t\t.ContentTemplate", StringComparison.Ordinal)
				}
			}
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	// The value exists only in the page, or it isn't clear which ShellContent is meant
	[TestCase("(Colors.Red)", "(accentColor)", "", "")]
	// The Shell has a BackgroundColor of its own
	[TestCase("(Colors.Red)", "(BackgroundColor)", "", "")]
	[TestCase("", "", ".ContentTemplate<LoginPage>()", ".ContentTemplate<LoginPage>(), new ShellContent().ContentTemplate<LoginPage>()")]
	[TestCase("", "", ".ContentTemplate<LoginPage>()", ".ShellTabBarBackgroundColor(Colors.Blue).ContentTemplate<LoginPage>()")]
	[TestCase("", "", ".ContentTemplate<LoginPage>()", ".ContentTemplate(new DataTemplate(static () => new LoginPage()))")]
	// Another platform can show the page from the other branch
	[TestCase("", "", ".ContentTemplate<LoginPage>()", "\n#if !ANDROID\n\t\t\t.ContentTemplate<LoginPage>()\n#else\n\t\t\t.ContentTemplate<LoginPage>()\n#endif\n\t\t\t")]
	[TestCase("public LoginPage()", "public LoginPage(string name) => Title = name; public LoginPage()", "", "")]
	public async Task Fix_InAPageConstructorWithoutACertainTarget_IsNotOffered(string pageCode, string changedPageCode, string shellCode, string changedShellCode)
	{
		// Arrange
		var page = pageCode.Length is 0 ? loginPage : loginPage.Replace(pageCode, changedPageCode, StringComparison.Ordinal);
		var shell = shellCode.Length is 0 ? appShell : appShell.Replace(shellCode, changedShellCode, StringComparison.Ordinal);
		var test = new Test
		{
			CodeActionEquivalenceKey = move,
			// MCTM020 has two messages
			MarkupOptions = MarkupOptions.UseFirstDescriptor,
			TestState = { Sources = { page, shell } },
			FixedState = { Sources = { page, shell } }
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase(move)]
	[TestCase(limit)]
	[TestCase(remove)]
	public async Task FixAll_AppForFourPlatforms_ChangesEveryProjectTheSameWay(string equivalenceKey)
	{
		// Arrange
		var page = """
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			using Microsoft.Maui.Graphics;

			class LoginPage : ContentPage
			{
				public LoginPage()
				{
					this.ShellTabBarBackgroundColor(Colors.Red);
					this.ShellFlyoutItemIsVisible(false);
					this.Content(new Grid().ShellNavBarIsVisible(false));
				}
			}
			""".ReplaceLineEndings("\n");
		var shell = """
			using System;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			using Microsoft.Maui.Graphics;

			class HomePage : ContentPage;

			class AppShell : Shell
			{
				public AppShell() => this
					.Items(
						new FlyoutItem()
							.ShellFlyoutWidth(300)
							.ShellFlyoutHeight(400)
			#if WINDOWS
							.Title("Windows")
			#endif
							.ShellFlyoutBackdrop(Brush.Red)
							.Items(new HomePage().ShellTabBarTitleColor(Colors.Red).Route("home")),
						new ShellContent().ShellSearchHandler(new SearchHandler()).ContentTemplate<LoginPage>());
			}
			""".ReplaceLineEndings("\n");
		using var workspace = new AdhocWorkspace();
		var solution = workspace.CurrentSolution;
		foreach (var symbol in PlatformSymbols.OfType<string>())
		{
			var project = await ObjectInitializerWorkspace.CreateProjectInfo($"App {symbol}", symbol);
			solution = solution.AddProject(project)
				.AddDocument(DocumentId.CreateNewId(project.Id), "LoginPage.cs", SourceText.From(page), filePath: "LoginPage.cs")
				.AddDocument(DocumentId.CreateNewId(project.Id), "AppShell.cs", SourceText.From(shell), filePath: "AppShell.cs");
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);
		var (fixedPage, fixedShell) = equivalenceKey switch
		{
			move => (
				page.Replace("		this.ShellTabBarBackgroundColor(Colors.Red);\n		this.ShellFlyoutItemIsVisible(false);\n", "", StringComparison.Ordinal),
				shell
					.Replace("				.ShellFlyoutWidth(300)\n				.ShellFlyoutHeight(400)\n", "", StringComparison.Ordinal)
					.Replace("				.ShellFlyoutBackdrop(Brush.Red)\n", "", StringComparison.Ordinal)
					.Replace("		.Items(\n", "		.FlyoutWidth(300)\n		.FlyoutHeight(400)\n		.FlyoutBackdrop(Brush.Red)\n		.Items(\n", StringComparison.Ordinal)
					.Replace("new HomePage().ShellTabBarTitleColor(Colors.Red).Route(\"home\")", "((ShellContent)new HomePage()).ShellTabBarTitleColor(Colors.Red).Route(\"home\")", StringComparison.Ordinal)
					.Replace(".ContentTemplate<LoginPage>()", ".ShellTabBarBackgroundColor(Colors.Red).FlyoutItemIsVisible(false).ContentTemplate<LoginPage>()", StringComparison.Ordinal)),
			limit => (page, shell
				.Replace(".ShellFlyoutWidth(300)", ".Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } })", StringComparison.Ordinal)
				.Replace(".ShellFlyoutHeight(400)", ".Invoke(flyoutItem => { if (!OperatingSystem.IsAndroid()) { flyoutItem.ShellFlyoutHeight(400); } })", StringComparison.Ordinal)
				.Replace(".ShellFlyoutBackdrop(Brush.Red)", ".Invoke(flyoutItem => { if (!OperatingSystem.IsWindows()) { flyoutItem.ShellFlyoutBackdrop(Brush.Red); } })", StringComparison.Ordinal)
				.Replace(".ShellSearchHandler(new SearchHandler())", ".Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(new SearchHandler()); } })", StringComparison.Ordinal)),
			_ => (
				page.Replace("		this.ShellFlyoutItemIsVisible(false);\n", "", StringComparison.Ordinal).Replace(".ShellNavBarIsVisible(false)", "", StringComparison.Ordinal),
				shell.Replace(".Route(\"home\")", "", StringComparison.Ordinal))
		};

		// Act
		await FixAllAsync(workspace, equivalenceKey);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			foreach (var project in workspace.CurrentSolution.Projects)
			{
				var texts = await Task.WhenAll(project.Documents.Select(static async document => (await document.GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString()));
				Assert.That(texts, Is.EqualTo(new[] { fixedPage, fixedShell }), project.Name);
			}
		}
	}

	[Test]
	public async Task FixAll_FixThatBreaksOnePlatformsBuild_ChangesTheFileForEveryPlatformOrNotAtAll()
	{
		// Arrange
		// Only Android's build could write OperatingSystem without its namespace
		var code = """
			#if ANDROID
			using System;
			#endif
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class Tabs
			{
				object Create() => new FlyoutItem().ShellFlyoutWidth(300);
			}
			""".ReplaceLineEndings("\n");
		var fixedCode = code.Replace(".ShellFlyoutWidth(300)", ".Invoke(flyoutItem => { if (System.OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } })", StringComparison.Ordinal);
		using var workspace = new AdhocWorkspace();
		var solution = workspace.CurrentSolution;
		foreach (var symbol in PlatformSymbols.OfType<string>())
		{
			var project = await ObjectInitializerWorkspace.CreateProjectInfo($"App {symbol}", symbol);
			solution = solution.AddProject(project).AddDocument(DocumentId.CreateNewId(project.Id), "Tabs.cs", SourceText.From(code), filePath: "Tabs.cs");
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);

		// Act
		await FixAllAsync(workspace, limit);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			foreach (var project in workspace.CurrentSolution.Projects)
			{
				var text = await project.Documents.Single().GetTextAsync(TestContext.CurrentContext.CancellationToken);
				Assert.That(text.ToString(), Is.EqualTo(fixedCode), project.Name);
			}
		}
	}

	static async Task FixAllAsync(AdhocWorkspace workspace, string equivalenceKey)
	{
		var fixer = new ShellCallCodeFixProvider();
		var context = new FixAllContext(workspace.CurrentSolution.Projects.First().Documents.First(), fixer, FixAllScope.Solution, equivalenceKey, fixer.FixableDiagnosticIds, new ShellCallDiagnosticProvider(), TestContext.CurrentContext.CancellationToken);
		var fixAll = await fixer.GetFixAllProvider().GetFixAsync(context) ?? throw new InvalidOperationException("Nothing to fix");
		var operations = await fixAll.GetOperationsAsync(workspace.CurrentSolution, new Progress<CodeAnalysisProgress>(), TestContext.CurrentContext.CancellationToken);

		Assert.That(workspace.TryApplyChanges(operations.OfType<ApplyChangesOperation>().Single().ChangedSolution), Is.True);
	}

	sealed class ShellCallDiagnosticProvider : FixAllContext.DiagnosticProvider
	{
		public override async Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken)
		{
			var compilation = await project.GetCompilationAsync(cancellationToken) ?? throw new InvalidOperationException($"{project.Name} has no compilation");
			return await compilation.WithAnalyzers([new ShellCallAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);
		}

		public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
		{
			var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
			return (await GetAllDiagnosticsAsync(document.Project, cancellationToken)).Where(diagnostic => diagnostic.Location.SourceTree == syntaxTree);
		}

		public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Diagnostic>>([]);
	}
}