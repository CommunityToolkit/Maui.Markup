using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The methods of InputView, Entry, Editor and SearchBar. GeneratedMethodTests checks that each one sets its property.
[SetCulture("tr-TR")]
[SetUICulture("tr-TR")]
class InputMethodTests : BaseMarkupTestFixture
{
	[TearDown]
	public override void TearDown()
	{
		DefaultBindableProperties.ClearRegistrations();

		base.TearDown();
	}

	[Test]
	public void Keyboard_Email_SetsTheKeyboardOfEveryInputControl()
	{
		// Act
		Entry entry = new Entry().Keyboard(Keyboard.Email);
		Editor editor = new Editor().Keyboard(Keyboard.Email);
		SearchBar searchBar = new SearchBar().Keyboard(Keyboard.Email);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(entry.Keyboard, Is.SameAs(Keyboard.Email));
			Assert.That(editor.Keyboard, Is.SameAs(Keyboard.Email));
			Assert.That(searchBar.Keyboard, Is.SameAs(Keyboard.Email));
		}
	}

	[Test]
	public void Keyboard_CreatedKeyboardInAChain_SetsThatKeyboard()
	{
		// Arrange
		var keyboard = Keyboard.Create(KeyboardFlags.Suggestions | KeyboardFlags.CapitalizeSentence);

		// Act
		Entry entry = new Entry().Keyboard(keyboard).MaxLength(5);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(entry.Keyboard, Is.SameAs(keyboard));
			Assert.That(entry.MaxLength, Is.EqualTo(5));
		}
	}

	[Test]
	public void Keyboard_Null_GivesTheDefaultKeyboard()
	{
		// Arrange
		var entry = new Entry { Keyboard = Keyboard.Email };

		// Act
		entry.Keyboard(null);

		// Assert
		Assert.That(entry.Keyboard, Is.SameAs(Keyboard.Default));
	}

	[Test]
	public void EntryMethods_CalledInASubclass_SetItsProperties()
	{
		// Act
		var entry = new PasswordEntry();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(entry.Keyboard, Is.SameAs(Keyboard.Numeric));
			Assert.That(entry.ReturnType, Is.EqualTo(ReturnType.Go));
			Assert.That(entry.IsPassword, Is.True);
		}
	}

	[Test]
	public void SearchCommand_CalledInASubclass_SetsItsCommand()
	{
		// Arrange
		var command = new Command(() => { });

		// Act
		var searchBar = new StoreSearchBar(command);

		// Assert
		Assert.That(searchBar.SearchCommand, Is.SameAs(command));
	}

	[Test]
	public void CursorPosition_Negative_KeepsTheValueSetBefore()
	{
		// Arrange
		var entry = new Entry().Text("hello").CursorPosition(3);

		// Act
		entry.CursorPosition(-1);

		// Assert
		Assert.That(entry.CursorPosition, Is.EqualTo(3));
	}

	[Test]
	public void SelectionLength_Negative_KeepsTheValueSetBefore()
	{
		// Arrange
		var entry = new Entry().Text("hello").SelectionLength(2);

		// Act
		entry.SelectionLength(-1);

		// Assert
		Assert.That(entry.SelectionLength, Is.EqualTo(2));
	}

	[Test]
	public void MaxLength_Negative_IsStoredAsGiven()
	{
		// Act
		var entry = new Entry().MaxLength(-1);

		// Assert
		Assert.That(entry.MaxLength, Is.EqualTo(-1));
	}

	[Test]
	public void SearchCommandWithParameter_CanExecute_NeverSeesAMissingParameter()
	{
		// Arrange
		var checkedParameters = new List<object?>();
		var command = new Command<string>(static _ => { }, parameter =>
		{
			checkedParameters.Add(parameter);
			return true;
		});

		// Act
		new SearchBar().SearchCommand(command, "query");

		// Assert
		Assert.That(checkedParameters, Is.Not.Empty.And.All.EqualTo("query"));
	}

	[Test]
	public void ReturnCommandWithParameter_EntryCompleted_RunsTheCommandWithTheParameter()
	{
		// Arrange
		var executedParameters = new List<object?>();
		var entry = new Entry().ReturnCommand(new Command<object?>(executedParameters.Add), "parameter");

		// Act
		entry.SendCompleted();

		// Assert
		Assert.That(executedParameters, Is.EqualTo(new[] { "parameter" }));
	}

	[Test]
	public void ReturnCommandWithParameter_EditorCompleted_RunsTheCommandWithTheParameter()
	{
		// Arrange
		var executedParameters = new List<object?>();
		var editor = new Editor().ReturnCommand(new Command<object?>(executedParameters.Add), "parameter");

		// Act
		editor.SendCompleted();

		// Assert
		Assert.That(executedParameters, Is.EqualTo(new[] { "parameter" }));
	}

	[Test]
	public void ReturnCommand_CannotExecute_IsNotRunAndTheControlsStayEnabled()
	{
		// Arrange
		var executionCount = 0;
		var canExecuteCallCount = 0;
		var command = new Command(
			() => executionCount++,
			() =>
			{
				canExecuteCallCount++;
				return false;
			});
		var entry = new Entry().ReturnCommand(command);
		var editor = new Editor().ReturnCommand(command);

		// Act
		entry.SendCompleted();
		editor.SendCompleted();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(canExecuteCallCount, Is.EqualTo(2));
			Assert.That(executionCount, Is.Zero);
			Assert.That(entry.IsEnabled, Is.True);
			Assert.That(editor.IsEnabled, Is.True);
		}
	}

	[Test]
	public void BindCommand_EntryCompleted_RunsTheBoundCommand()
	{
		// Arrange
		var viewModel = new InputViewModel();
		var entry = new Entry { BindingContext = viewModel }
			.BindCommand(static (InputViewModel vm) => vm.Command);

		// Act
		entry.SendCompleted();

		// Assert
		Assert.That(viewModel.ExecutedParameters, Is.EqualTo(new object?[] { null }));
	}

	[Test]
	public void BindCommand_EditorCompleted_RunsTheBoundCommand()
	{
		// Arrange
		var viewModel = new InputViewModel();
		var editor = new Editor { BindingContext = viewModel }
			.BindCommand(static (InputViewModel vm) => vm.Command);

		// Act
		editor.SendCompleted();

		// Assert
		Assert.That(viewModel.ExecutedParameters, Is.EqualTo(new object?[] { null }));
	}

	[Test]
	public void BindCommandWithParameter_EntrySubclassCompleted_RunsTheCommandWithTheParameter()
	{
		// Arrange
		var viewModel = new InputViewModel();
		var entry = new PasswordEntry { BindingContext = viewModel }
			.BindCommand(static (InputViewModel vm) => vm.Command, parameterGetter: static (InputViewModel vm) => vm.Parameter);

		// Act
		entry.SendCompleted();

		// Assert
		Assert.That(viewModel.ExecutedParameters, Is.EqualTo(new[] { viewModel.Parameter }));
	}

	[Test]
	public void BindCommandWithParameter_EditorSubclassCompleted_RunsTheCommandWithTheParameter()
	{
		// Arrange
		var viewModel = new InputViewModel();
		var editor = new NotesEditor { BindingContext = viewModel }
			.BindCommand(static (InputViewModel vm) => vm.Command, parameterGetter: static (InputViewModel vm) => vm.Parameter);

		// Act
		editor.SendCompleted();

		// Assert
		Assert.That(viewModel.ExecutedParameters, Is.EqualTo(new[] { viewModel.Parameter }));
	}

	[Test]
	public void RegisterForCommand_EntryTwice_UsesTheLastPairInsteadOfTheBuiltInOne()
	{
		// Arrange
		var viewModel = new InputViewModel();
		DefaultBindableProperties.RegisterForCommand<Entry>(Entry.ReturnCommandProperty, Entry.ReturnCommandParameterProperty);

		// Act
		DefaultBindableProperties.RegisterForCommand<Entry>(Entry.ReturnCommandProperty, Entry.PlaceholderProperty);
		var entry = new Entry { BindingContext = viewModel }
			.BindCommand(static (InputViewModel vm) => vm.Command, parameterGetter: static (InputViewModel vm) => vm.Parameter);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(entry.Placeholder, Is.EqualTo(viewModel.Parameter));
			Assert.That(entry.ReturnCommandParameter, Is.Null);
		}
	}

	[Test]
	public void StringPathBindCommand_DefaultParameterPath_PassesTheViewModelSoAStringCommandDoesNotRun()
	{
		// Arrange
		var viewModel = new InputViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindCommand(nameof(InputViewModel.TextCommand));
		var editor = new Editor { BindingContext = viewModel }.BindCommand(nameof(InputViewModel.TextCommand));

		// Act
		entry.SendCompleted();
		editor.SendCompleted();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(entry.ReturnCommandParameter, Is.SameAs(viewModel));
			Assert.That(editor.ReturnCommandParameter, Is.SameAs(viewModel));
			Assert.That(viewModel.ExecutedTexts, Is.Empty);
		}
	}

	[Test]
	public void StringPathBindCommand_NullParameterPath_RunsAStringCommandWithNull()
	{
		// Arrange
		var viewModel = new InputViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindCommand(nameof(InputViewModel.TextCommand), parameterPath: null);
		var editor = new Editor { BindingContext = viewModel }.BindCommand(nameof(InputViewModel.TextCommand), parameterPath: null);

		// Act
		entry.SendCompleted();
		editor.SendCompleted();

		// Assert
		Assert.That(viewModel.ExecutedTexts, Is.EqualTo(new string?[] { null, null }));
	}

	[TestCase("i")]
	[TestCase("I")]
	[TestCase("ı")]
	[TestCase("İ")]
	public void SearchButtonPressed_ParameterBoundToTheSearchText_PassesTheTypedText(string typedText)
	{
		// Arrange
		var viewModel = new InputViewModel();
		new SearchBar { BindingContext = viewModel }
			.Assign(out SearchBar searchBar)
			.BindCommand(static (InputViewModel vm) => vm.TextCommand)
			.Bind(SearchBar.SearchCommandParameterProperty, static (SearchBar bar) => bar.Text, source: searchBar);
		searchBar.Text = typedText;

		// Act
		searchBar.OnSearchButtonPressed();

		// Assert
		Assert.That(viewModel.ExecutedTexts, Is.EqualTo(new[] { typedText }));
	}

	[Test]
	public void SearchButtonPressed_NoParameterBinding_DoesNotPassTheTypedText()
	{
		// Arrange
		var viewModel = new InputViewModel();
		var searchBar = new SearchBar { BindingContext = viewModel }
			.BindCommand(static (InputViewModel vm) => vm.TextCommand);
		searchBar.Text = "istanbul";

		// Act
		searchBar.OnSearchButtonPressed();

		// Assert
		Assert.That(viewModel.ExecutedTexts, Is.EqualTo(new string?[] { null }));
	}

	sealed class InputViewModel : KeptAliveViewModel
	{
		public InputViewModel()
		{
			Command = new Command<object?>(ExecutedParameters.Add);
			TextCommand = new Command<string?>(ExecutedTexts.Add);
		}

		public List<object?> ExecutedParameters { get; } = [];

		public List<string?> ExecutedTexts { get; } = [];

		public ICommand Command { get; }

		public ICommand TextCommand { get; }

		public string Parameter { get; } = "parameter";
	}

	class PasswordEntry : Entry
	{
		public PasswordEntry()
		{
			this.Keyboard(Keyboard.Numeric);
			this.ReturnType(ReturnType.Go);
			this.IsPassword(true);
		}
	}

	class NotesEditor : Editor;

	class StoreSearchBar : SearchBar
	{
		public StoreSearchBar(ICommand command) => this.SearchCommand(command);
	}
}