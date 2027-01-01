using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Sample;

partial class AppShell : Shell
{
	static readonly ReadOnlyDictionary<Type, string> pageRouteMappingDictionary = new Dictionary<Type, string>(
	[
		// Tabs get their routes from their ShellContent, not from Routing.RegisterRoute
		new(typeof(NewsPage), $"//{nameof(NewsPage)}"),
		new(typeof(SettingsPage), $"//{nameof(SettingsPage)}"),
		CreateRoutePageMapping<NewsDetailPage, NewsDetailViewModel>(),
		CreateRoutePageMapping<AnyControlPage, AnyControlViewModel>(),
		CreateRoutePageMapping<LayoutsPage, LayoutsViewModel>(),
		CreateRoutePageMapping<ButtonsPage, ButtonsViewModel>(),
		CreateRoutePageMapping<ImagesPage, ImagesViewModel>(),
		CreateRoutePageMapping<DesktopPage, DesktopViewModel>(),
		CreateRoutePageMapping<SubmitStoryPage, SubmitStoryViewModel>(),
		CreateRoutePageMapping<TogglesAndRangesPage, TogglesAndRangesViewModel>(),
		CreateRoutePageMapping<TextPage, TextViewModel>(),
		CreateRoutePageMapping<StoryFeedPage, StoryFeedViewModel>(),
		CreateRoutePageMapping<ChatPage, ChatViewModel>(),
		CreateRoutePageMapping<OnboardingPage, OnboardingViewModel>(),
		CreateRoutePageMapping<ShapesPage, ShapesViewModel>(),
		CreateRoutePageMapping<PickersPage, PickersViewModel>(),
		CreateRoutePageMapping<WebViewsPage, WebViewsViewModel>(),
		CreateRoutePageMapping<InputsPage, InputsViewModel>()
	]).AsReadOnly();

	public AppShell()
	{
		this.FlyoutBehavior(FlyoutBehavior.Disabled)
			.Items(new TabBar()
				.Items(
					new ShellContent()
						.Title("News")
						.Icon(CreateTabIcon("\uf1ea"))
						.Route(nameof(NewsPage))
						.ContentTemplate<NewsPage>(),
					new ShellContent()
						.Title("Settings")
						.Icon(CreateTabIcon("\uf013"))
						.Route(nameof(SettingsPage))
						.ContentTemplate<SettingsPage>()));
	}

	public static string GetRoute<TPage, TViewModel>() where TPage : BaseContentPage<TViewModel>
														where TViewModel : BaseViewModel
	{
		return GetRoute(typeof(TPage));
	}

	public static string GetRoute(Type type)
	{
		if (!pageRouteMappingDictionary.TryGetValue(type, out var route))
		{
			throw new KeyNotFoundException($"No map for ${type} was found on navigation mappings. Please register your ViewModel in {nameof(AppShell)}.{nameof(pageRouteMappingDictionary)}");
		}

		return route;
	}

	static FontImageSource CreateTabIcon(string glyph) => new FontImageSource().FontFamily("FontAwesome").Glyph(glyph).Size(22);

	static KeyValuePair<Type, string> CreateRoutePageMapping<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>() where TPage : BaseContentPage<TViewModel>
																					where TViewModel : BaseViewModel
	{
		var route = CreateRoute();
		Routing.RegisterRoute(route, typeof(TPage));

		return new KeyValuePair<Type, string>(typeof(TPage), route);

		static string CreateRoute()
		{
			if (typeof(TPage) == typeof(NewsDetailPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(NewsDetailPage)}";
			}

			if (typeof(TPage) == typeof(AnyControlPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(AnyControlPage)}";
			}

			if (typeof(TPage) == typeof(LayoutsPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(LayoutsPage)}";
			}

			if (typeof(TPage) == typeof(DesktopPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(DesktopPage)}";
			}

			if (typeof(TPage) == typeof(ButtonsPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(ButtonsPage)}";
			}

			if (typeof(TPage) == typeof(ImagesPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(ImagesPage)}";
			}

			if (typeof(TPage) == typeof(TogglesAndRangesPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(TogglesAndRangesPage)}";
			}

			if (typeof(TPage) == typeof(ShapesPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(ShapesPage)}";
			}

			if (typeof(TPage) == typeof(PickersPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(PickersPage)}";
			}

			if (typeof(TPage) == typeof(WebViewsPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(WebViewsPage)}";
			}

			if (typeof(TPage) == typeof(InputsPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(InputsPage)}";
			}

			if (typeof(TPage) == typeof(SubmitStoryPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(SubmitStoryPage)}";
			}

			if (typeof(TPage) == typeof(TextPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(TextPage)}";
			}

			if (typeof(TPage) == typeof(StoryFeedPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(StoryFeedPage)}";
			}

			if (typeof(TPage) == typeof(ChatPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(ChatPage)}";
			}

			if (typeof(TPage) == typeof(OnboardingPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(OnboardingPage)}";
			}

			throw new NotSupportedException($"{typeof(TPage)} Not Implemented in {nameof(pageRouteMappingDictionary)}");
		}
	}
}