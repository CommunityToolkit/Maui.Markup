namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The platforms that .NET MAUI runs on.</summary>
[Flags]
enum MauiPlatforms
{
	None = 0,
	Android = 1,
	iOS = 2,
	MacCatalyst = 4,
	Windows = 8,
	All = Android | iOS | MacCatalyst | Windows
}