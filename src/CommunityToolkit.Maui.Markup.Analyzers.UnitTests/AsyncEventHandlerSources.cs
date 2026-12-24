namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class AsyncEventHandlerSources
{
	public static string CreatePage(string call, string members = "") => $$"""
		#nullable enable
		using System;
		using System.Threading.Tasks;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Dispatching;

		class BrowserPage : ContentPage
		{
			readonly WebView webView = new();

			void Build(Button button, HybridWebView hybridWebView, Window window, Application application, Shell shell, WebView? optionalView)
			{
				{{call}}
			}

			Task SaveAsync() => Task.CompletedTask;
			ValueTask SaveValueAsync() => default;
			Task<bool> ConfirmAsync(string url) => Task.FromResult(true);
			void Cancel(WebNavigatingEventArgs e) => e.Cancel = true;
			async void HandleNavigating(object? sender, WebNavigatingEventArgs e) { e.Cancel = true; await SaveAsync(); }
			async void RefreshLater() => await SaveAsync();
			{{members}}
		}
		""";
}