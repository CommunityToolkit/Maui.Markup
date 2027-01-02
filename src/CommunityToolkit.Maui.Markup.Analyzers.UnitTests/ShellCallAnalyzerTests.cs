using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ShellCallSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class ShellCallAnalyzerTests
{
	const string android = "Android";
	const string iOS = "iOS";
	const string macCatalyst = "Mac Catalyst";
	const string windows = "Windows";

	const string onIOS = ", or limit the call with OperatingSystem.IsIOS()";
	const string onWindows = ", or limit the call with OperatingSystem.IsWindows()";
	const string notOnAndroid = ", or limit the call with !OperatingSystem.IsAndroid()";
	const string notOnWindows = ", or limit the call with !OperatingSystem.IsWindows()";

	const string pageOrAbove = "the page or its ShellContent, Tab, FlyoutItem, TabBar or Shell";
	const string aboveThePage = "the ShellContent, Tab, FlyoutItem, TabBar or Shell";
	const string pageOrShell = "the page or the Shell";
	const string openedPage = "the page that Shell opens";
	const string flyoutRow = "the ShellContent, Tab, FlyoutItem or MenuItem";
	const string rowOrShell = "the ShellContent, Tab, FlyoutItem or Shell (for a MenuItem, call ShellMenuItemTemplate)";
	const string menuItemOrAbove = "the MenuItem, its ShellContent or the Shell (for a FlyoutItem or Tab, call ShellItemTemplate)";

	static readonly string[] allPlatforms = [android, iOS, macCatalyst, windows];

	static readonly TestCaseData<string, string, string, string, string[]>[] ignoredOnSomePlatforms =
	[
		new("new FlyoutItem().{|#0:ShellFlyoutWidth|}(300);", "ShellFlyoutWidth", "FlyoutItem", $"the Shell{onIOS}", [android, windows]),
		new("new TabBar().{|#0:ShellFlyoutHeight|}(300);", "ShellFlyoutHeight", "TabBar", $"the Shell{notOnAndroid}", [android]),
		new("new FlyoutItem().{|#0:ShellFlyoutBackdrop|}(Brush.Red);", "ShellFlyoutBackdrop", "FlyoutItem", $"the Shell{notOnWindows}", [windows]),
		new("unknownItem.{|#0:ShellFlyoutHeight|}(300);", "ShellFlyoutHeight", "BaseShellItem", $"the Shell{notOnAndroid}", [android]),
		new("new ShellContent().{|#0:ShellSearchHandler|}(search);", "ShellSearchHandler", "ShellContent", $"the page{onWindows}", [android, iOS, macCatalyst]),
		new("new Tab().{|#0:ShellSearchHandler|}(search);", "ShellSearchHandler", "Tab", $"the page{onWindows}", [android, iOS, macCatalyst])
	];

	static readonly TestCaseData<string, string, string, string>[] ignoredOnEveryPlatform =
	[
		// A page
		new("new HomePage().{|#0:ShellTabBarBackgroundColor|}(Colors.Red);", "ShellTabBarBackgroundColor", "HomePage", aboveThePage),
		new("new HomePage().{|#0:ShellTabBarForegroundColor|}(Colors.Red);", "ShellTabBarForegroundColor", "HomePage", aboveThePage),
		new("new HomePage().{|#0:ShellTabBarTitleColor|}(Colors.Red);", "ShellTabBarTitleColor", "HomePage", aboveThePage),
		new("new HomePage().{|#0:ShellTabBarUnselectedColor|}(Colors.Red);", "ShellTabBarUnselectedColor", "HomePage", aboveThePage),
		new("new HomePage().{|#0:ShellTabBarDisabledColor|}(Colors.Red);", "ShellTabBarDisabledColor", "HomePage", aboveThePage),
		new("new HomePage().{|#0:ShellDisabledColor|}(Colors.Red);", "ShellDisabledColor", "HomePage", aboveThePage),
		new("new HomePage().{|#0:ShellFlyoutWidth|}(300);", "ShellFlyoutWidth", "HomePage", "the Shell"),
		new("new HomePage().{|#0:ShellFlyoutHeight|}(300);", "ShellFlyoutHeight", "HomePage", "the Shell"),
		new("new HomePage().{|#0:ShellFlyoutBackdrop|}(Brush.Red);", "ShellFlyoutBackdrop", "HomePage", "the Shell"),
		new("new HomePage().{|#0:ShellFlyoutItemIsVisible|}(false);", "ShellFlyoutItemIsVisible", "HomePage", flyoutRow),
		new("new HomePage().{|#0:ShellItemTemplate|}(new DataTemplate());", "ShellItemTemplate", "HomePage", rowOrShell),
		new("new HomePage().{|#0:ShellItemTemplate|}(() => new Label());", "ShellItemTemplate", "HomePage", rowOrShell),
		new("new HomePage().{|#0:ShellMenuItemTemplate|}(new DataTemplate());", "ShellMenuItemTemplate", "HomePage", menuItemOrAbove),
		// The Shell
		new("this.{|#0:ShellSearchHandler|}(search);", "ShellSearchHandler", "AppShell", "the page"),
		new("this.{|#0:ShellPresentationMode|}(PresentationMode.Modal);", "ShellPresentationMode", "AppShell", openedPage),
		new("this.{|#0:ShellFlyoutItemIsVisible|}(false);", "ShellFlyoutItemIsVisible", "AppShell", flyoutRow),
		// An item, a tab or a content
		new("new ShellContent().{|#0:ShellBackButtonBehavior|}(new BackButtonBehavior());", "ShellBackButtonBehavior", "ShellContent", pageOrShell),
		new("new ShellContent().{|#0:ShellPresentationMode|}(PresentationMode.Modal);", "ShellPresentationMode", "ShellContent", openedPage),
		new("new Tab().{|#0:ShellFlyoutWidth|}(300);", "ShellFlyoutWidth", "Tab", "the Shell"),
		new("new ShellContent().{|#0:ShellFlyoutBackdrop|}(Brush.Red);", "ShellFlyoutBackdrop", "ShellContent", "the Shell"),
		new("new TabBar().{|#0:ShellItemTemplate|}(new DataTemplate());", "ShellItemTemplate", "TabBar", rowOrShell),
		new("new FlyoutItem().{|#0:ShellMenuItemTemplate|}(new DataTemplate());", "ShellMenuItemTemplate", "FlyoutItem", menuItemOrAbove),
		new("new MenuItem().{|#0:ShellItemTemplate|}(new DataTemplate());", "ShellItemTemplate", "MenuItem", rowOrShell),
		// Another object
		new("new Grid().{|#0:ShellNavBarIsVisible|}(false);", "ShellNavBarIsVisible", "Grid", pageOrAbove),
		new("new Label().{|#0:ShellBackgroundColor|}(Colors.Red);", "ShellBackgroundColor", "Label", pageOrAbove),
		new("new SearchHandler().{|#0:ShellTitleView|}(new Label());", "ShellTitleView", "SearchHandler", pageOrAbove),
		// default is a value for a bool or a number, not the null or -1 that changes nothing
		new("new Grid().{|#0:ShellNavBarIsVisible|}(default);", "ShellNavBarIsVisible", "Grid", pageOrAbove),
		new("new HomePage().{|#0:ShellFlyoutWidth|}(default);", "ShellFlyoutWidth", "HomePage", "the Shell")
	];

	[TestCaseSource(nameof(ignoredOnSomePlatforms))]
	public async Task Analyze_IgnoredOnSomePlatforms_ReportsItInTheirBuildsAndInALibrary(string code, string method, string type, string advice, string[] platforms)
	{
		// Arrange
		var source = CreateShell(code);

		// Act & Assert
		await VerifyAsync(source, null, Ignored(method, type, JoinNames(platforms), advice));
		foreach (var (platform, symbol) in allPlatforms.Zip(PlatformSymbols.Skip(1)))
		{
			if (platforms.Contains(platform))
			{
				await VerifyAsync(source, symbol, Ignored(method, type, platform, advice));
			}
			else
			{
				await VerifyAsync(source.Replace("{|#0:", "", StringComparison.Ordinal).Replace("|}", "", StringComparison.Ordinal), symbol);
			}
		}

		static string JoinNames(string[] names) => names.Length is 1 ? names[0] : $"{string.Join(", ", names[..^1])} and {names[^1]}";
	}

	[TestCaseSource(nameof(ignoredOnEveryPlatform))]
	public async Task Analyze_IgnoredOnEveryPlatform_ReportsItInEveryBuild(string code, string method, string type, string place)
	{
		// Arrange
		var source = CreateShell(code);

		// Act & Assert
		await VerifyAsync(source, null, Ignored(method, type, "every platform", place));
		foreach (var (platform, symbol) in allPlatforms.Zip(PlatformSymbols.Skip(1)))
		{
			await VerifyAsync(source, symbol, Ignored(method, type, platform, place));
		}
	}

	// An object that works on every platform
	[TestCase("this.FlyoutWidth(300).ShellFlyoutHeight(300).ShellFlyoutBackdrop(Brush.Red);")]
	[TestCase("this.ShellTabBarTitleColor(Colors.Red).ShellBackButtonBehavior(new BackButtonBehavior()).ShellItemTemplate(new DataTemplate()).ShellMenuItemTemplate(new DataTemplate());")]
	[TestCase("new ShellContent().ShellTabBarTitleColor(Colors.Red).ShellDisabledColor(Colors.Red).ShellFlyoutItemIsVisible(false).ShellItemTemplate(new DataTemplate()).ShellMenuItemTemplate(new DataTemplate()).Route(\"home\");")]
	[TestCase("new ShellContent().ShellItemTemplate(() => new Label()).ShellMenuItemTemplate(() => new Label());")]
	[TestCase("new HomePage().ShellSearchHandler(search).ShellBackButtonBehavior(new BackButtonBehavior()).ShellPresentationMode(PresentationMode.Modal).ShellTitleView(new Label()).ShellBackgroundColor(Colors.Red);")]
	[TestCase("new MenuItem().ShellFlyoutItemIsVisible(false).ShellMenuItemTemplate(new DataTemplate());")]
	[TestCase("this.Items(new ShellContent().Route(\"home\").Content(new HomePage()), ((ShellContent)new DetailPage()).Route(\"detail\"));")]
	// A platform never has the setting, whatever the object is
	[TestCase("new HomePage().ShellNavBarHasShadow(false).ShellNavBarVisibilityAnimationEnabled(false).ShellUnselectedColor(Colors.Red);")]
	// A value that changes nothing
	[TestCase("new FlyoutItem().ShellFlyoutWidth(-1).ShellFlyoutBackdrop(null);")]
	[TestCase("new HomePage().ShellTabBarTitleColor(null).ShellTabBarBackgroundColor(default);")]
	[TestCase("new SearchHandler().ShellBackgroundColor(null);")]
	[TestCase("new HomePage().ShellTabBarTitleColor(default(Color)).ShellTabBarBackgroundColor((Color?)null);")]
	[TestCase("new FlyoutItem().ShellFlyoutWidth(-1d).ShellFlyoutHeight(-1f);")]
	[TestCase("const double unset = -1; new FlyoutItem().ShellFlyoutWidth(unset);")]
	// The variable can hold an object that works
	[TestCase("unknownPage.ShellTabBarTitleColor(Colors.Red); unknownElement.ShellFlyoutWidth(300); unknownItem.ShellTabBarTitleColor(Colors.Red);")]
	public async Task Analyze_CallThatWorks_ReportsNothing(string code)
	{
		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await VerifyAsync(CreateShell(code), symbol);
		}
	}

	[TestCase("if (OperatingSystem.IsIOS()) { item.ShellFlyoutWidth(300); }")]
	[TestCase("if (OperatingSystem.IsIOS()) item.ShellFlyoutWidth(300); else this.FlyoutWidth(300);")]
	[TestCase("if (OperatingSystem.IsIOSVersionAtLeast(17)) { item.ShellFlyoutWidth(300); }")]
	[TestCase("if (OperatingSystem.IsMacCatalyst()) { item.ShellFlyoutWidth(300); }")]
	[TestCase("if (OperatingSystem.IsIOS() && !OperatingSystem.IsMacCatalyst() && isAdmin) { item.ShellFlyoutWidth(300); }")]
	[TestCase("if (isAdmin && !(OperatingSystem.IsAndroid() || OperatingSystem.IsWindows())) { item.ShellFlyoutWidth(300); }")]
	[TestCase("if (OperatingSystem.IsAndroid() || OperatingSystem.IsWindows()) { return; } item.ShellFlyoutWidth(300);")]
	[TestCase("if (!OperatingSystem.IsIOS()) { return; } item.ShellFlyoutWidth(300);")]
	[TestCase("if (OperatingSystem.IsIOS() is false) { return; } item.ShellFlyoutWidth(300);")]
	[TestCase("if (OperatingSystem.IsIOS() == false) { return; } item.ShellFlyoutWidth(300);")]
	[TestCase("if (OperatingSystem.IsIOS() != false) { item.ShellFlyoutWidth(300); }")]
	[TestCase("if (false != OperatingSystem.IsIOS()) { item.ShellFlyoutWidth(300); }")]
	[TestCase("if (OperatingSystem.IsAndroid()) { this.FlyoutWidth(300); } else if (OperatingSystem.IsWindows()) { } else { item.ShellFlyoutWidth(300); }")]
	[TestCase("item.ShellFlyoutWidth(OperatingSystem.IsIOS() ? 300 : -1);")]
	[TestCase("item.ShellFlyoutWidth(isAdmin switch { true when OperatingSystem.IsIOS() => 300, _ => -1 });")]
	[TestCase("item.ShellFlyoutBackdrop(OperatingSystem.IsWindows() ? null : isAdmin ? Brush.Red : Brush.Blue);")]
	[TestCase("item.ShellFlyoutWidth((int)(OperatingSystem.IsIOS() ? 300d : -1d));")]
	[TestCase("item.ShellFlyoutBackdrop((Brush?)(OperatingSystem.IsWindows() ? null : Application.Current!.Resources[\"b\"]));")]
	[TestCase("var other = OperatingSystem.IsIOS() ? item.ShellFlyoutWidth(300) : item;")]
	[TestCase("item.Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } });")]
	[TestCase("if (OperatingSystem.IsIOS()) { Loaded += (_, _) => item.ShellFlyoutWidth(300); }")]
	[TestCase("if (OperatingSystem.IsWindows()) { new ShellContent().ShellSearchHandler(search); }")]
	[TestCase("void SetWidth() { if (OperatingSystem.IsIOS()) { item.ShellFlyoutWidth(300); } }")]
	public async Task Analyze_LimitedWithOperatingSystem_ReportsNothing(string code)
	{
		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await VerifyAsync(CreateShell($"var item = new FlyoutItem(); {code}"), symbol);
		}
	}

	[TestCase("item = OperatingSystem.IsIOS() ? new FlyoutItem().ShellFlyoutWidth(300) : new FlyoutItem();")]
	[TestCase("FlyoutItem Item { get; } = OperatingSystem.IsIOS() ? new FlyoutItem().ShellFlyoutWidth(300) : new FlyoutItem();")]
	[TestCase("static FlyoutItem Create() => new FlyoutItem().ShellFlyoutWidth(OperatingSystem.IsIOS() ? 300 : -1);")]
	public async Task Analyze_LimitedInAMember_ReportsNothing(string member)
	{
		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await VerifyAsync(CreateShell("", member.StartsWith("item", StringComparison.Ordinal) ? "readonly FlyoutItem " + member : member), symbol);
		}
	}

	// Only OperatingSystem's methods limit a call
	[TestCase("if (isApple) { item.{|#0:ShellFlyoutWidth|}(300); }")]
	[TestCase("if (IsApple()) { item.{|#0:ShellFlyoutWidth|}(300); }")]
	[TestCase("if (isAdmin || OperatingSystem.IsIOS()) { item.{|#0:ShellFlyoutWidth|}(300); }")]
	[TestCase("item.{|#0:ShellFlyoutWidth|}(OperatingSystem.IsIOS() ? 300 : 200);")]
	[TestCase("if (OperatingSystem.IsIOS()) { SetWidth(); } void SetWidth() => item.{|#0:ShellFlyoutWidth|}(300);")]
	public async Task Analyze_LimitedInAnotherWay_ReportsIt(string code)
	{
		// Act & Assert
		await VerifyAsync(CreateShell($"var item = new FlyoutItem(); {code}", "static bool IsApple() => OperatingSystem.IsIOS();"), null, Ignored("ShellFlyoutWidth", "FlyoutItem", "Android and Windows", $"the Shell{onIOS}"));
	}

	[Test]
	public async Task Analyze_InACatch_ReportsIt()
	{
		// Arrange
		var source = CreateShell("try { Console.WriteLine(); } catch { new Grid().{|#0:ShellNavBarIsVisible|}(false); }");

		// Act & Assert
		await VerifyAsync(source, null, Ignored("ShellNavBarIsVisible", "Grid", "every platform", pageOrAbove));
	}

	[Test]
	public async Task Analyze_InAFinally_ReportsTheCrash()
	{
		// Arrange
		var source = CreateShell("try { Console.WriteLine(); } finally { new SearchHandler().{|#0:ShellBackgroundColor|}(Colors.Red); }");

		// Act & Assert
		await VerifyAsync(source, null, Crash($"'ShellBackgroundColor' on 'SearchHandler' throws an InvalidCastException. Set it on {pageOrAbove}."));
	}

	[Test]
	public async Task Analyze_LimitedToAPlatformThatIgnoresIt_NamesThatPlatformAndNoCheck()
	{
		// Arrange
		var source = CreateShell("if (OperatingSystem.IsAndroid()) { new FlyoutItem().{|#0:ShellFlyoutWidth|}(300); }");

		// Act & Assert
		await VerifyAsync(source, null, Ignored("ShellFlyoutWidth", "FlyoutItem", "Android", "the Shell"));
		await VerifyAsync(source, "ANDROID", Ignored("ShellFlyoutWidth", "FlyoutItem", "Android", "the Shell"));
	}

	[TestCase("#if ANDROID\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("new FlyoutItem()\n#if ANDROID\n\t.{|#0:ShellFlyoutWidth|}(300)\n#endif\n\t.Title(\"Home\");")]
	public async Task Analyze_InsideTheDirectiveForOnePlatform_NamesNoCheck(string code)
	{
		// Arrange
		var source = CreateShell(code);

		// Act & Assert
		await VerifyAsync(source, "ANDROID", Ignored("ShellFlyoutWidth", "FlyoutItem", "Android", "the Shell"));
	}

	[TestCase("#if IOS || MACCATALYST\n#else\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("#if ANDROID || WINDOWS\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("#if IOS\n#elif !MACCATALYST\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("#if !(IOS || MACCATALYST)\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("#if !IOS && !MACCATALYST\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("#if IOS == MACCATALYST\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	public async Task Analyze_InsideADirectiveForPlatformsThatIgnoreIt_NamesNoCheck(string code)
	{
		// Arrange
		var source = CreateShell(code);

		// Act & Assert
		await VerifyAsync(source, "ANDROID", Ignored("ShellFlyoutWidth", "FlyoutItem", "Android", "the Shell"));
	}

	// The iOS build can define the other symbol
	[TestCase("#if ANDROID || TABLET\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("#if !DESKTOP\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("#if TABLET\n#else\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	public async Task Analyze_InsideADirectiveWithAnotherSymbol_KeepsTheCheck(string code)
	{
		// Arrange
		var source = CreateShell(code);

		// Act & Assert
		await VerifyAsync(source, "ANDROID", Ignored("ShellFlyoutWidth", "FlyoutItem", "Android", $"the Shell{onIOS}"));
	}

	[Test]
	public async Task Analyze_InALibraryInsideADirectiveThatItCompiles_KeepsTheCheck()
	{
		// Arrange
		var source = CreateShell("#if IOS || MACCATALYST\n#else\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif");

		// Act & Assert
		await VerifyAsync(source, null, Ignored("ShellFlyoutWidth", "FlyoutItem", "Android and Windows", $"the Shell{onIOS}"));
	}

	[TestCase("#if !WINDOWS\nnew FlyoutItem().{|#0:ShellFlyoutWidth|}(300);\n#endif")]
	[TestCase("(\n#if ANDROID\n\tnew FlyoutItem()\n#else\n\tnew TabBar()\n#endif\n\t.{|#0:ShellFlyoutWidth|}(300)).ToString();")]
	public async Task Analyze_InsideACombinedDirective_KeepsTheCheck(string code)
	{
		// Arrange
		var source = CreateShell(code);

		// Act & Assert
		await VerifyAsync(source, "ANDROID", Ignored("ShellFlyoutWidth", "FlyoutItem", "Android", $"the Shell{onIOS}"));
	}

	[TestCase("new ShellContent().Content({|#0:new NavigationPage(new HomePage())|});", "NavigationPage")]
	[TestCase("new ShellContent().Content({|#0:new AppNavigationPage()|});", "AppNavigationPage")]
	[TestCase("new ShellContent().Content({|#0:new TabbedPage()|});", "TabbedPage")]
	[TestCase("new ShellContent().Content({|#0:new FlyoutPage()|});", "FlyoutPage")]
	[TestCase("new ShellContent().{|#0:ContentTemplate|}<TabbedPage>();", "TabbedPage")]
	[TestCase("new ShellContent().ContentTemplate(() => {|#0:new TabbedPage().Title(\"Home\")|});", "TabbedPage")]
	[TestCase("new ShellContent().ContentTemplate(() => { return {|#0:new NavigationPage(new HomePage())|}; });", "NavigationPage")]
	[TestCase("new ShellContent().ContentTemplate(() => isAdmin ? {|#0:new FlyoutPage()|} : new HomePage());", "FlyoutPage")]
	[TestCase("new ShellContent().ContentTemplate(new DataTemplate(typeof({|#0:AppNavigationPage|})));", "AppNavigationPage")]
	[TestCase("new ShellContent().ContentTemplate(new DataTemplate<{|#0:TabbedPage|}>());", "TabbedPage")]
	// The pages of a `?:` or a switch can have no type in common but Page
	[TestCase("new ShellContent().Content(isAdmin ? {|#0:new NavigationPage(new HomePage())|} : new HomePage());", "NavigationPage")]
	[TestCase("new ShellContent().Content(isAdmin ? new HomePage() : ({|#0:new TabbedPage()|}));", "TabbedPage")]
	[TestCase("new ShellContent().Content(DateTime.Now.Hour switch { 1 => {|#0:new NavigationPage(new HomePage())|}, _ => new HomePage() });", "NavigationPage")]
	[TestCase("new ShellContent().Content(isAdmin ? (Page){|#0:new NavigationPage(new HomePage())|} : new HomePage());", "NavigationPage")]
	// A cast can name a page type that its variable doesn't have
	[TestCase("new ShellContent().Content({|#0:(NavigationPage)unknownPage|});", "NavigationPage")]
	[TestCase("new ShellContent().Content(isAdmin ? {|#0:(NavigationPage)unknownPage|} : new HomePage());", "NavigationPage")]
	[TestCase("new ShellContent().Content({|#0:unknownPage as NavigationPage|});", "NavigationPage")]
	public async Task Analyze_PageThatShellCantShow_ReportsAnErrorInEveryBuild(string code, string type)
	{
		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await VerifyAsync(CreateShell(code), symbol, Crash($"Shell can't show a '{type}': it throws a NotSupportedException when the page opens. Use a ContentPage, because Shell has its own navigation, tabs and flyout."));
		}
	}

	[Test]
	public async Task Analyze_PagesThatShellCantShowInBothBranches_ReportsEachOne()
	{
		// Arrange
		var source = CreateShell("new ShellContent().Content(isAdmin ? {|#0:new NavigationPage(new HomePage())|} : {|#1:new TabbedPage()|});");

		// Act & Assert
		await VerifyAsync(source, null,
			Crash("Shell can't show a 'NavigationPage': it throws a NotSupportedException when the page opens. Use a ContentPage, because Shell has its own navigation, tabs and flyout."),
			Crash("Shell can't show a 'TabbedPage': it throws a NotSupportedException when the page opens. Use a ContentPage, because Shell has its own navigation, tabs and flyout.", 1));
	}

	[TestCase("new SearchHandler().{|#0:ShellBackgroundColor|}(Colors.Red);", "ShellBackgroundColor", "SearchHandler", pageOrAbove)]
	[TestCase("new BackButtonBehavior().{|#0:ShellFlyoutWidth|}(300);", "ShellFlyoutWidth", "BackButtonBehavior", "the Shell")]
	[TestCase("new SearchHandler().{|#0:ShellTabBarTitleColor|}(Colors.Red);", "ShellTabBarTitleColor", "SearchHandler", aboveThePage)]
	[TestCase("new SearchHandler().{|#0:ShellFlyoutWidth|}(default);", "ShellFlyoutWidth", "SearchHandler", "the Shell")]
	public async Task Analyze_ObjectThatIsNoElement_ReportsAnErrorInEveryBuild(string code, string method, string type, string place)
	{
		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await VerifyAsync(CreateShell(code), symbol, Crash($"'{method}' on '{type}' throws an InvalidCastException. Set it on {place}."));
		}
	}

	[TestCase("new ShellContent().Content(new HomePage()).ContentTemplate<HomePage>();")]
	[TestCase("new ShellContent().Content(unknownPage).Content(null);")]
	[TestCase("new ShellContent().Content((ContentPage)unknownPage);")]
	[TestCase("new ShellContent().Content(isAdmin ? new HomePage() : unknownPage).Content(isAdmin ? new HomePage() : new DetailPage());")]
	[TestCase("new ShellContent().Content(isAdmin ? new HomePage() : null).Content(isAdmin ? new HomePage() : default);")]
	[TestCase("new ShellContent().ContentTemplate(() => new HomePage()).ContentTemplate(() => unknownPage).ContentTemplate(null);")]
	// MCTM014 reports a template that creates no page at all
	[TestCase("new ShellContent().ContentTemplate(() => new Label());")]
	public async Task Analyze_PageThatShellCanShow_ReportsNothing(string code)
	{
		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await VerifyAsync(CreateShell(code), symbol);
		}
	}
}