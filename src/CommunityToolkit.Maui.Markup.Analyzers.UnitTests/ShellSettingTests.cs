using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class ShellSettingTests
{
	static readonly CSharpCompilation compilation = CSharpCompilation.Create(
		"App",
		references: ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(static path => MetadataReference.CreateFromFile(path)));

	static readonly MethodInfo[] shellMethods = [.. typeof(ShellExtensions).GetMethods().Where(static method => method.Name.StartsWith("Shell", StringComparison.Ordinal))];

	static readonly Type[] receiverTypes = [typeof(Shell), typeof(FlyoutItem), typeof(TabBar), typeof(Tab), typeof(ShellContent), typeof(ContentPage), typeof(MenuItem), typeof(Grid)];

	static readonly string[] appleReaders =
	[
		"ShellFlyoutRenderer.OnAppearanceChanged reads ShellAppearance.FlyoutBackdrop",
		"ShellFlyoutRenderer.OnAppearanceChanged reads ShellAppearance.FlyoutHeight",
		"ShellFlyoutRenderer.OnAppearanceChanged reads ShellAppearance.FlyoutWidth",
		"ShellHandler.MapFlyoutBackdrop reads Shell.FlyoutBackdrop",
		"ShellHandler.OnAppearanceChanged reads ShellAppearance.FlyoutBackdrop",
		"ShellHandler.OnAppearanceChanged reads ShellAppearance.FlyoutHeight",
		"ShellHandler.OnAppearanceChanged reads ShellAppearance.FlyoutWidth",
		"ShellPageRendererTracker.OnPagePropertyChanged reads Shell.GetSearchHandler",
		"ShellPageRendererTracker.OnPagePropertyChanged reads Shell.SearchHandlerProperty",
		"ShellPageRendererTracker.UpdateShellToMyPage reads Shell.GetSearchHandler"
	];

	static readonly TestCaseData<string, string[]>[] platformReaders =
	[
		new("android",
		[
			// Only with the older ShellRenderer
			"ShellFlyoutRenderer.OnAppearanceChanged reads ShellAppearance.FlyoutBackdrop",
			"ShellFlyoutRenderer.OnAppearanceChanged reads ShellAppearance.FlyoutHeight",
			"ShellFlyoutRenderer.OnAppearanceChanged reads ShellAppearance.FlyoutWidth",
			"ShellHandler.EnsureFlyoutContentCreated reads Shell.FlyoutWidth",
			"ShellHandler.MapFlyoutBackdrop reads Shell.FlyoutBackdrop",
			"ShellHandler.MapFlyoutHeight reads Shell.FlyoutHeight",
			"ShellHandler.MapFlyoutWidth reads Shell.FlyoutWidth",
			"ShellHandler.OnAppearanceChanged reads ShellAppearance.FlyoutBackdrop",
			"ShellToolbarTracker.OnPagePropertyChanged reads Shell.SearchHandlerProperty",
			"ShellToolbarTracker.UpdateToolbarItems reads Shell.GetSearchHandler"
		]),
		new("ios", appleReaders),
		new("maccatalyst", appleReaders),
		new("windows",
		[
			"ShellHandler.MapFlyoutBackdrop reads Shell.FlyoutBackdrop",
			"ShellItemHandler.UpdateSearchHandler reads Shell.SearchHandlerProperty",
			"ShellView.OnAppearanceChanged reads ShellAppearance.FlyoutHeight",
			// It keeps the width in a field that nothing uses
			"ShellView.OnAppearanceChanged reads ShellAppearance.FlyoutWidth"
		])
	];

	static readonly TestCaseData<Func<Page>>[] pagesThatShellCantShow =
	[
		new TestCaseData<Func<Page>>(static () => new NavigationPage(new ContentPage())).SetArgDisplayNames("NavigationPage"),
		new TestCaseData<Func<Page>>(static () => new TabbedPage()).SetArgDisplayNames("TabbedPage"),
		new TestCaseData<Func<Page>>(static () => new FlyoutPage { Flyout = new ContentPage { Title = "Menu" }, Detail = new ContentPage() }).SetArgDisplayNames("FlyoutPage")
	];

	static readonly SearchHandler searchHandler = new();
	static readonly BackButtonBehavior backButtonBehavior = new();

	[OneTimeSetUp]
	public void SetDispatcherProvider() => DispatcherProvider.SetCurrent(new MockDispatcherProvider());

	[OneTimeTearDown]
	public void ResetDispatcherProvider() => DispatcherProvider.SetCurrent(null);

	// A new version of .NET MAUI can read a value from another object, or add an attached property that needs a row
	[Test]
	public void FindPlatforms_EveryShellMethodOnEveryObject_MatchesWhatMauiReads()
	{
		// Arrange
		Assert.That(MarkupSymbols.TryCreate(compilation, out var symbols), Is.True);
		var differences = new List<string>();

		// Act
		foreach (var method in shellMethods)
		{
			var platformsThatRead = receiverTypes.ToDictionary(static receiverType => receiverType, receiverType => FindPlatformsThatRead(method, receiverType));
			// A platform without the feature, such as a shadow on Windows, reads it from no object. The table leaves that to the XML docs.
			var platformsWithTheFeature = platformsThatRead.Values.Aggregate(static (all, platforms) => all | platforms);

			foreach (var (receiverType, platforms) in platformsThatRead)
			{
				var platformsInTable = ShellSetting.TryFind(method.Name, out var setting) ? setting.FindPlatforms(compilation.GetTypeByMetadataName(receiverType.FullName!)!, symbols!) : MauiPlatforms.None;
				if (platforms != (platformsInTable & platformsWithTheFeature))
				{
					differences.Add($"{method.Name} on {receiverType.Name}: the table says {platformsInTable}, .NET MAUI says {platforms}");
				}
			}
		}

		// Assert
		// On a page it only colors the tabs at the top, which Windows never does. On an item it also colors the tab bar, which Windows does.
		Assert.That(string.Join("\n", differences), Is.EqualTo("ShellUnselectedColor on ContentPage: the table says All, .NET MAUI says Android, iOS, MacCatalyst"));
	}

	// The four settings that one platform reads from a Shell item and another doesn't
	[TestCaseSource(nameof(platformReaders))]
	public void FindReaders_FlyoutSizeAndSearch_AreTheOnesThatTheTableWasMadeFrom(string platform, string[] expectedReaders)
	{
		// Act
		var readers = MauiPlatformCode.FindReaders(platform, ["get_FlyoutWidth", "get_FlyoutHeight", "get_FlyoutBackdrop", "GetSearchHandler", "SearchHandlerProperty"]);

		// Assert
		Assert.That(readers, Is.EqualTo(expectedReaders), ".NET MAUI's code for this platform changed. Read in these methods which object the value comes from, change ShellSetting and MauiShellReader if needed, then this list.");
	}

	[Test]
	public void NeedsElement_EveryShellMethodOnSearchHandler_IsTrueForTheOnesThatThrow()
	{
		// Act
		var methodsThatThrow = shellMethods
			.Where(static method => ThrowsInvalidCast(() => Call(method, new SearchHandler(), typeof(SearchHandler), false)))
			.Select(static method => method.Name)
			.Distinct();

		// Assert
		Assert.That(methodsThatThrow, Is.EquivalentTo(ShellSetting.All.Where(static setting => setting.NeedsElement).SelectMany(static setting => setting.MethodNames)));
	}

	[Test]
	public void Cast_PageWithRoute_IsTheSameShellContentAsWithoutTheCast()
	{
		// Act
		var shell = new Shell().Items(((ShellContent)new ContentPage { Title = "Home" }).Route("home"), CreateRoutedPage("Other", "other"));

		// Assert
		var contents = shell.Items.Select(static item => item.Items[0].Items[0]);
		Assert.That(contents.Select(static content => (content.Title, content.Route)), Is.EqualTo(new[] { ("Home", "home"), ("Other", "IMPL_other") }));
	}

	[Test]
	public async Task Route_OnThePageOrOnItsShellContent_OnlyTheShellContentOpens()
	{
		// Arrange
		var before = new Shell().Items(new ContentPage(), CreateRoutedPage("Home", "home"));
		var after = new Shell().Items(new ContentPage(), ((ShellContent)new ContentPage { Title = "Home" }).Route("home"));

		// Act
		await after.GoToAsync("//home");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(async () => await before.GoToAsync("//home"), Throws.Exception);
			Assert.That(after.CurrentPage.Title, Is.EqualTo("Home"));
		}
	}

	// MCTM019 is a build error, so a .NET MAUI that can show one of them has to fail a test
	[TestCaseSource(nameof(pagesThatShellCantShow))]
	public void GetOrCreateContent_PageThatShellCantShow_ThrowsNotSupportedException(Func<Page> createPage)
	{
		// Arrange
		IShellContentController content = new ShellContent().Content(createPage());

		// Act & Assert
		Assert.Throws<NotSupportedException>(() => content.GetOrCreateContent());
	}

	static ContentPage CreateRoutedPage(string title, string route)
	{
		var page = new ContentPage { Title = title };
		Routing.SetRoute(page, route);
		return page;
	}

	static bool ThrowsInvalidCast(Action call)
	{
		try
		{
			call();
			return false;
		}
		catch (TargetInvocationException exception) when (exception.InnerException is InvalidCastException)
		{
			return true;
		}
	}

	static MauiPlatforms FindPlatformsThatRead(MethodInfo method, Type receiverType)
	{
		var platforms = MauiPlatforms.None;
		foreach (var createItem in new Func<ShellItem>[] { static () => new FlyoutItem(), static () => new TabBar() })
		{
			// .NET MAUI copies some values only to items without a route, and the flyout lists the contents of an item only with AsMultipleItems.
			// One value of the flag is the property's default, which changes nothing.
			foreach (var (hasRoutes, flag) in new[] { (false, false), (false, true), (true, false), (true, true) })
			{
				var before = MauiShellReader.ReadAsEachPlatform(CreateApp(createItem(), hasRoutes, receiverType, null));
				var after = MauiShellReader.ReadAsEachPlatform(CreateApp(createItem(), hasRoutes, receiverType, receiver => Call(method, receiver, receiverType, flag)));
				platforms = before.Zip(after).Where(static answers => !Equals(answers.First.Answer, answers.Second.Answer)).Aggregate(platforms, static (all, answers) => all | answers.First.Platforms);
			}
		}

		return platforms;
	}

	static Shell CreateApp(ShellItem item, bool hasRoutes, Type receiverType, Action<BindableObject>? change)
	{
		var (shell, tab, content, page, menuItem, grid) = (new Shell(), new Tab(), new ShellContent(), new ContentPage(), new MenuItem(), new Grid());

		// As in a fluent chain, before the object gets its items: .NET MAUI copies some values when an item is added
		if (new BindableObject[] { shell, item, tab, content, page, menuItem, grid }.FirstOrDefault(candidate => candidate.GetType() == receiverType) is BindableObject receiver)
		{
			change?.Invoke(receiver);
		}

		if (hasRoutes)
		{
			content.Route("content");
			tab.Route("tab").FlyoutDisplayOptions(FlyoutDisplayOptions.AsMultipleItems);
			item.Route("item").FlyoutDisplayOptions(FlyoutDisplayOptions.AsMultipleItems);
		}

		return shell.Items(item.Items(tab.Items(content.Content(page.Content(grid)).MenuItems(menuItem)), new Tab().Items(new ShellContent().Content(new ContentPage()))));
	}

	static void Call(MethodInfo method, BindableObject receiver, Type receiverType, bool flag) => method.MakeGenericMethod(receiverType).Invoke(null, [receiver, CreateValue(method.GetParameters()[1].ParameterType, flag)]);

	static object CreateValue(Type type, bool flag) => type switch
	{
		_ when type == typeof(Color) => Colors.Red,
		_ when type == typeof(Brush) => Brush.Red,
		_ when type == typeof(double) => 123d,
		_ when type == typeof(bool) => flag,
		_ when type == typeof(DataTemplate) => MauiShellReader.RowTemplate,
		_ when type == typeof(Func<object>) => (Func<object>)MauiShellReader.RowTemplate.CreateContent,
		_ when type == typeof(SearchHandler) => searchHandler,
		_ when type == typeof(BackButtonBehavior) => backButtonBehavior,
		_ when type == typeof(View) => new Label(),
		_ when type == typeof(PresentationMode) => PresentationMode.ModalNotAnimated,
		_ when type == typeof(Microsoft.Maui.FlyoutBehavior) => Microsoft.Maui.FlyoutBehavior.Locked,
		_ => throw new NotSupportedException($"Add a value for {type}")
	};
}