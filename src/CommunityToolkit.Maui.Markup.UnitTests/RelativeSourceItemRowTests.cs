using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Rows that take a list from the page and a value from the item. With the page's view model as source, .NET MAUI sets the list before the value, so those cases show the expected result.
[TestFixture]
class RelativeSourceItemRowTests : BaseMarkupTestFixture
{
	[Test]
	public void EmptyPageListLoadsLater_KeepsTheItemsChoiceAndShowsIt([Values] bool isRelative, [Values] bool isBoundWithASetter, [Values] bool isFilledInPlace)
	{
		// Arrange
		var page = new SurveyViewModel();
		var answers = new[] { new Answer { Choice = "b" }, new Answer { Choice = "c" } };
		var rows = CreateRows(page, () => BindChoice(CreatePicker(page, isRelative), isBoundWithASetter));

		// Act
		rows.ItemsSource(answers);
		var choicesBeforeLoading = answers.Select(static answer => answer.Choice).ToArray();
		LoadChoices(page, isFilledInPlace);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(choicesBeforeLoading, Is.EqualTo(new[] { "b", "c" }));
			Assert.That(answers.Select(static answer => answer.Choice), Is.EqualTo(new[] { "b", "c" }));
			Assert.That(GetShownChoices(rows), Is.EqualTo(new[] { ("b", 1), ("c", 2) }));
		}
	}

	[Test]
	public void PageListWithoutTheItemsChoice_KeepsAndShowsTheItemsChoice([Values] bool isRelative, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["x", "y"] };
		var answers = new[] { new Answer { Choice = "b" }, new Answer { Choice = "x" } };
		var rows = CreateRows(page, () => BindChoice(CreatePicker(page, isRelative), isBoundWithASetter));

		// Act
		rows.ItemsSource(answers);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(answers.Select(static answer => answer.Choice), Is.EqualTo(new[] { "b", "x" }));
			Assert.That(GetShownChoices(rows), Is.EqualTo(new[] { ("b", -1), ("x", 0) }));
		}
	}

	[Test]
	public void EmptyPageListLoadsLater_KeepsTheItemsIndexAndShowsIt([Values] bool isRelative, [Values] bool isBoundWithASetter, [Values] bool isFilledInPlace)
	{
		// Arrange
		var page = new SurveyViewModel();
		var answers = new[] { new Answer { Index = 1 }, new Answer { Index = 2 } };
		var rows = CreateRows(page, () => isBoundWithASetter
			? CreatePicker(page, isRelative).Bind(Picker.SelectedIndexProperty, static (Answer answer) => answer.Index, static (answer, index) => answer.Index = index)
			: CreatePicker(page, isRelative).BindTwoWay(Picker.SelectedIndexProperty, static (Answer answer) => answer.Index));

		// Act
		rows.ItemsSource(answers);
		LoadChoices(page, isFilledInPlace);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(answers.Select(static answer => answer.Index), Is.EqualTo(new[] { 1, 2 }));
			Assert.That(GetShownChoices(rows), Is.EqualTo(new[] { ("b", 1), ("c", 2) }));
		}
	}

	[Test]
	public void FirstEditAfterTheRowIsAdded_IsWritten([Values] bool isRelative, [Values] bool isBoundWithASetter, [Values("b", "y")] string choice, [Values("x", null)] string? editedChoice)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["x", "y"] };
		var answer = new Answer { Choice = choice };
		var rows = CreateRows(page, () => BindChoice(CreatePicker(page, isRelative), isBoundWithASetter));
		rows.ItemsSource(new[] { answer });
		var choiceBeforeTheEdit = answer.Choice;

		// Act
		((Picker)rows.Children[0]).SelectedItem = editedChoice;

		// Assert
		Assert.That((choiceBeforeTheEdit, answer.Choice), Is.EqualTo((choice, editedChoice)));
	}

	[Test]
	public void LoadedPageListLosesTheItemsChoice_ClearsItAsDotNetMauiDoes([Values] bool isRelative, [Values] bool isBoundWithASetter, [Values] bool isRemovedInPlace)
	{
		// Arrange
		var page = new SurveyViewModel();
		var answer = new Answer { Choice = "b" };
		var rows = CreateRows(page, () => BindChoice(CreatePicker(page, isRelative), isBoundWithASetter));
		rows.ItemsSource(new[] { answer });
		LoadChoices(page, isFilledInPlace: false);
		var choiceAfterLoading = answer.Choice;

		// Act
		if (isRemovedInPlace)
		{
			page.Choices.Remove("b");
		}
		else
		{
			page.Choices = [];
		}

		// Assert
		Assert.That((choiceAfterLoading, answer.Choice), Is.EqualTo(("b", (string?)null)));
	}

	[Test]
	public void AnotherPageValueArrivesBeforeTheList_KeepsTheItemsChoiceAndShowsIt([Values] bool isRelative, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Question = "Which one?" };
		var answer = new Answer { Choice = "b" };
		BindingSource<SurveyViewModel>? source = isRelative ? Relative.AncestorBindingContext<SurveyViewModel>() : page;
		var picker = BindChoice(
			new Picker()
				.Bind(Picker.TitleProperty, static (SurveyViewModel survey) => survey.Question, source: source)
				.Bind(Picker.ItemsSourceProperty, static (SurveyViewModel survey) => survey.Choices, source: source),
			isBoundWithASetter);
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Add(picker);
		var choiceBeforeLoading = answer.Choice;
		LoadChoices(page, isFilledInPlace: true);

		// Assert
		Assert.That((choiceBeforeLoading, answer.Choice, picker.SelectedItem, picker.SelectedIndex), Is.EqualTo(("b", "b", "b", 1)));
	}

	[Test]
	public void ListOfTheSectionArrivesBeforeTheTitleOfThePage_KeepsTheItemsChoiceAndWritesTheNextOne([Values] bool isBoundWithASetter, [Values("x", null)] string? nextChoice)
	{
		// Arrange
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(
			new Picker()
				.Bind(Picker.ItemsSourceProperty, static (SurveyViewModel survey) => survey.Choices, source: Relative.AncestorBindingContext<SurveyViewModel>())
				.Bind(Picker.TitleProperty, static (RelativeSourceTests.NewsViewModel news) => news.Filter, source: Relative.AncestorBindingContext<RelativeSourceTests.NewsViewModel>()),
			isBoundWithASetter);
		picker.BindingContext = answer;
		var section = new VerticalStackLayout { BindingContext = new SurveyViewModel { Choices = ["x", "y"] } };
		section.Add(picker);

		// Act
		_ = new SurveyPage { BindingContext = new RelativeSourceTests.NewsViewModel { Filter = "Which one?" }, Content = section };
		var choiceOnThePage = (answer.Choice, picker.SelectedItem);
		picker.SelectedItem = nextChoice;

		// Assert
		Assert.That((choiceOnThePage, answer.Choice, picker.SelectedItem), Is.EqualTo((("b", "b"), nextChoice, nextChoice)));
	}

	[Test]
	public void AppSelectsADefaultWhenTheListArrives_IsWritten([Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["x", "y"] };
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter);
		picker.BindingContext = answer;
		picker.PropertyChanged += SelectTheFirstChoice;

		// Act
		_ = new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { picker } };

		// Assert
		Assert.That((answer.Choice, picker.SelectedItem), Is.EqualTo(("x", "x")));

		static void SelectTheFirstChoice(object? sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName == Picker.ItemsSourceProperty.PropertyName && sender is Picker { ItemsSource: { Count: > 0 } choices } picker)
			{
				picker.SelectedItem = choices[0];
			}
		}
	}

	// The list is null until the view model has loaded it
	[Test]
	public void FirstPageListArrivesWithoutTheItemsChoice_KeepsTheItemsChoice([Values] bool isBoundWithASetter, [Values] bool isViewModelLate)
	{
		// Arrange
		var survey = new SurveyViewModel { Choices = null! };
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(CreatePicker(survey, isRelative: true), isBoundWithASetter);
		picker.BindingContext = answer;
		var page = new SurveyPage { BindingContext = isViewModelLate ? null : survey, Content = new VerticalStackLayout { picker } };

		// Act
		survey.Choices = ["x", "y"];
		page.BindingContext = survey;
		var shownChoice = picker.SelectedItem;
		survey.Choices.Add("b");

		// Assert
		Assert.That((answer.Choice, shownChoice, picker.SelectedIndex), Is.EqualTo(("b", "b", 2)));
	}

	[Test]
	public void PageListReplacedWhileTheRowIsOffThePage_ShowsTheItemsChoiceAgain([Values] bool isRelative, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["a", "b", "c"] };
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(CreatePicker(page, isRelative), isBoundWithASetter);
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout { picker };
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Remove(picker);
		page.Choices = ["a", "b", "c", "d"];
		rows.Add(picker);

		// Assert
		Assert.That((answer.Choice, picker.SelectedItem, picker.SelectedIndex), Is.EqualTo(("b", "b", 1)));
	}

	// Its ConvertBack gives null while nothing is selected, which the item's int can't take
	[Test]
	public void ConverterThatCannotConvertNullBack_RowLeavesAndReturns_ShowsTheItemsChoiceAgain([Values] bool isRelative)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["a", "b", "c"] };
		var answer = new Answer { Index = 1 };
		var picker = CreatePicker(page, isRelative)
			.Bind<Picker, Answer, int, string>(Picker.SelectedItemProperty, static answer => answer.Index, static (answer, index) => answer.Index = index, converter: new LetterConverter());
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout { picker };
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Remove(picker);
		rows.Add(picker);

		// Assert
		Assert.That((answer.Index, picker.SelectedItem), Is.EqualTo((1, "b")));
	}

	[Test]
	public void PageListEmptiedWhileTheRowIsOffThePage_KeepsTheItemsChoiceAndShowsItOnceTheListHasIt([Values] bool isBoundWithASetter, [Values] bool isFilledInPlace)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["a", "b", "c"] };
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter);
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout { picker };
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Remove(picker);
		page.Choices = [];
		rows.Add(picker);
		var choiceBeforeLoading = answer.Choice;
		LoadChoices(page, isFilledInPlace);

		// Assert
		Assert.That((choiceBeforeLoading, answer.Choice, picker.SelectedItem, picker.SelectedIndex), Is.EqualTo(("b", "b", "b", 1)));
	}

	[Test]
	public void EmptyPageList_RowRecycledForAnotherItem_KeepsBothChoicesAndShowsTheNewOne([Values] bool isRelative, [Values] bool isBoundWithASetter, [Values("b", null)] string? firstChoice)
	{
		// Arrange
		var page = new SurveyViewModel();
		var (first, second) = (new Answer { Choice = firstChoice }, new Answer { Choice = "c" });
		var picker = BindChoice(CreatePicker(page, isRelative), isBoundWithASetter);
		picker.BindingContext = first;
		var rows = new VerticalStackLayout { picker };
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Remove(picker);
		picker.BindingContext = second;
		rows.Add(picker);
		LoadChoices(page, isFilledInPlace: false);

		// Assert
		Assert.That((first.Choice, second.Choice, picker.SelectedItem, picker.SelectedIndex), Is.EqualTo((firstChoice, "c", "c", 2)));
	}

	[Test]
	public void BindingRemovedBeforeTheRowIsAdded_DoesNotComeBackWithTheList()
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["x", "y"] };
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter: false);
		picker.BindingContext = answer;
		picker.RemoveTypedBinding(Picker.SelectedItemProperty);
		_ = new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { picker } };

		// Act
		picker.SelectedItem = "x";

		// Assert
		Assert.That(answer.Choice, Is.EqualTo("b"));
	}

	[Test]
	public void RowRemovedFromThePage_CanBeCollected()
	{
		// Arrange
		var page = new SurveyViewModel();
		var answer = new Answer { Choice = "b" };
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		var removedRow = AddAndRemoveRow(page, answer, rows);
		for (var attempt = 0; attempt < 5 && removedRow.IsAlive; attempt++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
		}

		// Assert
		Assert.That((removedRow.IsAlive, answer.Choice), Is.EqualTo((false, "b")));

		// In its own method, so that no local of the test keeps the row alive
		[MethodImpl(MethodImplOptions.NoInlining)]
		static WeakReference AddAndRemoveRow(SurveyViewModel page, Answer answer, VerticalStackLayout rows)
		{
			var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter: false);
			picker.BindingContext = answer;
			rows.Add(picker);
			rows.Remove(picker);

			return new WeakReference(picker);
		}
	}

	static VerticalStackLayout CreateRows(SurveyViewModel page, Func<View> createRow)
	{
		var rows = new VerticalStackLayout().ItemTemplate(new DataTemplate(createRow));
		_ = new SurveyPage { BindingContext = page, Content = rows };

		return rows;
	}

	static Picker CreatePicker(SurveyViewModel page, bool isRelative)
	{
		BindingSource<SurveyViewModel>? source = isRelative ? Relative.AncestorBindingContext<SurveyViewModel>() : page;
		return new Picker().Bind(Picker.ItemsSourceProperty, static (SurveyViewModel survey) => survey.Choices, source: source);
	}

	static Picker BindChoice(Picker picker, bool isBoundWithASetter) => isBoundWithASetter
		? picker.Bind(Picker.SelectedItemProperty, static (Answer answer) => answer.Choice, static (answer, choice) => answer.Choice = choice)
		: picker.BindTwoWay(Picker.SelectedItemProperty, static (Answer answer) => answer.Choice);

	static void LoadChoices(SurveyViewModel page, bool isFilledInPlace)
	{
		if (!isFilledInPlace)
		{
			page.Choices = ["a", "b", "c"];
			return;
		}

		foreach (var choice in new[] { "a", "b", "c" })
		{
			page.Choices.Add(choice);
		}
	}

	static IEnumerable<(string? Choice, int Index)> GetShownChoices(VerticalStackLayout rows)
		=> rows.Children.Cast<Picker>().Select(static picker => ((string?)picker.SelectedItem, picker.SelectedIndex));

	// An element holds its parent weakly, so without this a garbage collection could take the page away in the middle of a test
	sealed class SurveyPage : ContentPage
	{
		static SurveyPage? shownPage;

		public SurveyPage() => shownPage = this;
	}

	sealed class LetterConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int index ? "abc"[index].ToString() : null;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is string letter ? "abc".IndexOf(letter, StringComparison.Ordinal) : null;
	}

	internal sealed class SurveyViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string? Question { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Question))); } }

		public ObservableCollection<string> Choices { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Choices))); } } = [];
	}

	internal sealed class Answer : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string? Choice { get; set { field = value; OnPropertyChanged(); } }
		public int Index { get; set { field = value; OnPropertyChanged(); } }

		void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new(propertyName));
	}
}
