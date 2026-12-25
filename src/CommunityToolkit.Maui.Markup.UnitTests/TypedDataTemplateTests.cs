using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TypedDataTemplateTests : BaseMarkupTestFixture
{
	[Test]
	public void DataTemplateOfT_CreateContent_CreatesANewObjectEachTime()
	{
		// Arrange
		var template = new DataTemplate<Label>();

		// Act
		var first = template.CreateContent();
		var second = template.CreateContent();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(first, Is.TypeOf<Label>());
			Assert.That(first, Is.Not.SameAs(second));
		}
	}

	[Test]
	public void DataTemplateOfT_NoParameterlessConstructorOutsideShell_ThrowsMissingMethodException()
	{
		// Arrange
		var template = new DataTemplate<PageWithService>();

		// Act & Assert
		Assert.That(template.CreateContent, Throws.TypeOf<MissingMethodException>());
	}

	[TestCase(true)]
	[TestCase(false)]
	public void DataTemplateOfT_InShell_GetsConstructorArgumentsFromTheServices(bool isPageRegistered)
	{
		// Arrange
		var builder = MauiApp.CreateBuilder();
		builder.Services.AddSingleton<Service>();
		if (isPageRegistered)
		{
			builder.Services.AddTransient<PageWithService>();
		}

		var serviceProvider = builder.Build().Services;
		var typedContent = CreateShellContent(serviceProvider, new DataTemplate<PageWithService>());
		var lambdaContent = CreateShellContent(serviceProvider, new DataTemplate(() => new PageWithService(new Service())));

		// Act
		var typedPage = (PageWithService)((IShellContentController)typedContent).GetOrCreateContent();
		var lambdaPage = (PageWithService)((IShellContentController)lambdaContent).GetOrCreateContent();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(typedPage.Service, Is.SameAs(serviceProvider.GetRequiredService<Service>()));
			Assert.That(lambdaPage.Service, Is.Not.SameAs(serviceProvider.GetRequiredService<Service>()));
		}

		static ShellContent CreateShellContent(IServiceProvider serviceProvider, DataTemplate template)
		{
			var content = new ShellContent { ContentTemplate = template };
			var shell = new Shell { Items = { content } };
			var handler = new ShellHandlerStub();
			handler.SetMauiContext(new HandlersContextStub(serviceProvider));
			shell.Handler = handler;
			return content;
		}
	}

	class Service;

	class PageWithService(Service service) : ContentPage
	{
		public Service Service { get; } = service;
	}

	class ShellHandlerStub() : Microsoft.Maui.Handlers.ViewHandler<Shell, object>(ViewMapper)
	{
		protected override object CreatePlatformView() => new();
	}
}