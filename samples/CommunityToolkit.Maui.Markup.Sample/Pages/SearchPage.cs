using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class SearchPage : PagesSampleContentPage
{
	public SearchPage(SearchViewModel searchViewModel) : base("Search")
	{
		this.BindingContext(searchViewModel)
			.NavigationPageTitleView(new SearchBar()
				.Placeholder("Search messages")
				.PlaceholderColor(light: Color.FromArgb("4A2000"), dark: Colors.White)
				.TextColor(light: Colors.Black, dark: Colors.White)
				.BackgroundColor(light: Colors.White, dark: Color.FromArgb("1B1B1B"))
				.ScreenReaderName("Search messages")
				.Bind(SearchBar.TextProperty, static (SearchViewModel vm) => vm.Query, static (vm, query) => vm.Query = query))
			.HideSoftInputOnTapped(true)
			.Content(new Grid()
				.RowDefinitions(
					(Row.Header, Auto),
					(Row.Note, Auto),
					(Row.Results, Star))
				.RowSpacing(12)
				.Padding(16)
				.Children(
					new Label()
						.Row(Row.Header).Column(0)
						.Text("The search field in the navigation bar filters the messages below. On iOS and Android, tap outside a text field to hide the keyboard."),

					new Entry()
						.Row(Row.Note).Column(0)
						.Placeholder("Write a note")
						.ScreenReaderName("Note"),

					new CollectionView()
						.Row(Row.Results).Column(0)
						.ItemTemplate(static () => new Label()
							.Padding(0, 8)
							.Bind(Label.TextProperty, static (string message) => message))
						.Bind(CollectionView.ItemsSourceProperty, static (SearchViewModel vm) => vm.Results)));
	}

	enum Row { Header, Note, Results }
}