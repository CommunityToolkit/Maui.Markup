using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ShellContentExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void ContentTemplate_PageWithAService_IsCreatedByTheServices()
	{
		// Arrange
		var content = new ShellContent().Title("title").ContentTemplate<PageWithService>();
		_ = AddHandler(new Shell().Items(content));

		// Act
		var page = ((IShellContentController)content).GetOrCreateContent();

		// Assert
		Assert.That(page, Is.InstanceOf<PageWithService>().With.Property(nameof(PageWithService.Service)).Not.Null);
	}

	[Test]
	public void Content_NullAfterAPage_RemovesThePage()
	{
		// Arrange
		var page = new ContentPage();
		var content = new ShellContent().Content(page);

		// Act
		content.Content(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(content.Content, Is.Null);
			Assert.That(page.Parent, Is.Null);
		}
	}

	[Test]
	public void QueryParameters_WithQueryString_ParameterWinsAndReachesTheViewModel()
	{
		// Arrange
		var viewModel = new QueryViewModel();
		var content = new ShellContent()
			.Content(new ContentPage { BindingContext = viewModel })
			.QueryString("id=1&name=A%20B")
			.QueryParameter("id", 2)
			.QueryParameters(new ShellContentQueryParameter().Name("bound").Bind(ShellContentQueryParameter.ValueProperty, static (QuerySource source) => source.Value), null);

		// Act
		var shell = new Shell().Items(content);
		shell.BindingContext = new QuerySource("from the view model");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(content.QueryParameters, Has.Count.EqualTo(2));
			Assert.That(viewModel.Query, Is.EquivalentTo(new Dictionary<string, object> { ["id"] = 2, ["name"] = "A B", ["bound"] = "from the view model" }));
		}
	}

	[Test]
	public void QueryString_TurkishOrAzerbaijaniCulture_IsNotCaseMapped([Values("tr-TR", "az-Latn-AZ")] string cultureName)
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		var viewModel = new QueryViewModel();

		// Act
		_ = new Shell().Items(new ShellContent().Content(new ContentPage { BindingContext = viewModel }).QueryString("id=I"));

		// Assert
		Assert.That(viewModel.Query, Is.EquivalentTo(new Dictionary<string, object> { ["id"] = "I" }));
	}

	[Test]
	public void MenuItems_ContentInTheShell_ShowInTheFlyout()
	{
		// Arrange
		var (first, second) = (new MenuItem(), new MenuItem());
		var content = new ShellContent().Content(new ContentPage()).MenuItems(first).MenuItems(second);

		// Act
		var shell = new Shell().Items(content);

		// Assert
		Assert.That(((IShellController)shell).GenerateFlyoutGrouping().SelectMany(static group => group), Is.EqualTo(new Element[] { content, first, second }));
	}

	[Test]
	public void MenuItems_DerivedShellContent_KeepsItsType()
	{
		// Act
		var content = new DerivedShellContent()
			.Content(new ContentPage())
			.QueryParameters()
			.QueryParameter("a", null)
			.MenuItems()
			.QueryString("a=1")
			.ContentTemplate(new DataTemplate(static () => new ContentPage()));

		// Assert
		Assert.That(content, Is.InstanceOf<DerivedShellContent>());
	}

	static Shell AddHandler(Shell shell)
	{
		var builder = MauiApp.CreateBuilder();
		builder.Services.AddSingleton<PageService>();

		var handler = new ShellHandlerStub();
		handler.SetMauiContext(new HandlersContextStub(builder.Build().Services));
		shell.Handler = handler;
		return shell;
	}

	sealed class PageService;

	sealed class PageWithService(PageService service) : ContentPage
	{
		public PageService Service { get; } = service;
	}

	sealed record QuerySource(string Value);

	sealed class QueryViewModel : IQueryAttributable
	{
		public Dictionary<string, object> Query { get; private set; } = [];

		public void ApplyQueryAttributes(IDictionary<string, object> query) => Query = new(query);
	}

	sealed class DerivedShellContent : ShellContent;
}