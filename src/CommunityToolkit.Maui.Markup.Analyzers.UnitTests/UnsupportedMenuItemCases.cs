using System.Globalization;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.UnsupportedMenuItemAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.UnsupportedMenuItemCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>
/// Each case is a method body, the body that the code fix writes, and the diagnostics: <c>location:Type</c>, or <c>use:creation:Type</c> when a variable passes the item.
/// The analyzer tests and the fix tests share them, so every reported pattern is fixed too.
/// </summary>
static class UnsupportedMenuItemCases
{
	public static IEnumerable<TestCaseData> Reported()
	{
		yield return Case("NewMenuItem", "menu.Items({|#0:new MenuItem|}());", "menu.Items(new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("NewToolbarItem", "menu.Items({|#0:new ToolbarItem|}());", "menu.Items(new MenuFlyoutItem());", "0:ToolbarItem");
		yield return Case("NewSwipeItem", "menu.Items({|#0:new SwipeItem|}());", "menu.Items(new MenuFlyoutItem());", "0:SwipeItem");
		yield return Case("ObjectInitializer", "menu.Items({|#0:new ToolbarItem|} { Text = \"New\" });", "menu.Items(new MenuFlyoutItem { Text = \"New\" });", "0:ToolbarItem");
		yield return Case("FluentChain", "menu.Items({|#0:new ToolbarItem|}().Text(\"New\").Invoke(item => item.IsEnabled = false));", "menu.Items(new MenuFlyoutItem().Text(\"New\").Invoke(item => item.IsEnabled = false));", "0:ToolbarItem");
		yield return Case("EachArgument", "menu.Items({|#0:new MenuItem|}(), new MenuFlyoutItem(), {|#1:new SwipeItem|}());", "menu.Items(new MenuFlyoutItem(), new MenuFlyoutItem(), new MenuFlyoutItem());", "0:MenuItem", "1:SwipeItem");
		yield return Case("CollectionExpression", "menu.Items([new MenuFlyoutItem(), {|#0:new ToolbarItem|}()]);", "menu.Items([new MenuFlyoutItem(), new MenuFlyoutItem()]);", "0:ToolbarItem");
		yield return Case("ArrayOfTheInterface", "menu.Items(new IMenuElement[] { {|#0:new ToolbarItem|}() });", "menu.Items(new IMenuElement[] { new MenuFlyoutItem() });", "0:ToolbarItem");
		yield return Case("ArrayOfMenuItem", "menu.Items(new MenuItem[] { {|#0:new MenuItem|}() });", "menu.Items(new MenuItem[] { new MenuFlyoutItem() });", "0:MenuItem");
		yield return Case("ImplicitArray", "menu.Items(new[] { {|#0:new MenuItem|}() });", "menu.Items(new[] { new MenuFlyoutItem() });", "0:MenuItem");
		yield return Case("SpreadOfArray", "menu.Items([.. new[] { {|#0:new MenuItem|}() }]);", "menu.Items([.. new[] { new MenuFlyoutItem() }]);", "0:MenuItem");
		yield return Case("NestedSpread", "menu.Items([.. (IMenuElement[])[.. new[] { {|#0:new MenuItem|}() }]]);", "menu.Items([.. (IMenuElement[])[.. new[] { new MenuFlyoutItem() }]]);", "0:MenuItem");
		yield return Case("ConditionalItem", "menu.Items(flag ? {|#0:new MenuItem|}() : {|#1:new SwipeItem|}());", "menu.Items(flag ? new MenuFlyoutItem() : new MenuFlyoutItem());", "0:MenuItem", "1:SwipeItem");
		yield return Case("ConditionalLists", "menu.Items(flag ? [{|#0:new ToolbarItem|}()] : [new MenuFlyoutItem()]);", "menu.Items(flag ? [new MenuFlyoutItem()] : [new MenuFlyoutItem()]);", "0:ToolbarItem");
		yield return Case("SwitchExpression", "menu.Items(number switch { 0 => {|#0:new MenuItem|}(), 1 => new MenuFlyoutItem(), _ => throw new InvalidOperationException() });", "menu.Items(number switch { 0 => new MenuFlyoutItem(), 1 => new MenuFlyoutItem(), _ => throw new InvalidOperationException() });", "0:MenuItem");
		yield return Case("CoalesceRight", "menu.Items(missing ?? {|#0:new MenuItem|}());", "menu.Items(missing ?? new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("CoalesceLeft", "menu.Items({|#0:new MenuItem|}() ?? missing!);", "menu.Items(new MenuFlyoutItem() ?? missing!);", "0:MenuItem");
		yield return Case("ParenthesesCastAndSuppression", "menu.Items((IMenuElement)(({|#0:new MenuItem|}())!));", "menu.Items((IMenuElement)((new MenuFlyoutItem())!));", "0:MenuItem");
		yield return Case("AsTheInterface", "menu.Items(({|#0:new MenuItem|}() as IMenuElement)!);", "menu.Items((new MenuFlyoutItem() as IMenuElement)!);", "0:MenuItem");
		yield return Case("TargetTypedNewBehindACast", "menu.Items((MenuItem){|#0:new()|});", "menu.Items((MenuItem)new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("VarLocal", "var item = {|#1:new ToolbarItem|}(); menu.Items({|#0:item|});", "var item = new MenuFlyoutItem(); menu.Items(item);", "0:1:ToolbarItem");
		yield return Case("LocalInACollection", "var item = {|#1:new ToolbarItem|}(); menu.Items([{|#0:item|}]);", "var item = new MenuFlyoutItem(); menu.Items([item]);", "0:1:ToolbarItem");
		yield return Case("ExplicitMenuItemLocal", "MenuItem item = {|#1:new MenuItem|}(); menu.Items({|#0:item|});", "MenuItem item = new MenuFlyoutItem(); menu.Items(item);", "0:1:MenuItem");
		yield return Case("TargetTypedNewLocal", "MenuItem item = {|#1:new()|}; menu.Items({|#0:item|});", "MenuItem item = new MenuFlyoutItem(); menu.Items(item);", "0:1:MenuItem");
		yield return Case("TargetTypedNewWithInitializerLocal", "MenuItem item = {|#1:new()|} { Text = \"New\" }; menu.Items({|#0:item|});", "MenuItem item = new MenuFlyoutItem() { Text = \"New\" }; menu.Items(item);", "0:1:MenuItem");
		yield return Case("ExplicitToolbarItemLocal", "ToolbarItem item = {|#1:new ToolbarItem|}(); menu.Items({|#0:item|});", "MenuFlyoutItem item = new MenuFlyoutItem(); menu.Items(item);", "0:1:ToolbarItem");
		yield return Case("NullableSwipeItemLocal", "SwipeItem? item = {|#1:new SwipeItem|}(); menu.Items({|#0:item|}!);", "MenuFlyoutItem? item = new MenuFlyoutItem(); menu.Items(item!);", "0:1:SwipeItem");
		yield return Case("ExplicitToolbarItemLocalWithChain", "ToolbarItem item = {|#1:new ToolbarItem|}().Text(\"New\"); menu.Items({|#0:item|});", "MenuFlyoutItem item = new MenuFlyoutItem().Text(\"New\"); menu.Items(item);", "0:1:ToolbarItem");
		yield return Case("LocalOfALocal", "var first = {|#1:new MenuItem|}(); var second = first; menu.Items({|#0:second|});", "var first = new MenuFlyoutItem(); var second = first; menu.Items(second);", "0:1:MenuItem");
		yield return Case("ConditionalLocal", "var item = flag ? {|#2:new MenuItem|}() : new MenuFlyoutItem(); menu.Items({|#0:item|});", "var item = flag ? new MenuFlyoutItem() : new MenuFlyoutItem(); menu.Items(item);", "0:2:MenuItem");
		yield return Case("LocalPassedTwice", "var item = {|#2:new MenuItem|}(); menu.Items({|#0:item|}, {|#1:item|});", "var item = new MenuFlyoutItem(); menu.Items(item, item);", "0:2:MenuItem", "1:2:MenuItem");
		yield return Case("LocalPassedToTwoCalls", "var item = {|#2:new MenuItem|}(); menu.Items({|#0:item|}); menu.Items({|#1:item|});", "var item = new MenuFlyoutItem(); menu.Items(item); menu.Items(item);", "0:2:MenuItem", "1:2:MenuItem");
		yield return Case("OtherLocalOfTheSameNameIsWritten", "{ var item = {|#1:new MenuItem|}(); menu.Items({|#0:item|}); } { var item = new MenuFlyoutItem(); item = new MenuFlyoutItem(); }", "{ var item = new MenuFlyoutItem(); menu.Items(item); } { var item = new MenuFlyoutItem(); item = new MenuFlyoutItem(); }", "0:1:MenuItem");
		yield return Case("SelectSpread", "menu.Items([.. files.Select(file => {|#0:new MenuItem|}().Text(file))]);", "menu.Items([.. files.Select(file => new MenuFlyoutItem().Text(file))]);", "0:MenuItem");
		yield return Case("SelectToArray", "menu.Items(files.Select(file => {|#0:new ToolbarItem|}()).ToArray());", "menu.Items(files.Select(file => new MenuFlyoutItem()).ToArray());", "0:ToolbarItem");
		yield return Case("SelectToList", "menu.Items([.. files.Select((file, index) => {|#0:new MenuItem|}()).ToList()]);", "menu.Items([.. files.Select((file, index) => new MenuFlyoutItem()).ToList()]);", "0:MenuItem");
		yield return Case("SelectWithABlock", "menu.Items([.. files.Select(file => { Func<MenuItem> createOther = () => new MenuItem(); if (flag) { return {|#0:new SwipeItem|}(); } return (IMenuElement)new MenuFlyoutItem(); })]);", "menu.Items([.. files.Select(file => { Func<MenuItem> createOther = () => new MenuItem(); if (flag) { return new MenuFlyoutItem(); } return (IMenuElement)new MenuFlyoutItem(); })]);", "0:SwipeItem");
		yield return Case("SubMenu", "menu.Items(new MenuFlyoutSubItem().Text(\"Sub\").Items({|#0:new MenuItem|}()));", "menu.Items(new MenuFlyoutSubItem().Text(\"Sub\").Items(new MenuFlyoutItem()));", "0:MenuItem");
		yield return Case("MenuFlyout", "new MenuFlyout().Items({|#0:new MenuItem|}());", "new MenuFlyout().Items(new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("NullConditionalCall", "MenuBarItem? optionalMenu = flag ? menu : null; optionalMenu?.Items({|#0:new MenuItem|}());", "MenuBarItem? optionalMenu = flag ? menu : null; optionalMenu?.Items(new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("StaticForm", "MenuElementExtensions.Items(menu, {|#0:new MenuItem|}());", "MenuElementExtensions.Items(menu, new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("NamedArgument", "MenuElementExtensions.Items(items: [{|#0:new MenuItem|}()], menu: menu);", "MenuElementExtensions.Items(items: [new MenuFlyoutItem()], menu: menu);", "0:MenuItem");
		yield return Case("QualifiedName", "menu.Items({|#0:new Microsoft.Maui.Controls.MenuItem|}());", "menu.Items(new Microsoft.Maui.Controls.MenuFlyoutItem());", "0:MenuItem");
		yield return Case("GlobalQualifiedName", "menu.Items({|#0:new global::Microsoft.Maui.Controls.ToolbarItem|}());", "menu.Items(new global::Microsoft.Maui.Controls.MenuFlyoutItem());", "0:ToolbarItem");
		yield return Case("CommentsAndLines", "menu.Items(\n// First\n{|#0:new /* kind */ ToolbarItem|} /* after */ ()\n\t.Text(\"New\"));", "menu.Items(\n// First\nnew /* kind */ MenuFlyoutItem /* after */ ()\n\t.Text(\"New\"));", "0:ToolbarItem");
		yield return Case("CommentsAroundTargetTypedNew", "MenuItem item = {|#1:new /* kind */ ()|}; menu.Items({|#0:item|});", "MenuItem item = new /* kind */ MenuFlyoutItem(); menu.Items(item);", "0:1:MenuItem");
		yield return Case("BindWithAProperty", "menu.Items({|#0:new SwipeItem|}().Bind(MenuItem.TextProperty, static (ViewModel viewModel) => viewModel.Name));", "menu.Items(new MenuFlyoutItem().Bind(MenuItem.TextProperty, static (ViewModel viewModel) => viewModel.Name));", "0:SwipeItem");
		yield return Case("OtherControlsAreBound", "var label = new Label().Bind(nameof(ViewModel.Name)); menu.Items({|#0:new ToolbarItem|}());", "var label = new Label().Bind(nameof(ViewModel.Name)); menu.Items(new MenuFlyoutItem());", "0:ToolbarItem");
		yield return Case("OtherControlsUseTheirProperties", "var label = new Label().Bind(Label.TextProperty, nameof(ViewModel.Name)); menu.Items({|#0:new ToolbarItem|}());", "var label = new Label().Bind(Label.TextProperty, nameof(ViewModel.Name)); menu.Items(new MenuFlyoutItem());", "0:ToolbarItem");
		yield return Case("OtherErrorInTheMethod", "int count = {|CS0029:\"one\"|}; menu.Items({|#0:new MenuItem|}());", "int count = {|CS0029:\"one\"|}; menu.Items(new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("ConditionalOrNullLocal", "ToolbarItem? item = flag ? {|#1:new ToolbarItem|}() : null; menu.Items({|#0:item|}!);", "MenuFlyoutItem? item = flag ? new MenuFlyoutItem() : null; menu.Items(item!);", "0:1:ToolbarItem");
		yield return Case("SwitchLocal", "ToolbarItem item = number switch { 0 => {|#1:new ToolbarItem|}(), _ => throw new InvalidOperationException() }; menu.Items({|#0:item|});", "MenuFlyoutItem item = number switch { 0 => new MenuFlyoutItem(), _ => throw new InvalidOperationException() }; menu.Items(item);", "0:1:ToolbarItem");
		yield return Case("SelectToArrayOfTheInterface", "menu.Items(files.Select(file => {|#0:new MenuItem|}()).ToArray<IMenuElement>());", "menu.Items(files.Select(file => new MenuFlyoutItem()).ToArray<IMenuElement>());", "0:MenuItem");
		yield return Case("LocalFunctionInTheSelect", "menu.Items([.. files.Select(file => { MenuItem CreateOther() => new MenuItem(); return (IMenuElement)(flag ? {|#0:new SwipeItem|}() : new MenuFlyoutItem()); })]);", "menu.Items([.. files.Select(file => { MenuItem CreateOther() => new MenuItem(); return (IMenuElement)(flag ? new MenuFlyoutItem() : new MenuFlyoutItem()); })]);", "0:SwipeItem");
		yield return Case("ParenthesizedLocal", "ToolbarItem item = ({|#1:new ToolbarItem|}()); menu.Items({|#0:item|});", "MenuFlyoutItem item = (new MenuFlyoutItem()); menu.Items(item);", "0:1:ToolbarItem");
		yield return Case("SuppressedLocal", "var item = {|#1:new ToolbarItem|}()!; menu.Items({|#0:item|});", "var item = new MenuFlyoutItem()!; menu.Items(item);", "0:1:ToolbarItem");
		yield return Case("LocalSelect", "var items = files.Select(file => {|#1:new MenuItem|}()); menu.Items([.. {|#0:items|}]);", "var items = files.Select(file => new MenuFlyoutItem()); menu.Items([.. items]);", "0:1:MenuItem");
		yield return Case("MenuDerivedFromAMauiMenu", "new FileMenu().Items({|#0:new MenuItem|}());", "new FileMenu().Items(new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("MenuTypeParameter", "T Fill<T>(T flyout) where T : MenuFlyout => flyout.Items({|#0:new MenuItem|}());", "T Fill<T>(T flyout) where T : MenuFlyout => flyout.Items(new MenuFlyoutItem());", "0:MenuItem");
		yield return Case("CastToMenuItemKeepsTheFix", "menu.Items({|#0:new MenuItem|}().Invoke(item => item.Clicked += (sender, e) => ((MenuItem)sender!).Text = \"Unpin\"));", "menu.Items(new MenuFlyoutItem().Invoke(item => item.Clicked += (sender, e) => ((MenuItem)sender!).Text = \"Unpin\"));", "0:MenuItem");
		yield return Case("BindWithoutAPropertyOnMenuItem", "menu.Items({|#0:new MenuItem|}().Bind(nameof(ViewModel.Name)));", "menu.Items(new MenuFlyoutItem().Bind(nameof(ViewModel.Name)));", "0:MenuItem");
	}

	public const string Members = """
		class ViewModel
		{
			public string Name { get; } = "";
		}

		class FileMenu : MenuBarItem { }
		""";

	static TestCaseData Case(string name, string statements, string fixedStatements, params string[] diagnostics)
		=> new TestCaseData(statements, fixedStatements, diagnostics).SetArgDisplayNames(name);

	public static DiagnosticResult[] CreateDiagnostics(string[] diagnostics)
		=> [.. diagnostics.Select(static diagnostic =>
		{
			var parts = diagnostic.Split(':');
			var use = int.Parse(parts[0], CultureInfo.InvariantCulture);
			var creation = int.Parse(parts[^2], CultureInfo.InvariantCulture);

			return Diagnostic().WithLocation(use).WithLocation(creation).WithArguments(parts[^1]);
		})];
}