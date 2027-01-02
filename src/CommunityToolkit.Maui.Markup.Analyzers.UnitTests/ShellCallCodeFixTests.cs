using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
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
		new("this.Items(new ShellContent().ShellTabBarTitleColor(Colors.Blue).Content(new HomePage()), new ShellContent().Content(new DetailPage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red)));", "this.Items(new ShellContent().ShellTabBarTitleColor(Colors.Blue).Content(new HomePage()), new ShellContent().ShellTabBarTitleColor(Colors.Red).Content(new DetailPage()));", move),
		new("new ShellContent().Title(\"Home\").Content(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red));", "new ShellContent().Title(\"Home\").ShellTabBarTitleColor(Colors.Red).Content(new HomePage());", move),
		new("new ShellContent().Content(new HomePage().{|MCTM020:ShellFlyoutItemIsVisible|}(false));", "new ShellContent().FlyoutItemIsVisible(false).Content(new HomePage());", move),
		new("this.Items(new HomePage().{|MCTM020:ShellFlyoutItemIsVisible|}(false), new DetailPage());", "this.Items(((ShellContent)new HomePage()).FlyoutItemIsVisible(false), new DetailPage());", move),
		new("this.Items(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red).Padding(12).{|MCTM020:ShellFlyoutItemIsVisible|}(false));", "this.Items(((ShellContent)new HomePage().Padding(12)).ShellTabBarTitleColor(Colors.Red).FlyoutItemIsVisible(false));", move),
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
		// A line of the string must not get the indentation of the code
		new("var content = new ShellContent();\ncontent.{|MCTM020:ShellSearchHandler|}(new SearchHandler().Placeholder(@\"Search\nnews\"));", "var content = new ShellContent();\nif (OperatingSystem.IsWindows())\n{\n\tcontent.ShellSearchHandler(new SearchHandler().Placeholder(@\"Search\nnews\"));\n}", limit),
		// An event handler needs no Invoke, and one with an await can't have it
		new("new Button().OnClicked((_, _) => startItem.{|MCTM020:ShellFlyoutWidth|}(300));", "new Button().OnClicked((_, _) => { if (OperatingSystem.IsIOS()) { startItem.ShellFlyoutWidth(300); } });", limit),
		new("new Button().OnClicked(async (_, _) => startItem.{|MCTM020:ShellFlyoutWidth|}(await GetWidth()));", "new Button().OnClicked(async (_, _) => { if (OperatingSystem.IsIOS()) { startItem.ShellFlyoutWidth(await GetWidth()); } });", limit),
		new("Func<FlyoutItem> create = () => startItem.{|MCTM020:ShellFlyoutWidth|}(300);", "Func<FlyoutItem> create = () => startItem.Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } });", limit),
		// A variable that the call declares can't be used outside it
		new("new ShellContent().{|MCTM020:ShellSearchHandler|}(new SearchHandler().Assign(out var found));", "new ShellContent().Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(new SearchHandler().Assign(out var found)); } });", limit),
		new("new ShellContent().{|MCTM020:ShellSearchHandler|}(new SearchHandler().Assign(out SearchHandler found));", "new ShellContent().Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(new SearchHandler().Assign(out SearchHandler found)); } });", limit),
		new("new Grid().{|MCTM020:ShellTitleView|}(new Label().Assign(out var title));", "new Grid();", remove),
		new("new Grid().{|MCTM020:ShellTitleView|}(new Label().Assign(out Label title));", "new Grid();", remove),
		// No object above it, and no platform where it works
		new("new Grid().{|MCTM020:ShellNavBarIsVisible|}(false).Padding(12);", "new Grid().Padding(12);", remove),
		new("this.{|MCTM020:ShellPresentationMode|}(PresentationMode.Modal);\nthis.Padding(12);", "this.Padding(12);", remove),
		// The next call must not become part of the comment
		new("new Grid()\n\t.Spacing(12) // as on every page\n\t.{|MCTM020:ShellNavBarIsVisible|}(false).Padding(24);", "new Grid()\n\t.Spacing(12) // as on every page\n\t.Padding(24);", remove),
		new("new SearchHandler().{|MCTM019:ShellBackgroundColor|}(Colors.Red).Placeholder(\"Search\");", "new SearchHandler().Placeholder(\"Search\");", remove),
		new("new ShellContent().Content({|MCTM019:new NavigationPage(new HomePage().Padding(12))|});", "new ShellContent().Content(new HomePage().Padding(12));", removeNavigationPage),
		new("new ShellContent().Content(\n\t// The start page\n\t{|MCTM019:new NavigationPage(new HomePage())|});", "new ShellContent().Content(\n\t// The start page\n\tnew HomePage());", removeNavigationPage),
		new("new ShellContent().ContentTemplate(() => {|MCTM019:new NavigationPage(new HomePage().Padding(12))|});", "new ShellContent().ContentTemplate(() => new HomePage().Padding(12));", removeNavigationPage),
		new("new ShellContent().Content(isAdmin ? {|MCTM019:new NavigationPage(new HomePage())|} : new DetailPage());", "new ShellContent().Content(isAdmin ? new HomePage() : new DetailPage());", removeNavigationPage),
		new("new ShellContent().Content(isAdmin switch { true => {|MCTM019:new NavigationPage(new HomePage())|}, _ => new DetailPage() });", "new ShellContent().Content(isAdmin switch { true => new HomePage(), _ => new DetailPage() });", removeNavigationPage),
		new("new ShellContent().ContentTemplate(() => isAdmin ? {|MCTM019:new NavigationPage(new HomePage())|} : new DetailPage());", "new ShellContent().ContentTemplate(() => isAdmin ? new HomePage() : new DetailPage());", removeNavigationPage),
		new("new ShellContent().Content(isAdmin ? {|MCTM019:new NavigationPage(new HomePage())|} : {|MCTM019:new NavigationPage(new DetailPage())|});", "new ShellContent().Content(isAdmin ? new HomePage() : new DetailPage());", removeNavigationPage)
	];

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
	[TestCase("var content = new ShellContent(); Shell.SetTabBarTitleColor(content, Colors.Blue); content.Content(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red));", move)]
	[TestCase("var content = new ShellContent(); SetTabBarTitleColor(content, Colors.Blue); content.Content(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red));", move)]
	[TestCase("var content = new ShellContent(); content.SetValue(Shell.TabBarTitleColorProperty, Colors.Blue); content.Content(new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red));", move)]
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
	[TestCase("new ShellContent { FlyoutItemIsVisible = true }.Content(new HomePage().{|MCTM020:ShellFlyoutItemIsVisible|}(false));", move)]
	[TestCase("var home = new ShellContent().FlyoutItemIsVisible(true); home.Content(new HomePage().{|MCTM020:ShellFlyoutItemIsVisible|}(false));", move)]
	// The other page would get it too
	[TestCase("new ShellContent().Content(isAdmin ? new HomePage().{|MCTM020:ShellTabBarTitleColor|}(Colors.Red) : new DetailPage());", move)]
	[TestCase("new ShellContent().Content({|MCTM019:new NavigationPage()|});", removeNavigationPage)]
	[TestCase("new ShellContent().Content({|MCTM019:new NavigationPage(new HomePage()) { BarTextColor = Colors.Red }|});", removeNavigationPage)]
	[TestCase("new ShellContent().Content({|MCTM019:new AppNavigationPage()|});", removeNavigationPage)]
	[TestCase("new ShellContent().Content({|MCTM019:(NavigationPage)unknownPage|});", removeNavigationPage)]
	// The field would stay empty where the call no longer runs
	[TestCase("new ShellContent().{|MCTM020:ShellSearchHandler|}(new SearchHandler().Assign(out found));", limit, "SearchHandler found = null!;")]
	[TestCase("new Grid().{|MCTM020:ShellTitleView|}(new Label().Assign(out title));", remove, "Label title = null!;")]
	[TestCase("new ShellContent().{|MCTM020:ShellSearchHandler|}(found = new SearchHandler());", limit, "SearchHandler found = null!;")]
	[TestCase("new Grid().{|MCTM020:ShellTitleView|}(title = new Label());", remove, "Label title = null!;")]
	public async Task Fix_WhereItCouldChangeSomethingElse_IsNotOffered(string code, string equivalenceKey, string members = "")
	{
		// Act & Assert
		await VerifyFixAsync(CreateShell(code, members), CreateShell(code, members), equivalenceKey, null);
	}

	// The value would count on other platforms too, or the code wouldn't compile there
	[TestCase("this.Items(new FlyoutItem()\n#if ANDROID\n, new FlyoutItem().Title(\"Print\").{|MCTM020:ShellFlyoutWidth|}(300)\n#endif\n);")]
	[TestCase("new ShellContent().Content(new HomePage()\n#if ANDROID\n\t.Padding(12)\n\t.{|MCTM020:ShellTabBarTitleColor|}(Colors.Red)\n#endif\n);")]
	[TestCase("this.Items(new HomePage()\n\t.{|MCTM020:ShellTabBarTitleColor|}(Colors.Red)\n#if ANDROID\n\t.Padding(12)\n#endif\n);")]
	public async Task Fix_ThatWouldLeaveOrEnterAnIfDirective_IsNotOffered(string code)
	{
		// Act & Assert
		await VerifyFixAsync(CreateShell(code), CreateShell(code), move, "ANDROID");
	}

	[Test]
	public async Task Fix_OfACallInsideAnIfDirective_OffersNoRemoval()
	{
		// Arrange
		var source = CreateShell("new Grid()\n#if ANDROID\n\t.{|MCTM020:ShellNavBarIsVisible|}(false)\n#endif\n\t.Padding(12);");

		// Act & Assert
		await VerifyFixAsync(source, source, remove, "ANDROID");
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

	[Test]
	public async Task Fix_CodeIndentedWithSpaces_IndentsTheCheckWithSpaces()
	{
		// Arrange
		const string before = """
			using System;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class Tabs
			{
			    void Configure(FlyoutItem item)
			    {
			        item.{|MCTM020:ShellFlyoutWidth|}(
			            300);
			    }
			}
			""";
		const string after = """
			using System;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class Tabs
			{
			    void Configure(FlyoutItem item)
			    {
			        if (OperatingSystem.IsIOS())
			        {
			            item.ShellFlyoutWidth(
			                300);
			        }
			    }
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before.ReplaceLineEndings("\n"), after.ReplaceLineEndings("\n"), limit, null);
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
							.Items(new HomePage().ShellTabBarTitleColor(Colors.Red).ShellItemTemplate(new DataTemplate())),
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
					.Replace("new HomePage().ShellTabBarTitleColor(Colors.Red).ShellItemTemplate(new DataTemplate())", "((ShellContent)new HomePage()).ShellTabBarTitleColor(Colors.Red).ShellItemTemplate(new DataTemplate())", StringComparison.Ordinal)
					.Replace(".ContentTemplate<LoginPage>()", ".ShellTabBarBackgroundColor(Colors.Red).FlyoutItemIsVisible(false).ContentTemplate<LoginPage>()", StringComparison.Ordinal)),
			limit => (page, shell
				.Replace(".ShellFlyoutWidth(300)", ".Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } })", StringComparison.Ordinal)
				.Replace(".ShellFlyoutHeight(400)", ".Invoke(flyoutItem => { if (!OperatingSystem.IsAndroid()) { flyoutItem.ShellFlyoutHeight(400); } })", StringComparison.Ordinal)
				.Replace(".ShellFlyoutBackdrop(Brush.Red)", ".Invoke(flyoutItem => { if (!OperatingSystem.IsWindows()) { flyoutItem.ShellFlyoutBackdrop(Brush.Red); } })", StringComparison.Ordinal)
				.Replace(".ShellSearchHandler(new SearchHandler())", ".Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(new SearchHandler()); } })", StringComparison.Ordinal)),
			_ => (
				page.Replace("		this.ShellFlyoutItemIsVisible(false);\n", "", StringComparison.Ordinal).Replace(".ShellNavBarIsVisible(false)", "", StringComparison.Ordinal),
				shell.Replace(".ShellItemTemplate(new DataTemplate())", "", StringComparison.Ordinal))
		};

		// Act
		await FixAllRunner.FixAllAsync(workspace, equivalenceKey, new ShellCallCodeFixProvider(), new ShellCallAnalyzer());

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
		await FixAllRunner.FixAllAsync(workspace, limit, new ShellCallCodeFixProvider(), new ShellCallAnalyzer());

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

	// Each platform's build reports other calls, so one build's reports would leave some calls as they are
	[Test]
	public async Task FixAll_AnyScopeInAnAppForFourPlatforms_ChangesTheCallsThatEveryPlatformReports([Values(FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution)] FixAllScope scope)
	{
		// Arrange
		var code = """
			using System;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class Tabs
			{
				object CreateItem() => new FlyoutItem().ShellFlyoutWidth(300).ShellFlyoutBackdrop(Brush.Red);
				object CreateContent() => new ShellContent().ShellSearchHandler(new SearchHandler());
			}
			""".ReplaceLineEndings("\n");
		var fixedCode = code
			.Replace(".ShellFlyoutWidth(300)", ".Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } })", StringComparison.Ordinal)
			.Replace(".ShellFlyoutBackdrop(Brush.Red)", ".Invoke(flyoutItem => { if (!OperatingSystem.IsWindows()) { flyoutItem.ShellFlyoutBackdrop(Brush.Red); } })", StringComparison.Ordinal)
			.Replace(".ShellSearchHandler(new SearchHandler())", ".Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(new SearchHandler()); } })", StringComparison.Ordinal);
		using var workspace = await CreateAppForFourPlatforms(("Tabs.cs", code));

		// Act
		await FixAllRunner.FixAllAsync(workspace, limit, new ShellCallCodeFixProvider(), new ShellCallAnalyzer(), scope);

		// Assert
		await AssertEveryProject(workspace, fixedCode);
	}

	[Test]
	public async Task FixAll_EveryCallOfAStatementMoves_RemovesTheStatement()
	{
		// Arrange
		var page = loginPage.Replace("this.{|MCTM020:ShellTabBarBackgroundColor|}(Colors.Red);", "this.ShellTabBarBackgroundColor(Colors.Red).ShellTabBarTitleColor(Colors.White);", StringComparison.Ordinal);
		var shell = appShell;
		using var workspace = await CreateAppForFourPlatforms(("LoginPage.cs", page), ("AppShell.cs", shell));

		// Act
		await FixAllRunner.FixAllAsync(workspace, move, new ShellCallCodeFixProvider(), new ShellCallAnalyzer());

		// Assert
		await AssertEveryProject(workspace,
			page.Replace("\t\tthis.ShellTabBarBackgroundColor(Colors.Red).ShellTabBarTitleColor(Colors.White);\n", "", StringComparison.Ordinal),
			shell.Replace("\t\t\t.ContentTemplate", "\t\t\t.ShellTabBarBackgroundColor(Colors.Red)\n\t\t\t.ShellTabBarTitleColor(Colors.White)\n\t\t\t.ContentTemplate", StringComparison.Ordinal));
	}

	[Test]
	public async Task FixAll_EveryCallOfAStatementIsRemoved_RemovesTheStatementAndFixesTheOtherFiles()
	{
		// Arrange
		var header = CreateHeader("header.ShellNavBarIsVisible(false).ShellTabBarIsVisible(false);");
		const string detailPage = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class DetailPage : ContentPage { public DetailPage() => Content = new Grid().ShellNavBarIsVisible(false); }";
		using var workspace = await CreateAppForFourPlatforms(("Header.cs", header), ("DetailPage.cs", detailPage));

		// Act
		await FixAllRunner.FixAllAsync(workspace, remove, new ShellCallCodeFixProvider(), new ShellCallAnalyzer());

		// Assert
		await AssertEveryProject(workspace,
			header.Replace("\t\theader.ShellNavBarIsVisible(false).ShellTabBarIsVisible(false);\n", "", StringComparison.Ordinal),
			detailPage.Replace(".ShellNavBarIsVisible(false)", "", StringComparison.Ordinal));
	}

	// Without one of the calls, the code compiles. Without all of them, it doesn't.
	[Test]
	public async Task FixAll_FixesThatOnlyCompileAlone_KeepsTheOthers()
	{
		// Arrange
		var page = loginPage.Replace("public LoginPage()\n\t{\n\t\tthis.Padding(12);\n\t\tthis.{|MCTM020:ShellTabBarBackgroundColor|}(Colors.Red);\n\t}", "public LoginPage() => this.ShellTabBarBackgroundColor(Colors.Red).ShellTabBarTitleColor(Colors.White);", StringComparison.Ordinal);
		const string detailPage = "using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; using Microsoft.Maui.Graphics; class DetailPage : ContentPage { public DetailPage() { this.ShellTabBarTitleColor(Colors.Red); Title = \"Detail\"; } }";
		var shell = appShell.Replace(".ContentTemplate<LoginPage>());", ".ContentTemplate<LoginPage>(),\n\t\tnew ShellContent().ContentTemplate<DetailPage>());", StringComparison.Ordinal);
		using var workspace = await CreateAppForFourPlatforms(("LoginPage.cs", page), ("DetailPage.cs", detailPage), ("AppShell.cs", shell));

		// Act
		await FixAllRunner.FixAllAsync(workspace, move, new ShellCallCodeFixProvider(), new ShellCallAnalyzer());

		// Assert
		await AssertEveryProject(workspace,
			page.Replace(".ShellTabBarBackgroundColor(Colors.Red)", "", StringComparison.Ordinal),
			detailPage.Replace("this.ShellTabBarTitleColor(Colors.Red); ", "", StringComparison.Ordinal),
			shell
				.Replace("\t\t\t.ContentTemplate<LoginPage>", "\t\t\t.ShellTabBarBackgroundColor(Colors.Red)\n\t\t\t.ContentTemplate<LoginPage>", StringComparison.Ordinal)
				.Replace("new ShellContent().ContentTemplate<DetailPage>", "new ShellContent().ShellTabBarTitleColor(Colors.Red).ContentTemplate<DetailPage>", StringComparison.Ordinal));
	}

	// A comment, another platform's call or the statement itself would be lost with the whole statement
	[TestCase("// Neither bar fits the header\n\t\theader.ShellNavBarIsVisible(false).ShellTabBarIsVisible(false);", "// Neither bar fits the header\n\t\theader.ShellTabBarIsVisible(false);")]
	[TestCase("if (header.IsVisible)\n\t\t\theader.ShellNavBarIsVisible(false).ShellTabBarIsVisible(false);\n\t\theader.Padding = 12;", "if (header.IsVisible)\n\t\t\theader.ShellTabBarIsVisible(false);\n\t\theader.Padding = 12;")]
	[TestCase("header.ShellNavBarIsVisible(false)\n#if ANDROID\n\t\t\t.Padding(12)\n#endif\n\t\t\t.ShellTabBarIsVisible(false)\n\t\t\t;", "header\n#if ANDROID\n\t\t\t.Padding(12)\n#endif\n\t\t\t.ShellTabBarIsVisible(false)\n\t\t\t;")]
	[TestCase("new Grid().ShellNavBarIsVisible(false).ShellTabBarIsVisible(false);", "new Grid();")]
	public async Task FixAll_StatementThatMustStay_KeepsIt(string statement, string fixedStatement)
	{
		// Arrange
		using var workspace = await CreateAppForFourPlatforms(("Header.cs", CreateHeader(statement)));

		// Act
		await FixAllRunner.FixAllAsync(workspace, remove, new ShellCallCodeFixProvider(), new ShellCallAnalyzer());

		// Assert
		await AssertEveryProject(workspace, CreateHeader(fixedStatement));
	}

	// The removal of the outer call takes the inner one with it
	[TestCase("new Grid().ShellTitleView(new Label().ShellNavBarIsVisible(false)).Padding(12);\n\t\theader.ShellTabBarIsVisible(false).Padding(12);", "new Grid().Padding(12);\n\t\theader.Padding(12);")]
	[TestCase("new ShellContent().ShellBackButtonBehavior(new BackButtonBehavior().ShellForegroundColor(Microsoft.Maui.Graphics.Colors.Red)).Title(\"Home\");\n\t\theader.ShellTabBarIsVisible(false).Padding(12);", "new ShellContent().Title(\"Home\");\n\t\theader.Padding(12);")]
	public async Task FixAll_RemovedCallInTheValueOfAnotherRemovedCall_RemovesBothAndFixesTheOtherCalls(string statements, string fixedStatements)
	{
		// Arrange
		using var workspace = await CreateAppForFourPlatforms(("Header.cs", CreateHeader(statements)));

		// Act
		await FixAllRunner.FixAllAsync(workspace, remove, new ShellCallCodeFixProvider(), new ShellCallAnalyzer());

		// Assert
		await AssertEveryProject(workspace, CreateHeader(fixedStatements));
	}

	static string CreateHeader(string statement) => $$"""
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		class Header
		{
			public static void Create(Grid header)
			{
				{{statement}}
			}
		}
		""".ReplaceLineEndings("\n");

	static async Task<AdhocWorkspace> CreateAppForFourPlatforms(params (string Name, string Code)[] files)
	{
		var workspace = new AdhocWorkspace();
		var solution = workspace.CurrentSolution;
		foreach (var symbol in PlatformSymbols.OfType<string>())
		{
			var project = await ObjectInitializerWorkspace.CreateProjectInfo($"App {symbol}", symbol);
			solution = solution.AddProject(project);
			foreach (var (name, code) in files)
			{
				// The markers of reports are for the verifier only
				solution = solution.AddDocument(DocumentId.CreateNewId(project.Id), name, SourceText.From(RemoveReportMarkers(code)), filePath: name);
			}
		}

		Assert.That(workspace.TryApplyChanges(solution), Is.True);

		return workspace;
	}

	static async Task AssertEveryProject(AdhocWorkspace workspace, params string[] expectedTexts)
	{
		using (Assert.EnterMultipleScope())
		{
			foreach (var project in workspace.CurrentSolution.Projects)
			{
				var texts = await Task.WhenAll(project.Documents.Select(static async document => (await document.GetTextAsync(TestContext.CurrentContext.CancellationToken)).ToString()));
				Assert.That(texts, Is.EqualTo(expectedTexts.Select(RemoveReportMarkers)), project.Name);
			}
		}
	}

	static string RemoveReportMarkers(string code) => code.Replace("{|MCTM020:", "", StringComparison.Ordinal).Replace("|}", "", StringComparison.Ordinal);
}