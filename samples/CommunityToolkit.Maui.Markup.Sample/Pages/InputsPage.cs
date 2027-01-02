namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class InputsPage : BaseContentPage<InputsViewModel>
{
	public InputsPage(InputsViewModel inputsViewModel) : base(inputsViewModel, "Inputs")
	{
		Content = new ScrollView()
			.Content(new VerticalStackLayout()
				.Spacing(8)
				.Padding(16)
				.Children(
					CreateLabel("This page shows the methods of Entry, Editor and SearchBar. Press the return key to sign in or to search. Leave the message box to save the draft."),

					CreateHeading("Sign in"),

					CreateLabel("Email"),

					new Entry()
						.Placeholder("name@example.com")
						.Keyboard(Keyboard.Email)
						.IsSpellCheckEnabled(false)
						.IsTextPredictionEnabled(false)
						.ReturnType(ReturnType.Next)
						.ScreenReaderName("Email")
						.BindTwoWay(Entry.TextProperty, static (InputsViewModel vm) => vm.Email),

					CreateLabel("Password"),

					new Entry()
						.Placeholder("Press the return key to sign in")
						.IsPassword(true)
						.ReturnType(ReturnType.Go)
						.ClearButtonVisibility(ClearButtonVisibility.WhileEditing)
						.ScreenReaderName("Password")
						.BindTwoWay(Entry.TextProperty, static (InputsViewModel vm) => vm.Password)
						.BindCommand(static (InputsViewModel vm) => vm.SignInCommand, mode: BindingMode.OneTime),

					CreateLabel()
						.Bind(Label.TextProperty, static (InputsViewModel vm) => vm.SignInResult),

					CreateHeading("Search"),

					new SearchBar()
						.Placeholder("Search topics")
						.SearchIconColor(Colors.DarkOrange)
						.CancelButtonColor(Colors.DarkOrange)
						.ScreenReaderName("Search topics")
						.Assign(out SearchBar searchBar)
						.BindCommand(static (InputsViewModel vm) => vm.SearchTopicsCommand, mode: BindingMode.OneTime)
						.Bind(SearchBar.SearchCommandParameterProperty, static (SearchBar bar) => bar.Text, source: searchBar),

					CreateLabel()
						.Bind(Label.TextProperty, static (InputsViewModel vm) => vm.SearchResults),

					CreateHeading("Message"),

					new Editor()
						.Placeholder("Write a message")
						.Keyboard(Keyboard.Chat)
						.MaxLength(500)
						.AutoSize(EditorAutoSizeOption.TextChanges)
						.ScreenReaderName("Message")
						.BindTwoWay(Editor.TextProperty, static (InputsViewModel vm) => vm.Message)
						.BindCommand(static (InputsViewModel vm) => vm.SaveDraftCommand, mode: BindingMode.OneTime),

					CreateLabel()
						.Bind(Label.TextProperty, static (InputsViewModel vm) => vm.DraftStatus)));
	}

	static Label CreateHeading(string text) => CreateLabel()
		.Text(text)
		.Font(size: 20, bold: true)
		.SemanticHeadingLevel(SemanticHeadingLevel.Level2);

	static Label CreateLabel(string text) => CreateLabel()
		.Text(text);

	static Label CreateLabel() => new Label()
		.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark);
}