namespace CommunityToolkit.Maui.Markup.Sample;

partial class App : Application
{
	readonly IServiceProvider services;

	public App(IServiceProvider services)
	{
		Resources = new AppStyles();
		this.services = services;
	}

	// A shell kept in a field would stay alive, and keep reacting, after the Pages sample replaces it in the window
	protected override Window CreateWindow(IActivationState? activationState) => new Window(services.GetRequiredService<AppShell>())
		.Title("C# Markup Sample")
		.MinSize(600, 500)
		.OnCreated(static (window, _) => window.Size(1100, 720).CenterOnScreen());
}