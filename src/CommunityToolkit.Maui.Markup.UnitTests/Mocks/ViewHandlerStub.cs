using Microsoft.Maui.Handlers;
namespace CommunityToolkit.Maui.Markup.UnitTests.Mocks;

sealed class ViewHandlerStub<TView>() : ViewHandler<TView, object>(new PropertyMapper<TView, IViewHandler>(ElementMapper))
	where TView : class, IView
{
	protected override object CreatePlatformView() => new();
}