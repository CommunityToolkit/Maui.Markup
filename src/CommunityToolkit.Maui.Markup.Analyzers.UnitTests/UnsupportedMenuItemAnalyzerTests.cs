using System.Globalization;
using Microsoft.Maui.Controls;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.UnsupportedMenuItemAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.UnsupportedMenuItemCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.UnsupportedMenuItemCases;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.UnsupportedMenuItemSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class UnsupportedMenuItemAnalyzerTests
{
	[TestCaseSource(typeof(UnsupportedMenuItemCases), nameof(UnsupportedMenuItemCases.Reported))]
	public async Task Analyze_CodeShowsAnItemThatAMenuCannotShow_ReportsError(string statements, string fixedStatements, string[] diagnostics)
	{
		// Arrange
		var source = CreatePage(statements, UnsupportedMenuItemCases.Members);

		// Act & Assert
		await VerifyAnalyzerAsync(source, CreateDiagnostics(diagnostics));
	}

	[TestCase("menu.Items(new MenuFlyoutItem(), new MenuFlyoutSubItem(), new MenuFlyoutSeparator());")]
	[TestCase("menu.Items(new OwnMenuItem(), new OwnToolbarItem(), new OwnSwipeItem(), new OwnElement(), new OwnFlyoutItem());")]
	[TestCase("menu.Items(itemParameter, itemField, ItemProperty, CreateItem());")]
	[TestCase("foreach (var item in new[] { new MenuItem() }) { menu.Items(item); }")]
	[TestCase("menu.Items(new MenuItem().Customize());")]
	[TestCase("MenuItem item = new MenuFlyoutItem(); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); item = new MenuFlyoutItem(); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); menu.Items(item); item = new MenuFlyoutItem();")]
	[TestCase("MenuItem? item = new MenuItem(); item ??= new MenuFlyoutItem(); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); (item, number) = (new MenuFlyoutItem(), 1); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); ((item, number), flag) = ((new MenuFlyoutItem(), 1), true); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); Replace(ref item); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); Create(out item); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); ref var alias = ref item; alias = new MenuFlyoutItem(); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); Action replace = () => item = new MenuFlyoutItem(); replace(); menu.Items(item);")]
	[TestCase("MenuItem item; item = new MenuItem(); menu.Items(item);")]
	[TestCase("var items = new[] { new MenuItem() }; items[0] = new MenuFlyoutItem(); menu.Items(items);")]
	[TestCase("IMenuElement[] items = [new MenuItem()]; menu.Items([.. items]);")]
	[TestCase("menu.Items([.. files.Select(CreateItemFor)]);")]
	[TestCase("menu.Items([.. files.Select(file => new MenuItem()).Where(item => item.IsEnabled)]);")]
	[TestCase("menu.Items([.. files.Select(file => CreateItem())]);")]
	[TestCase("menu.Items([.. new OwnList().Select(file => new MenuItem())]);")]
	[TestCase("menu.Items([.. new List<IMenuElement> { new MenuItem() }]);")]
	[TestCase("menu.Items(new MenuFlyoutSubItem { new MenuItem() });")]
	[TestCase("menu.Add(new MenuItem()); new MenuFlyoutSubItem().Add(new ToolbarItem());")]
	[TestCase("menu.Items((new MenuItem() as MenuFlyoutItem)!);")]
	[TestCase("menu.Items((OwnElement)new MenuItem());")]
	[TestCase("menu.Items(missing!); menu.Items((IMenuElement)null!); menu.Items();")]
	[TestCase("new OwnMenu().Items(new MenuItem()); menu.Items(1, new ToolbarItem());")]
	[TestCase("new OwnDropDown().Items(new MenuItem(), new ToolbarItem());")]
	[TestCase("T Fill<T>(T own) where T : Element, IList<IMenuElement> => own.Items(new MenuItem());")]
	[TestCase("var item = new MenuItem(); Create(out item!); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); Replace(ref item!); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); ref var alias = ref item!; alias = new MenuFlyoutItem(); menu.Items(item);")]
	[TestCase("var item = new MenuItem(); (item) = new MenuFlyoutItem(); menu.Items(item);")]
	[TestCase("OwnElement item = new MenuItem(); menu.Items(item);")]
	[TestCase("var items = files.Select(file => new MenuItem()).ToArray(); items[0] = new MenuFlyoutItem(); menu.Items(items);")]
	public async Task Analyze_CreatedTypeIsNotShownOrCanBeShown_ReportsNothing(string statements)
	{
		// Arrange
		const string members = """
			MenuItem CreateItem() => new MenuFlyoutItem();
			MenuItem CreateItemFor(string file) => new MenuItem();
			void Replace(ref MenuItem item) => item = new MenuFlyoutItem();
			void Create(out MenuItem item) => item = new MenuFlyoutItem();

			class OwnMenuItem : MenuItem { }
			class OwnToolbarItem : ToolbarItem { }
			class OwnSwipeItem : SwipeItem { }
			class OwnFlyoutItem : MenuFlyoutItem { }

			class OwnElement : Element, IMenuElement
			{
				public string Text => "";
				public Microsoft.Maui.Graphics.Color TextColor => Microsoft.Maui.Graphics.Colors.Black;
				public Microsoft.Maui.Font Font => default;
				public double CharacterSpacing => 0;
				public bool IsEnabled => true;
				public IImageSource? Source => null;
				public bool IsAnimationPlaying => false;
				public void UpdateIsLoading(bool isLoading) { }
				public void Clicked() { }

				public static implicit operator OwnElement(MenuItem item) => new OwnElement();
			}

			public class OwnList { }

			public class OwnMenu { }

			class OwnDropDown : Element, IList<IMenuElement>
			{
				readonly List<IMenuElement> items = [];

				public IMenuElement this[int index] { get => items[index]; set => items[index] = value; }
				public int Count => items.Count;
				public bool IsReadOnly => false;
				public void Add(IMenuElement item) => items.Add(item);
				public void Clear() => items.Clear();
				public bool Contains(IMenuElement item) => items.Contains(item);
				public void CopyTo(IMenuElement[] array, int arrayIndex) => items.CopyTo(array, arrayIndex);
				public IEnumerator<IMenuElement> GetEnumerator() => items.GetEnumerator();
				System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
				public int IndexOf(IMenuElement item) => items.IndexOf(item);
				public void Insert(int index, IMenuElement item) => items.Insert(index, item);
				public bool Remove(IMenuElement item) => items.Remove(item);
				public void RemoveAt(int index) => items.RemoveAt(index);
			}
			""";
		var source = CreatePage(statements, members, "using Microsoft.Maui.Controls;") + """

			static class AppExtensions
			{
				public static Microsoft.Maui.Controls.MenuItem Customize(this Microsoft.Maui.Controls.MenuItem item) => new Microsoft.Maui.Controls.MenuFlyoutItem();
				public static void Items(this Microsoft.Maui.Controls.MenuBarItem menu, int count, Microsoft.Maui.Controls.MenuItem item) { }
				public static void Items(this MenuPage.OwnMenu menu, params Microsoft.Maui.Controls.MenuItem[] items) { }
				public static Microsoft.Maui.IMenuElement[] Select(this MenuPage.OwnList list, System.Func<string, Microsoft.Maui.Controls.MenuItem> create) => [];
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(source);
	}

	// The editor analyzes code that doesn't compile yet, and following a local to itself would never end
	[TestCase("var item = {|CS0841:item|}; menu.Items(item);")]
	[TestCase("var first = {|CS0841:second|}; var second = first; menu.Items(second);")]
	[TestCase("MenuItem item = {|CS0165:item|}; menu.Items(item);")]
	public async Task Analyze_LocalDeclaredWithItself_ReportsNothing(string statements)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(statements));
	}

	[Test]
	public async Task Analyze_AppClassNamedLikeAMauiItem_ReportsNothing()
	{
		// Arrange
		var source = CreatePage("menu.Items(new ToolbarItem());", "class ToolbarItem : Microsoft.Maui.Controls.MenuFlyoutItem { }");

		// Act & Assert
		await VerifyAnalyzerAsync(source);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Analyze_TurkishCulture_ReportsTheSameTitleAndMessage(string culture)
	{
		// Arrange
		var (previousCulture, previousUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);

		try
		{
			var rule = new UnsupportedMenuItemAnalyzer().SupportedDiagnostics[0];

			// Act & Assert
			await VerifyAnalyzerAsync(CreatePage("menu.Items({|#0:new ToolbarItem|}());"), Diagnostic().WithLocation(0).WithLocation(0).WithArguments("ToolbarItem"));

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(rule.Id, Is.EqualTo("MCTM023"));
				Assert.That(rule.Title.ToString(CultureInfo.CurrentUICulture), Is.EqualTo("Item that .NET MAUI can't show in a menu"));
				Assert.That(string.Format(CultureInfo.CurrentCulture, rule.MessageFormat.ToString(CultureInfo.CurrentUICulture), "ToolbarItem"),
					Is.EqualTo("'ToolbarItem' can't be shown in a menu: .NET MAUI throws an exception when it builds the menu. Use a 'MenuFlyoutItem'."));
			});
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previousCulture, previousUICulture);
		}
	}

	// The rule reports these types without naming them, so a new one in the next .NET MAUI shows up here
	[Test]
	public void ControlsTypes_ThatAMenuCannotShow_AreMenuItemToolbarItemAndSwipeItem()
	{
		// Act
		var types = typeof(MenuItem).Assembly.GetExportedTypes()
			.Where(static type => type is { IsAbstract: false, IsInterface: false }
				&& typeof(Microsoft.Maui.IMenuElement).IsAssignableFrom(type)
				&& !typeof(Microsoft.Maui.IMenuFlyoutItem).IsAssignableFrom(type))
			.Select(static type => type.FullName);

		// Assert
		Assert.That(types, Is.EquivalentTo(new[] { "Microsoft.Maui.Controls.MenuItem", "Microsoft.Maui.Controls.ToolbarItem", "Microsoft.Maui.Controls.SwipeItem" }));
	}
}