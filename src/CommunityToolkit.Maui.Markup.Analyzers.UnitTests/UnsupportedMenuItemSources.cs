namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class UnsupportedMenuItemSources
{
	public static string CreatePage(string statements, string members = "", string usings = "using Microsoft.Maui.Controls;") => $$"""
		#nullable enable
		using System;
		using System.Collections.Generic;
		using System.Linq;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		{{usings}}

		class MenuPage : ContentPage
		{
			readonly MenuItem itemField = new MenuItem();
			MenuItem ItemProperty => itemField;

			void Build(MenuBarItem menu, bool flag, int number, MenuItem itemParameter, IMenuElement? missing, List<string> files)
			{
				{{statements}}
			}
			{{members}}
		}
		""";
}