namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class InputsPage : BaseContentPage<InputsViewModel>
{
	public InputsPage(InputsViewModel inputsViewModel) : base(inputsViewModel, "Inputs")
	{
		Content = new ScrollView()
			.Content(new VerticalStackLayout()
				.Spacing(8)
				.Padding(16)
				.Children(
					CreateHeading("Sign in"),

					CreateLabel("Email"),

					new Entry()
						.Placeholder("name@example.com")
						.Keyboard(Keyboard.Email)
						.IsSpellCheckEnabled(false)
						.ReturnType(ReturnType.Next)
						.ScreenReaderName("Email")
						.Bind(Entry.TextProperty, static (InputsViewModel vm) => vm.Email, static (vm, email) => vm.Email = email),

					CreateLabel("Password"),

					new Entry()
						.Placeholder("Press Go to sign in")
						.IsPassword(true)
						.MaxLength(64)
						.ReturnType(ReturnType.Go)
						.ClearButtonVisibility(ClearButtonVisibility.WhileEditing)
						.ScreenReaderName("Password")
						.Bind(Entry.TextProperty, static (InputsViewModel vm) => vm.Password, static (vm, password) => vm.Password = password)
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
						.AutoSize(EditorAutoSizeOption.TextChanges)
						.ScreenReaderName("Message")
						.Bind(Editor.TextProperty, static (InputsViewModel vm) => vm.Message, static (vm, message) => vm.Message = message)
						.BindCommand(static (InputsViewModel vm) => vm.SaveDraftCommand, mode: BindingMode.OneTime),

					CreateLabel()
						.Bind(Label.TextProperty, static (InputsViewModel vm) => vm.DraftStatus)));
	}

	static Label CreateHeading(string text) => CreateLabel()
		.Text(text)
		.Font(size: 20, bold: true);

	static Label CreateLabel(string text) => CreateLabel()
		.Text(text);

	static Label CreateLabel() => new Label()
		.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark);
}
