using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.RebuildOnHotReloadAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.RebuildOnHotReloadCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.RebuildOnHotReloadSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class RebuildOnHotReloadAnalyzerTests
{
	static IEnumerable<TestCaseData> ReportedShapes()
	{
		yield return Shape("NotPartial", "NotPartial", "[RebuildOnHotReload] class {|#0:Page|} : ContentPage { public Page() => Content = new Label(); }", "Page", "Page");
		yield return Shape("ContainingClassNotPartial", "NotPartial", "class Outer { [RebuildOnHotReload] public partial class {|#0:Page|} : ContentPage { public Page() => Content = new Label(); } }", "Page", "Outer");
		yield return Shape("FileLocal", "FileLocalClass", "[RebuildOnHotReload] file partial class {|#0:Page|} : ContentPage { public Page() => Content = new Label(); }", "Page");
		yield return Shape("Parameter", "KeepInField", "[RebuildOnHotReload] partial class Page : ContentPage { public Page(string title) => Content = new Label().Text({|#0:title|}); }", "Page", "title");
		yield return Shape("StateThatThePageUsesToo", "KeepInField", "class Model { public string Search => \"a\"; }\n[RebuildOnHotReload] partial class Page : ContentPage { public Page() { var model = new Model(); BindingContext = model; Content = new Label().Text({|#0:model|}.Search); } }", "Page", "model");
		yield return Shape("SetBinding", "SetBindingWithLambda", "[RebuildOnHotReload] partial class Page : ContentPage { public Page() => Content = new Label().Invoke(static label => {|#0:label.SetBinding(Label.TextProperty, static (string text) => text)|}); }", "Page");
		yield return Shape("FileLocalRows", "FileLocalTypeUsed", "[RebuildOnHotReload] partial class Page : ContentPage { public Page() => Content = new Label().Row({|#0:Row|}.Top); }\nfile enum Row { Top }", "Page", "Row");
		yield return Shape("FileLocalExtensionMethod", "FileLocalTypeUsed", "[RebuildOnHotReload] partial class Page : ContentPage { public Page() => Content = new Label().{|#0:Big|}(); }\nfile static class LabelExtensions { public static Label Big(this Label label) => label; }", "Page", "LabelExtensions");
		yield return Shape("PageEventThatDoesMore", "ViewInHandler", "[RebuildOnHotReload] partial class Page : ContentPage { public Page() { var label = new Label(); Loaded += (_, _) => { Title = \"a\"; {|#0:label|}.Text = \"a\"; }; Content = label; } }", "Page", "label");
		yield return Shape("ToolbarItemNextToTheContent", "OtherWork", "[RebuildOnHotReload] partial class Page : ContentPage { public Page() { if (Width > 0) { {|#0:ToolbarItems.Add(new ToolbarItem())|}; Content = new Label(); } } }", "Page", "ToolbarItems.Add(new ToolbarItem())");
		yield return Shape("EventInAMethod", "OtherWork", "[RebuildOnHotReload] partial class Page : ContentPage { Label label; public Page() { {|#0:Create()|}; Content = label; } void Create() { label = new(); Loaded\n\t+= (_, _) => { }; } }", "Page", "Loaded += ...");
		yield return Shape("TwoConstructors", "DifferentContent", "[RebuildOnHotReload] partial class Page : ContentPage { public Page(int count) { Content = new Label(); } public Page(string name) { {|#0:Content = new Button();|} } }", "Page");
		yield return Shape("NoContent", "NoContent", "[RebuildOnHotReload] partial class {|#0:Page|} : ContentPage { }", "Page");
		yield return Shape("Generic", "NoContent", "[RebuildOnHotReload] partial class {|#0:Page|}<T> : ContentPage { }", "Page<T>");
		yield return Shape("BasePageWithoutTheAttribute", "BaseClassWithoutAttribute", "class BasePage<T> : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class {|#0:Page|} : BasePage<int> { public Page() => Content.Scale = 2; }", "Page", "BasePage<int>");

		static TestCaseData Shape(string name, string reason, string declarations, params object[] arguments) =>
			new TestCaseData(reason, declarations, arguments).SetArgDisplayNames(name);
	}

	[TestCaseSource(nameof(ReportedShapes))]
	public async Task ClassThatGetsNoRebuild_IsReportedWithItsReason(string reason, string declarations, object[] arguments)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(Source(declarations), Expected(reason, 0, arguments));
	}

	[TestCase("[RebuildOnHotReload] partial class Page : ContentPage { public Page() => Content = new Label(); }")]
	[TestCase("class Page : ContentPage { public Page(string title) => Content = new Label().Text(title); }")]
	[TestCase("class Page : ContentPage { }")]
	[TestCase("[RebuildOnHotReload] partial class Page : ContentPage { public Page() => Content = Create(); static Label Create() => new Label().Row(Row.Top); }\nfile enum Row { Top }")]
	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] class Page : BasePage { }")]
	[TestCase("[RebuildOnHotReload] partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; Content = new Label().Text(title); } }")]
	[TestCase("[RebuildOnHotReload] partial class Page : ContentPage { public Page() { var label = new Label(); ToolbarItems.Add(new ToolbarItem()); Content = label; label.Text = \"a\"; } }")]
	[TestCase("abstract class BasePage : ContentPage { protected BasePage() { Build(); } protected abstract void Build(); }\n[RebuildOnHotReload] partial class Page : BasePage { protected override void Build() => Content = new Label(); }")]
	[TestCase("[RebuildOnHotReload] partial class Page : ContentPage { Label Header { get; } public Page() => Content = Header = new Label(); }")]
	public async Task ClassThatGetsARebuildOrHasNoAttribute_IsNotReported(string declarations)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(Source(declarations));
	}

	[Test]
	public async Task ClassInGeneratedCode_IsNotReported()
	{
		// Arrange
		var source = "// <auto-generated/>\n" + Source("[RebuildOnHotReload] partial class Page : ContentPage { }");

		// Act & Assert
		await VerifyAnalyzerAsync(source);
	}

	[Test]
	[SetCulture("tr-TR")]
	public async Task Message_NamesTheClassTheReasonAndWhatToDo()
	{
		// Arrange
		var expected = Diagnostic().WithLocation(0).WithMessage("'INFO' isn't rebuilt after a Hot Reload, because 'INFO' isn't partial. Make 'INFO' partial.");

		// Act & Assert
		await VerifyAnalyzerAsync(Source("[RebuildOnHotReload] class {|#0:INFO|} : ContentPage { public INFO() => Content = new Label(); }"), expected);
	}
	// A Grid has no Content, so the message can't only say to set it
	[Test]
	public async Task Message_ForAViewWithoutContent_SaysWhereTheAttributeGoes()
	{
		// Arrange
		var expected = Diagnostic().WithLocation(0).WithMessage("'Card' isn't rebuilt after a Hot Reload, because neither a constructor nor exactly one void method without parameters sets its Content. Set Content in one of them. An override such as OnAppearing doesn't count. A class without Content, such as a Grid or a Shell, can't be rebuilt itself: put [RebuildOnHotReload] on the pages or views with Content instead.");

		// Act & Assert
		await VerifyAnalyzerAsync(Source("[RebuildOnHotReload] partial class {|#0:Card|} : Grid { public Card(string title) => Children.Add(new Label().Text(title)); }"), expected);
	}
}