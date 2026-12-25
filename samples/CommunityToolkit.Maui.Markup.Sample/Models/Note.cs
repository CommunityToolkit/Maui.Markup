namespace CommunityToolkit.Maui.Markup.Sample.Models;

sealed record Note(string Title, string Body)
{
	// Windows gives a list row its item's text as the name that a screen reader reads
	public override string ToString() => Title;
}