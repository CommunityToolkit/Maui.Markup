namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class TemplateContentSources
{
	/// <summary>A page whose constructor runs this statement. The page has views, pages, cells, templates and selectors to use in it.</summary>
	public static string CreatePage(string statement) =>
		$$"""
		#nullable enable
		using System;
		using System.Collections.Generic;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Sample;

		class PeoplePage : ContentPage
		{
			readonly DataTemplate storedTemplate = new(() => new ContentPage());
			readonly CollectionView people = new();
			readonly VerticalStackLayout stack = new();
			readonly PersonTemplateSelector personTemplateSelector = new();

			public PeoplePage(bool isCompact, Func<object> createRow)
			{
				{{statement}}
			}

			static PersonRow CreateRow() => new();
			static View CreateView() => new PersonRow();
			static object CreateAnything() => new PersonRow();
			static Func<object> CreateObjectFactory() => () => new PersonRow();
			static Func<View> CreateViewFactory() => () => new PersonRow();
			static View CreateTitle(string title) => new Label { Text = title };
			static View CreateSubtitle(string title = "A") => new Label { Text = title };
			static PersonPage CreatePersonPage() => new();
			static DataTemplate CreateTemplate() => new(() => new PersonRow());
			static ControlTemplate CreateControlTemplate() => new(() => new PersonRow());
		}

		class PersonRow : Grid { }
		class PersonPage : ContentPage { }
		class PersonCell : ViewCell { }
		class PersonTemplate() : DataTemplate(typeof(PersonPage));

		static class TemplateExtensions
		{
			public static DataTemplate ToViewTemplate(this DataTemplate cellTemplate) => new(() => ((ViewCell)cellTemplate.CreateContent()).View);
		}

		class PersonTemplateSelector : DataTemplateSelector
		{
			protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => new(() => new PersonRow());
		}

		class Animal { }
		class Cat : Animal { }

		class RowsView<TRow, TView> : ContentView where TRow : BindableObject, new() where TView : View, new()
		{
			public RowsView() => Content = new CollectionView().ItemTemplate(() => new TRow()).Header("People").HeaderTemplate(() => new TView()).FooterTemplate(new DataTemplate(typeof(TRow))).EmptyViewTemplate(new DataTemplate<TRow>());
		}
		""";
}