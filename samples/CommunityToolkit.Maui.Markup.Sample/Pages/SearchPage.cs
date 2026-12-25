using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class SearchPage : PagesSampleContentPage
{
	enum Row { Hint, Note, Results }

	public SearchPage(SearchViewModel searchViewModel) : base("Search")
	{
		this.BindingContext(searchViewModel)
			.NavigationPageTitleView(new SearchBar()
				.Placeholder("Search messages")
				.AppThemeColorBinding(SearchBar.PlaceholderColorProperty, Color.FromArgb("4A2000"), Colors.White)
				.AppThemeColorBinding(SearchBar.TextColorProperty, Colors.Black, Colors.White)
				.AppThemeColorBinding(SearchBar.BackgroundColorProperty, Colors.White, Color.FromArgb("1B1B1B"))
				.ScreenReaderName("Search messages")
				.Bind(SearchBar.TextProperty, static (SearchViewModel vm) => vm.Query, static (vm, query) => vm.Query = query))
			.HideSoftInputOnTapped(true)
			.Content(new Grid()
				.RowDefinitions(
					(Row.Hint, Auto),
					(Row.Note, Auto),
					(Row.Results, Star))
				.RowSpacing(12)
				.Padding(16)
				.Children(
					new Label()
						.Row(Row.Hint).Column(0)
						.Text("Tap outside a text field to hide the keyboard"),

					new Entry()
						.Row(Row.Note).Column(0)
						.Placeholder("Write a note")
						.ScreenReaderName("Note"),

					new CollectionView()
						.Row(Row.Results).Column(0)
						.ItemTemplate(new DataTemplate(static () => new Label()
							.Padding(0, 8)
							.Bind(Label.TextProperty, static (string message) => message)))
						.Bind(CollectionView.ItemsSourceProperty, static (SearchViewModel vm) => vm.Results)));
	}
}