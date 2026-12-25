namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Application"/>.</summary>
public static partial class ApplicationExtensions
{
	/// <summary>Sets <see cref="Application.UserAppTheme"/>: the theme that the app uses instead of the device's.</summary>
	/// <remarks>In the constructor of your <see cref="Application"/> subclass, call it as <c>this.UserAppTheme(AppTheme.Dark)</c>.</remarks>
	/// <typeparam name="TApplication">The type of the <paramref name="application"/>.</typeparam>
	/// <param name="application">The <see cref="Application"/> to change.</param>
	/// <param name="userAppTheme">The value for <see cref="Application.UserAppTheme"/>. <see cref="AppTheme.Unspecified"/>, the default, follows the device.</param>
	/// <returns>The same <paramref name="application"/>, so calls chain.</returns>
	public static TApplication UserAppTheme<TApplication>(this TApplication application, AppTheme userAppTheme)
		where TApplication : Application
	{
		application.UserAppTheme = userAppTheme;
		return application;
	}
}