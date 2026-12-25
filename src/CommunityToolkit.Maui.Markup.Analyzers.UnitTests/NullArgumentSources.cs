namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class NullArgumentSources
{
	public static string CreateSource(string members, string nullable = "disable")
		=> $$"""
			#nullable {{nullable}}
			using System;
			using System.Linq;
			using System.Threading.Tasks;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			using Microsoft.Maui.Graphics;

			class App
			{
				const string NoKey = null;
				static readonly DataTemplate NoTemplate = null;
				static DataTemplate FindTemplate() => null;

				{{members.ReplaceLineEndings("\n\t")}}
			}
			""";

	public static string CreateStatementSource(string statement, string nullable = "disable")
		=> CreateSource(
			$$"""
			void Build(TabbedPage page, FlyoutPage flyoutPage, Label label, Entry entry, Image image, Page inbox, DataTemplate template, Span span, Behavior behavior, Effect effect, TriggerBase trigger, Style mauiStyle, Style<Label> labelStyle, object item, bool flag, int kind)
			{
				{{statement}}
			}
			""", nullable);
}