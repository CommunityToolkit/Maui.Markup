using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>Runs templates that MCTM014 reports in a real .NET MAUI object tree, to check that each one throws or isn't shown. The platform code of an ItemsView can't run here.</summary>
[TestFixture]
class TemplateContentAnalyzerRuntimeTests : BaseMarkupTestFixture
{
	// Deliberate mistakes: these cases check that .NET MAUI fails where MCTM014 reports.
#pragma warning disable MCTM014
	static IEnumerable<TestCaseData> WrongTemplates()
	{
		yield return Case<InvalidCastException>("LayoutItemTemplate", static () => new VerticalStackLayout().ItemTemplate(() => new ContentPage()).ItemsSource(new[] { "A" }));
		yield return Case<InvalidCastException>("LayoutItemTemplateCreatesTemplate", static () => new VerticalStackLayout().ItemTemplate(CreateTemplate).ItemsSource(new[] { "A" }));
		yield return Case<InvalidCastException>("LayoutTypedTemplate", static () => new VerticalStackLayout().ItemTemplate(new DataTemplate<ContentPage>()).ItemsSource(new[] { "A" }));
		yield return Case<InvalidCastException>("LayoutItemTemplateSelector", static () => new VerticalStackLayout().ItemTemplateSelector(new TemplateSelector<string>().Default(() => new ContentPage())).ItemsSource(new[] { "A" }));
		yield return Case<InvalidCastException>("LayoutEmptyViewTemplate", static () => new VerticalStackLayout().EmptyViewTemplate(() => new ContentPage()).ItemsSource(Array.Empty<string>()));
		yield return Case<NotSupportedException>("LayoutSelectorAsItemTemplate", static () => new VerticalStackLayout().ItemTemplate(new TemplateSelector<string>().Default(() => new Label())));
		yield return Case<NotSupportedException>("ViewControlTemplate", static () => new ContentView().ControlTemplate(() => new ContentPage()));
		yield return Case<NotSupportedException>("PageControlTemplate", static () => new ContentPage().ControlTemplate(() => new ContentPage()));
		yield return Case<InvalidCastException>("ShellContentTemplate", static () => ((IShellContentController)new ShellContent { ContentTemplate = new DataTemplate(() => new Label()) }).GetOrCreateContent());
		yield return Case<InvalidCastException>("IndicatorTemplate", static () => _ = new IndicatorView { ItemsSource = new[] { "A" }, IndicatorTemplate = new DataTemplate(() => new ContentPage()) });
	}

	[TestCaseSource(nameof(WrongTemplates))]
	public void Template_CreatesWrongType_Throws(Action createControl, Type exceptionType)
	{
		// Act & Assert
		Assert.That(() => createControl(), Throws.InstanceOf(exceptionType));
	}

	[Test]
	public void TabbedPageItemTemplate_CreatesView_ShowsAnotherPage()
	{
		// Arrange
		var tabbedPage = new TabbedPage { ItemTemplate = new DataTemplate(static () => new Label()) };

		// Act
		tabbedPage.ItemsSource = new[] { "A" };

		// Assert
		Assert.That(tabbedPage.Children, Has.Count.EqualTo(1));
		Assert.That(tabbedPage.Children[0].Title, Is.EqualTo("A"));
	}

	[Test]
	public void LayoutEmptyView_IsFunction_ShowsNameOfItsType()
	{
		// Arrange
		var layout = new VerticalStackLayout().EmptyView(static () => new Label().Text("Nobody"));

		// Act
		layout.ItemsSource(Array.Empty<string>());

		// Assert
		Assert.That(((Label)layout.Children[0]).Text, Does.StartWith("System.Func`1"));
	}

	[Test]
	public void LayoutEmptyView_IsTemplate_ShowsNameOfItsType()
	{
		// Arrange
		var layout = new VerticalStackLayout().EmptyView(new DataTemplate(static () => new Label()));

		// Act
		layout.ItemsSource(Array.Empty<string>());

		// Assert
		Assert.That(((Label)layout.Children[0]).Text, Is.EqualTo(typeof(DataTemplate).FullName));
	}

#pragma warning disable CS0618 // ListView is obsolete in .NET MAUI 11, but apps still use it
	[Test]
	public void ListViewItemTemplate_CreatesView_ShowsTextOfTheItem()
	{
		// Arrange
		var listView = new ListView { ItemTemplate = new DataTemplate(static () => new Label()), ItemsSource = new[] { "A" } };

		// Act
		var cell = ((ITemplatedItemsView<Cell>)listView).TemplatedItems[0];

		// Assert
		Assert.That(cell, Is.InstanceOf<TextCell>().With.Property(nameof(TextCell.Text)).EqualTo("A"));
	}
#pragma warning restore CS0618
#pragma warning restore MCTM014

	static DataTemplate CreateTemplate() => new(static () => new Label());

	static TestCaseData Case<TException>(string name, Action createControl) where TException : Exception
		=> new TestCaseData(createControl, typeof(TException)).SetArgDisplayNames(name);
}