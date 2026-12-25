namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

abstract class BaseContentPage<T> : ContentPage where T : BaseViewModel
{
	protected BaseContentPage(T viewModel, string pageTitle)
	{
		base.BindingContext = viewModel;

		Title = pageTitle;
	}

	protected new T BindingContext => (T)base.BindingContext;

	// For a page whose text colors follow the theme: Android keeps a page's default background when the theme changes while the app is open
	protected void UseThemedBackground() => this.BackgroundColor(light: Colors.White, dark: Colors.Black);
}