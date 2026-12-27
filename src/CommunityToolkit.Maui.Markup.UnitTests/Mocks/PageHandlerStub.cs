using Microsoft.Maui.Handlers;

namespace CommunityToolkit.Maui.Markup.UnitTests.Mocks;

class PageHandlerStub() : ViewHandler<Page, object>(ViewMapper)
{
	protected override object CreatePlatformView() => new();
}