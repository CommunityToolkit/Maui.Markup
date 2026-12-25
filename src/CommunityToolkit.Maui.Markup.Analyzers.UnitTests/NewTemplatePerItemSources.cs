namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class NewTemplatePerItemSources
{
	/// <summary>A page whose constructor runs this statement. The page has items, rows and templates to use in it.</summary>
	public static string CreatePage(string statement, string members = "") =>
		$$"""
		#nullable enable
		using System;
		using System.Collections.Generic;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Sample;

		class PeoplePage : ContentPage
		{
			static readonly DataTemplate sharedTemplate = new(() => new OfflineRow());
			readonly DataTemplate storedTemplate = new(() => new OnlineRow());
			readonly Dictionary<bool, DataTemplate> templates = new();
			readonly CollectionView people = new();
			readonly VerticalStackLayout stack = new();
			DataTemplate? cachedTemplate;
			DataTemplate changingTemplate = new(() => new OnlineRow());
			Rows rows = new();
			{{members}}
			public PeoplePage(bool isCompact)
			{
				{{statement}}
			}

			DataTemplate GettableTemplate { get; } = new(() => new OnlineRow());
			DataTemplate CreatingTemplate => new(() => new OnlineRow());
			static DataTemplate CreateTemplate() => new(() => new OnlineRow());
			static OnlineRow CreateRow() => new();
		}

		class Person
		{
			public bool IsOnline { get; set; }
			public bool IsAway { get; set; }
			public string? Name { get; set; }
			public DataTemplate Template { get; } = new(() => new OnlineRow());
		}

		class Admin : Person
		{
			public string Title { get; set; } = "";
		}

		class Rows
		{
			public OnlineRow Create() => new();
		}

		class OnlineRow : Grid { }
		class OfflineRow : Grid { }
		class AwayRow : Grid { }
		class PersonPage : ContentPage { }
		class RowTemplate() : DataTemplate(typeof(OnlineRow));
		class RowSelector : DataTemplateSelector
		{
			protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => new(() => new OnlineRow());
		}

		static class TemplateExtensions
		{
			public static DataTemplate Keep(this DataTemplate template) => template;
		}
		""".ReplaceLineEndings("\n"); // Windows checkouts give the raw string CRLF, but the expected fixes use \n
}