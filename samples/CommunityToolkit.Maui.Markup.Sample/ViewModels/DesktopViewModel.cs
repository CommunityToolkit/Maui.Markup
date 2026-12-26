namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class DesktopViewModel : BaseViewModel
{
	readonly IClipboard clipboard;
	readonly List<Note> notes =
	[
		new("Groceries", "Coffee, oat milk, apples"),
		new("Conference talk", "C# Markup on the desktop"),
		new("Weekend", "Hike, then fix the bike")
	];

	int newNoteCount;

	public DesktopViewModel(IClipboard clipboard)
	{
		this.clipboard = clipboard;
		ShownNotes = [.. notes];
	}

	public ObservableCollection<Note> ShownNotes { get; }

	public int NoteCount => notes.Count;

	public string NoteCountDescription => NoteCount is 1 ? "1 note" : $"{NoteCount} notes";

	[ObservableProperty]
	public partial string? SearchText { get; set; }

	[ObservableProperty]
	public partial string StatusMessage { get; set; } = "Ready";

	[RelayCommand]
	void CreateNote()
	{
		newNoteCount++;
		var note = new Note($"New note {newNoteCount}", "Nothing written yet");

		SearchText = null;
		notes.Insert(0, note);
		ShownNotes.Insert(0, note);
		NotifyNoteCountChanged();
		StatusMessage = $"Created '{note.Title}'";
	}

	[RelayCommand]
	void OpenNote(string title) => StatusMessage = notes.Exists(note => note.Title == title)
		? $"Opened '{title}'"
		: $"'{title}' was deleted";

	[RelayCommand]
	async Task CopyNote(Note note)
	{
		await clipboard.SetTextAsync($"{note.Title}{Environment.NewLine}{note.Body}");
		StatusMessage = $"Copied '{note.Title}'";
	}

	[RelayCommand]
	void DeleteNote(Note note)
	{
		notes.Remove(note);
		ShownNotes.Remove(note);
		NotifyNoteCountChanged();
		StatusMessage = $"Deleted '{note.Title}'";
	}

	[RelayCommand]
	void DeleteAllNotes()
	{
		notes.Clear();
		ShownNotes.Clear();
		NotifyNoteCountChanged();
		StatusMessage = "Deleted all notes";
	}

	[RelayCommand]
	void ChangeTheme(AppTheme theme)
	{
		Application.Current?.UserAppTheme(theme);
		StatusMessage = theme is AppTheme.Unspecified ? "Theme: same as the device" : $"Theme: {theme}";
	}

	partial void OnSearchTextChanged(string? value)
	{
		ShownNotes.Clear();

		foreach (var note in notes.Where(note => note.Title.Contains(value ?? string.Empty, StringComparison.CurrentCultureIgnoreCase)))
		{
			ShownNotes.Add(note);
		}
	}

	void NotifyNoteCountChanged()
	{
		OnPropertyChanged(nameof(NoteCount));
		OnPropertyChanged(nameof(NoteCountDescription));
	}
}