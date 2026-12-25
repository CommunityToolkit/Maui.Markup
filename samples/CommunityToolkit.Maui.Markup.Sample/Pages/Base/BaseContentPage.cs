namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

abstract class BaseContentPage<T> : ContentPage where T : BaseViewModel
{
	protected BaseContentPage(T viewModel, string pageTitle)
	{
		base.BindingContext = viewModel;

		Title = pageTitle;

		// Without it, Android keeps the old background when the theme changes while the app is open
		this.BackgroundColor(light: Colors.White, dark: Colors.Black);
	}

	protected new T BindingContext => (T)base.BindingContext;
}