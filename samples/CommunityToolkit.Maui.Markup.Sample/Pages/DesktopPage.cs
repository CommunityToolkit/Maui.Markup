using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class DesktopPage : BaseContentPage<DesktopViewModel>
{
	// Menus, context menus and title bars exist only on Windows and Mac Catalyst
	static readonly bool isDesktop = OperatingSystem.IsWindows() || OperatingSystem.IsMacCatalyst();

	readonly Switch titleBarSwitch;

	public DesktopPage(DesktopViewModel desktopViewModel) : base(desktopViewModel, "Desktop")
	{
		this.ToolbarItems(
			new ToolbarItem()
				.Text("New note")
				.IconImageSource(CreateToolbarIcon("\uf067"))
				.Command(BindingContext.CreateNoteCommand),
			new ToolbarItem()
				.Text("Notes")
				// A picture file: on Windows, .NET MAUI cuts off the badge of a font icon and shows a text-only item's name twice
				.AppThemeBinding(MenuItem.IconImageSourceProperty, ImageSource.FromFile("note_black.png"), ImageSource.FromFile("note_white.png"))
				.Command(new AsyncRelayCommand(ShowNoteCount))
				.Bind(ToolbarItem.BadgeTextProperty,
					static (DesktopViewModel vm) => vm.NoteCount,
					// Windows shows a badge's number only when it can read it, so keep the digits invariant
					convert: static (int noteCount) => noteCount.ToString(CultureInfo.InvariantCulture)));

		if (isDesktop)
		{
			this.MenuBarItems(CreateFileMenu(), CreateViewMenu());
		}

		Content = new Grid()
			.RowDefinitions(
				(Row.Header, Auto),
				(Row.TitleBarSwitch, Auto),
				(Row.Status, Auto),
				(Row.Notes, Star))
			.ColumnDefinitions(
				(Column.Label, Star),
				(Column.Switch, Auto))
			.RowSpacing(8)
			.Padding(16)
			.Children(
				new Label()
					.Text(isDesktop
						? "Shows a toolbar, a menu bar, context menus and a custom title bar. Create a note from the File menu, or right-click a note to copy or delete it. Switch on the title bar to search the notes."
						: "Shows toolbar buttons with an icon and a badge. Tap the plus to create a note. On Windows and Mac, this page also has menus and a custom title bar.")
					.Row(Row.Header).Column(Column.Label).ColumnSpan(2)
					.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark),

				new Label()
					.Text("Custom title bar")
					.Row(Row.TitleBarSwitch).Column(Column.Label)
					.CenterVertical()
					.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
					.IsVisible(isDesktop),

				new Switch()
					.Row(Row.TitleBarSwitch).Column(Column.Switch)
					.SemanticDescription("Custom title bar")
					.IsVisible(isDesktop)
					.OnToggled((_, e) => ShowTitleBar(e.Value))
					.Assign(out titleBarSwitch),

				new Label()
					.Row(Row.Status).Column(Column.Label).ColumnSpan(2)
					.AppThemeBinding(Label.TextColorProperty, AppStyles.SecondaryTextColorLight, AppStyles.SecondaryTextColorDark)
					.Bind(Label.TextProperty, static (DesktopViewModel vm) => vm.StatusMessage),

				new CollectionView()
					.Row(Row.Notes).Column(Column.Label).ColumnSpan(2)
					.ItemsSource(BindingContext.ShownNotes)
					.ItemTemplate(new DataTemplate(() => CreateNoteView(BindingContext)))
					.EmptyView("No notes"));
	}

	enum Row { Header, TitleBarSwitch, Status, Notes }

	enum Column { Label, Switch }

	protected override void OnDisappearing()
	{
		base.OnDisappearing();

		// The title bar belongs to the window, so it would stay on the other pages
		titleBarSwitch.IsToggled = false;
	}

	static FontImageSource CreateToolbarIcon(string glyph) => new FontImageSource { FontFamily = "FontAwesome", Glyph = glyph, Size = 20 }
		.AppThemeBinding(FontImageSource.ColorProperty, AppStyles.BlackColor, Colors.White);

	static Grid CreateNoteView(DesktopViewModel viewModel)
	{
		var noteView = new Grid()
			.RowDefinitions(Rows.Define(Auto, Auto))
			.Padding(8)
			.BackgroundColor(Colors.Transparent)
			.Children(
				new Label()
					.Row(0).Column(0)
					.Bold()
					.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
					.Bind(Label.TextProperty, static (Note note) => note.Title),
				new Label()
					.Row(1).Column(0)
					.AppThemeBinding(Label.TextColorProperty, AppStyles.SecondaryTextColorLight, AppStyles.SecondaryTextColorDark)
					.Bind(Label.TextProperty, static (Note note) => note.Body));

		if (isDesktop)
		{
			noteView.ContextFlyout(new MenuFlyout().Items(
				new MenuFlyoutItem()
					.Text("Copy")
					.Command(viewModel.CopyNoteCommand)
					.Bind(MenuItem.CommandParameterProperty, static (Note note) => note),
				new MenuFlyoutItem()
					.Text("Delete")
					.Command(viewModel.DeleteNoteCommand)
					.Bind(MenuItem.CommandParameterProperty, static (Note note) => note)));
		}

		return noteView;
	}

	MenuBarItem CreateFileMenu() => new MenuBarItem()
		.Text("File")
		.Items(
			new MenuFlyoutItem()
				.Text("New note")
				.KeyboardAccelerator(OperatingSystem.IsWindows() ? KeyboardAcceleratorModifiers.Ctrl : KeyboardAcceleratorModifiers.Cmd, "N")
				.Command(BindingContext.CreateNoteCommand),
			new MenuFlyoutSubItem()
				.Text("Recent")
				.Items(
					new MenuFlyoutItem().Text("Groceries").Command(BindingContext.OpenNoteCommand, "Groceries"),
					new MenuFlyoutItem().Text("Weekend").Command(BindingContext.OpenNoteCommand, "Weekend")),
			new MenuFlyoutSeparator(),
			new MenuFlyoutItem()
				.Text("Delete all notes")
				.Command(BindingContext.DeleteAllNotesCommand));

	MenuBarItem CreateViewMenu() => new MenuBarItem()
		.Text("View")
		.Items(
			new MenuFlyoutSubItem()
				.Text("Theme")
				.Items(
					new MenuFlyoutItem().Text("Light").Command(BindingContext.ChangeThemeCommand, AppTheme.Light),
					new MenuFlyoutItem().Text("Dark").Command(BindingContext.ChangeThemeCommand, AppTheme.Dark),
					new MenuFlyoutItem().Text("Same as the device").Command(BindingContext.ChangeThemeCommand, AppTheme.Unspecified)));

	TitleBar CreateTitleBar()
	{
		var customTitleBar = new TitleBar()
			.Height(56)
			.Icon("dotnet_bot.png")
			.Title("Notes")
			.Content(new SearchBar { MaximumWidthRequest = 360 }
				.Placeholder("Search notes")
				.ScreenReaderName("Search notes")
				.CenterVertical()
				// The Mac paints a search bar's background in its own color
				.AppThemeBinding(SearchBar.BackgroundColorProperty, AppStyles.TitleBarBackgroundColorLight, AppStyles.TitleBarBackgroundColorDark)
				.Bind(SearchBar.TextProperty,
					static (DesktopViewModel vm) => vm.SearchText,
					static (DesktopViewModel vm, string? searchText) => vm.SearchText = searchText))
			.AppThemeBinding(TitleBar.ForegroundColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
			.AppThemeBinding(TitleBar.BackgroundColorProperty, AppStyles.TitleBarBackgroundColorLight, AppStyles.TitleBarBackgroundColorDark)
			.Bind(TitleBar.SubtitleProperty, static (DesktopViewModel vm) => vm.NoteCountDescription);

		// The window holds the title bar, so it doesn't inherit the page's view model
		customTitleBar.BindingContext = BindingContext;

		return customTitleBar;
	}

	void ShowTitleBar(bool isShown)
	{
		if (!isShown)
		{
			// The search box leaves with the title bar, so nobody could clear its filter
			BindingContext.SearchText = null;
		}

		// A title bar that was removed from its window no longer dims with it, so each one is new
		Window?.TitleBar(isShown ? CreateTitleBar() : null);
	}

	Task ShowNoteCount() => DisplayAlertAsync("Notes", BindingContext.NoteCountDescription, "OK");
}