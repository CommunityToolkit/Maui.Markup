namespace CommunityToolkit.Maui.Markup.Sample;

partial class App : Application
{
	readonly AppShell appShell;

	public App(AppShell shell)
	{
		Resources = new AppStyles();
		appShell = shell;
	}

	protected override Window CreateWindow(IActivationState? activationState) => new Window(appShell)
		.Title("C# Markup Sample")
		.MinSize(600, 500)
		.OnCreated(static (window, _) => window.Size(1100, 720).CenterOnScreen());
}