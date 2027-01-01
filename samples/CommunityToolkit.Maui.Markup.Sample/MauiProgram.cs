using Microsoft.Extensions.Http.Resilience;
using Polly;
using Refit;
namespace CommunityToolkit.Maui.Markup.Sample;

public class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder()
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.UseMauiCommunityToolkitMarkup()
			.ConfigureFonts(fonts => fonts.AddFont("FontAwesome.otf", "FontAwesome"))
			.ConfigureMauiHandlers(handlers =>
			{
#if IOS || MACCATALYST
				handlers.AddHandler<CollectionView, Microsoft.Maui.Controls.Handlers.Items2.CollectionViewHandler2>();
				handlers.AddHandler<CarouselView, Microsoft.Maui.Controls.Handlers.Items2.CarouselViewHandler2>();
#endif
#if WINDOWS
				// Works around dotnet/maui#42447: a tab from an ItemsSource is blank after a click on it.
				// Not for an app that replaces its ItemsSource: the old page would stay on the screen.
				Microsoft.Maui.Handlers.TabbedViewHandler.Mapper.ModifyMapping(nameof(TabbedPage.SelectedItem), static (_, _, _) => { });
#endif
			});

		// App Shell
		builder.Services.AddTransient<AppShell>();

		// Services
		builder.Services.AddSingleton<App>();
		builder.Services.AddSingleton(Browser.Default);
		builder.Services.AddSingleton(Clipboard.Default);
		builder.Services.AddSingleton<SettingsService>();
		builder.Services.AddSingleton(Preferences.Default);
		builder.Services.AddSingleton<HackerNewsAPIService>();
		builder.Services.AddRefitGeneratedClient<IHackerNewsApi>(RefitSettings.ForJsonContext(HackerNewsJsonContext.Default))
			.ConfigureHttpClient(client => client.BaseAddress = new Uri("https://hacker-news.firebaseio.com/v0"))
			.AddStandardResilienceHandler(options => options.Retry = new MobileHttpRetryStrategyOptions());

		// Pages + View Models
		builder.Services.AddTransient<NewsPage, NewsViewModel>();
		builder.Services.AddTransient<SettingsPage, SettingsViewModel>();
		builder.Services.AddTransient<NewsDetailPage, NewsDetailViewModel>();
		builder.Services.AddTransient<AnyControlPage, AnyControlViewModel>();
		builder.Services.AddTransient<LayoutsPage, LayoutsViewModel>();
		builder.Services.AddTransient<DesktopPage, DesktopViewModel>();
		builder.Services.AddTransient<ButtonsPage, ButtonsViewModel>();
		builder.Services.AddTransient<ImagesPage, ImagesViewModel>();
		builder.Services.AddTransient<TogglesAndRangesPage, TogglesAndRangesViewModel>();
		builder.Services.AddTransient<ShapesPage, ShapesViewModel>();
		builder.Services.AddTransient<PickersPage, PickersViewModel>();
		builder.Services.AddTransient<InputsPage, InputsViewModel>();
		builder.Services.AddTransient<SubmitStoryPage, SubmitStoryViewModel>();
		builder.Services.AddTransient<StoryFeedPage, StoryFeedViewModel>();
		builder.Services.AddTransient<ChatPage, ChatViewModel>();
		builder.Services.AddTransient<OnboardingPage, OnboardingViewModel>();
		builder.Services.AddTransient<TextPage, TextViewModel>();
		builder.Services.AddTransient<WebViewsPage, WebViewsViewModel>();
		builder.Services.AddTransient<PagesSampleFlyoutPage>();

		// C# Hot Reload Handler
		builder.Services.AddSingleton<ICommunityToolkitHotReloadHandler, HotReloadHandler>();

		return builder.Build();
	}

	sealed class MobileHttpRetryStrategyOptions : HttpRetryStrategyOptions
	{
		public MobileHttpRetryStrategyOptions()
		{
			BackoffType = DelayBackoffType.Exponential;
			MaxRetryAttempts = 3;
			UseJitter = true;
			Delay = TimeSpan.FromSeconds(2);
		}
	}
}