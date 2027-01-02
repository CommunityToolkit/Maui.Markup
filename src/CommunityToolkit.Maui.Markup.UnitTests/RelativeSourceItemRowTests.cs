using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Handlers;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Rows that take a list or limits from the page and a value from the item. With the page's view model as source, .NET MAUI sets the list before the value. Without a handler, a Picker keeps a choice that the list lacks.
[TestFixture]
class RelativeSourceItemRowTests : BaseMarkupTestFixture
{
	internal enum LaterHandler
	{
		Same,
		None,
		New
	}

	internal enum FirstPageValue
	{
		Minimum,
		MinimumTrackColor,
		IsEnabled
	}

	internal enum PageMaximum
	{
		AsItIs,
		Converted,
		Null,
		Text,
		WholeNumber
	}

	internal enum UnreadableMaximum
	{
		ValueOfNull,
		HighestOfAnEmptyList,
		ConverterThrows
	}

	[Test]
	public void PageListLoadsLater_KeepsTheItemsChoiceAndShowsIt([Values] bool isRelative, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = null! };
		var answers = new[] { new Answer { Choice = "b" }, new Answer { Choice = "c" } };
		var rows = CreateRows(page, () => BindChoice(CreatePicker(page, isRelative), isBoundWithASetter));

		// Act
		rows.ItemsSource(answers);
		var choicesBeforeLoading = answers.Select(static answer => answer.Choice).ToArray();
		LoadChoices(page, isFilledInPlace: false);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(choicesBeforeLoading, Is.EqualTo(new[] { "b", "c" }));
			Assert.That(answers.Select(static answer => answer.Choice), Is.EqualTo(new[] { "b", "c" }));
			Assert.That(GetShownChoices(rows), Is.EqualTo(new[] { ("b", 1), ("c", 2) }));
		}
	}

	[Test]
	public void PageListWithoutTheItemsChoice_ShowsAndKeepsWhatDotNetMauiDoes([Values] bool isRelative, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["x", "y"] };
		var answers = new[] { new Answer { Choice = "b" }, new Answer { Choice = "x" } };
		var rows = CreateRows(page, () => BindChoice(CreatePicker(page, isRelative), isBoundWithASetter));

		// Act
		rows.ItemsSource(answers);
		var expectedFirstChoice = isRelative ? null : "b";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(answers.Select(static answer => answer.Choice), Is.EqualTo(new[] { expectedFirstChoice, "x" }));
			Assert.That(GetShownChoices(rows), Is.EqualTo(new[] { (expectedFirstChoice, -1), ("x", 0) }));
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
		var expectedChoiceBeforeTheEdit = isRelative && choice is "b" ? null : choice;

		// Act
		((Picker)rows.Children[0]).SelectedItem = editedChoice;

		// Assert
		Assert.That((choiceBeforeTheEdit, answer.Choice), Is.EqualTo((expectedChoiceBeforeTheEdit, editedChoice)));
	}

	[Test]
	public void LoadedPageListLosesTheItemsChoice_ChangesItAsDotNetMauiDoes([Values] bool isRelative, [Values] bool isBoundWithASetter, [Values] bool isRemovedInPlace)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = null! };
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
			page.Choices = ["x", "y"];
		}

		// Assert
		// A replaced list keeps the Picker's position, so .NET MAUI selects the choice there
		var expectedChoice = isRemovedInPlace ? null : "y";
		Assert.That((choiceAfterLoading, answer.Choice), Is.EqualTo(("b", expectedChoice)));
	}

	[Test]
	public void AnotherPageValueArrivesBeforeTheList_KeepsTheItemsChoiceAndShowsIt([Values] bool isRelative, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Question = "Which one?", Choices = null! };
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
		LoadChoices(page, isFilledInPlace: false);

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

	// A BindableLayout, and a CollectionView on Windows, put the row on the page before it gets its handler. A CollectionView on Android and iOS does it the other way round.
	[Test]
	public void PageListLoadsLater_PickerGetsItsHandler_KeepsTheItemsChoiceAndShowsIt([Values] bool isBoundWithASetter, [Values] bool isOnThePageFirst)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = null! };
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter);
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		AddRowAndHandler(rows, picker, isOnThePageFirst);
		var choiceBeforeLoading = (answer.Choice, picker.SelectedItem);
		LoadChoices(page, isFilledInPlace: false);

		// Assert
		Assert.That((choiceBeforeLoading, answer.Choice, picker.SelectedItem, picker.SelectedIndex), Is.EqualTo((("b", "b"), "b", "b", 1)));
	}

	// The page's list has y, but not b
	[Test]
	public void PickerGetsItsHandler_ClearsAChoiceThatTheListLacksAndWritesTheNextOne([Values] bool isBoundWithASetter, [Values] bool isOnThePageFirst, [Values] LaterHandler laterHandler, [Values("b", "y")] string choice, [Values("x", null)] string? nextChoice)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["x", "y"] };
		var answer = new Answer { Choice = choice };
		var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter);
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		AddRowAndHandler(rows, picker, isOnThePageFirst);
		if (laterHandler is not LaterHandler.Same)
		{
			picker.Handler = null;
		}

		if (laterHandler is LaterHandler.New)
		{
			picker.Handler = CreateViewHandler<PickerHandlerStub>(picker);
		}

		var choiceOnThePage = (answer.Choice, picker.SelectedItem);
		picker.SelectedItem = nextChoice;
		var expectedChoice = choice is "b" ? null : choice;

		// Assert
		Assert.That((choiceOnThePage, answer.Choice, picker.SelectedItem), Is.EqualTo(((expectedChoice, expectedChoice), nextChoice, nextChoice)));
	}

	// The page's list lacks the choice that the app sets in code, so the Picker clears it when it gets its handler
	[Test]
	public void PickerClearsAChoiceSetInCode_NextEditOfABoundProperty_IsWritten([Values] bool isIndexBound)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = ["x", "y"] };
		var answer = new Answer { Choice = "x", Index = -1 };
		var picker = CreatePicker(page, isRelative: true);
		picker.BindingContext = answer;
		if (isIndexBound)
		{
			picker.BindTwoWay(Picker.SelectedIndexProperty, static (Answer answer) => answer.Index);
		}

		_ = new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { picker } };
		picker.SelectedItem = "b";
		picker.Handler = CreateViewHandler<PickerHandlerStub>(picker);

		// Act
		if (isIndexBound)
		{
			picker.SelectedIndex = 1;
		}
		else
		{
			BindChoice(picker, isBoundWithASetter: false);
			picker.SelectedItem = null;
		}

		// Assert
		Assert.That((answer.Choice, answer.Index), Is.EqualTo(isIndexBound ? ("x", 1) : (null, -1)));
	}

	[Test]
	public void AppLoadsThePageListWhenThePickerGetsItsHandler_NullInCode_IsWritten([Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = null! };
		var answer = new Answer { Choice = "b" };
		var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter);
		picker.HandlerChanged += (_, _) => LoadChoices(page, isFilledInPlace: false);
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = page, Content = rows };
		AddRowAndHandler(rows, picker, isOnThePageFirst: true);
		var choiceOnThePage = (answer.Choice, picker.SelectedItem);

		// Act
		picker.SelectedItem = null;

		// Assert
		Assert.That((choiceOnThePage, answer.Choice, picker.SelectedItem), Is.EqualTo((("b", "b"), (string?)null, (object?)null)));
	}

	// A Picker's null can't be written to an int, so .NET MAUI doesn't call the setter
	[Test]
	public void ChoiceThatCanNotBeNull_ListLoadsLaterAndRowComesBack_ShowsTheItemsChoice([Values] bool isBoundWithASetter, [Values] bool isLoadedLater)
	{
		// Arrange
		var page = new RatingViewModel { Ratings = isLoadedLater ? null! : [1, 2, 3] };
		var answer = new Answer { Index = 3 };
		var picker = new Picker().Bind(Picker.ItemsSourceProperty, static (RatingViewModel rating) => rating.Ratings, source: Relative.AncestorBindingContext<RatingViewModel>());
		_ = isBoundWithASetter
			? picker.Bind(Picker.SelectedItemProperty, static (Answer answer) => answer.Index, static (answer, index) => answer.Index = index)
			: picker.BindTwoWay(Picker.SelectedItemProperty, static (Answer answer) => answer.Index);
		picker.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Add(picker);
		page.Ratings = [1, 2, 3];
		var choiceAfterLoading = (answer.Index, picker.SelectedItem);
		rows.Remove(picker);
		rows.Add(picker);

		// Assert
		Assert.That((choiceAfterLoading, answer.Index, picker.SelectedItem), Is.EqualTo(((3, (object?)3), 3, (object?)3)));
	}

	// A converter that makes a new object for each read must not keep the Picker reading
	[Test]
	public void ListAndChoiceOfThePage_ConverterMakesANewObjectForEachRead_StopsReading()
	{
		// Arrange
		const int endlessReads = 100;
		var reads = 0;
		var lastChoice = new object();
		var source = Relative.AncestorBindingContext<SurveyViewModel>();
		var picker = new Picker()
			.Bind(Picker.ItemsSourceProperty, static (SurveyViewModel survey) => survey.Choices, source: source)
			.Bind(Picker.SelectedItemProperty,
				static (SurveyViewModel survey) => survey.Question,
				static (SurveyViewModel survey, string? question) => survey.Question = question,
				convert: (string? _) => ++reads < endlessReads ? lastChoice = new object() : lastChoice,
				convertBack: static (object? choice) => choice?.ToString(),
				source: source);

		// Act
		_ = new SurveyPage { BindingContext = new SurveyViewModel { Choices = null!, Question = "b" }, Content = new VerticalStackLayout { picker } };

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(reads, Is.LessThan(10));
			Assert.That(picker.SelectedItem, Is.SameAs(lastChoice));
		}
	}

	// The list is null until the view model has loaded it
	[Test]
	public void FirstPageListArrivesWithoutTheItemsChoice_ClearsItAsDotNetMauiDoes([Values] bool isBoundWithASetter, [Values] bool isViewModelLate)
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
		Assert.That((answer.Choice, shownChoice, picker.SelectedIndex), Is.EqualTo(((string?)null, (object?)null, -1)));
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

	[Test]
	public void PageListReplacedByOneWithoutTheItemsChoiceWhileTheRowIsOffThePage_PickerAndItemAgree([Values] bool isBoundWithASetter)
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
		page.Choices = ["x", "y"];
		rows.Add(picker);

		// Assert
		Assert.That((answer.Choice, picker.SelectedItem), Is.EqualTo(((string?)null, (object?)null)));
	}

	[Test]
	public void PageMaximumDropsBelowTheItemsValueWhileTheRowIsOffThePage_SliderAndItemAgree([Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Maximum = 100 };
		var answer = new Answer { Stars = 80 };
		var slider = BindStars(
			new Slider().Bind(Slider.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: Relative.AncestorBindingContext<SurveyViewModel>()),
			isBoundWithASetter);
		slider.BindingContext = answer;
		var rows = new VerticalStackLayout { slider };
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Remove(slider);
		page.Maximum = 50;
		rows.Add(slider);

		// Assert
		Assert.That((answer.Stars, slider.Value), Is.EqualTo((50.0, 50.0)));
	}

	// Any two-way property can depend on a limit, so the wait for the page isn't only for .NET MAUI's own controls
	[Test]
	public void ControlWithAMaximumOfItsOwn_RowLeavesThePage_KeepsTheItemsValue([Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel { Maximum = 10 };
		var answer = new Answer { Stars = 8 };
		var rating = new RatingStub().Bind(RatingStub.MaximumRatingProperty, static (SurveyViewModel survey) => survey.Maximum, source: Relative.AncestorBindingContext<SurveyViewModel>());
		_ = isBoundWithASetter
			? rating.Bind(RatingStub.RatingProperty, static (Answer answer) => answer.Stars, static (answer, stars) => answer.Stars = stars)
			: rating.BindTwoWay(RatingStub.RatingProperty, static (Answer answer) => answer.Stars);
		rating.BindingContext = answer;
		var rows = new VerticalStackLayout { rating };
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Remove(rating);

		// Assert
		Assert.That((answer.Stars, rating.MaximumRating), Is.EqualTo((8d, 5d)));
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
	public void PageListSetToNullWhileTheRowIsOffThePage_KeepsTheItemsChoiceAndShowsItOnceTheListHasIt([Values] bool isBoundWithASetter)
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
		page.Choices = null!;
		rows.Add(picker);
		var choiceBeforeLoading = answer.Choice;
		LoadChoices(page, isFilledInPlace: false);

		// Assert
		Assert.That((choiceBeforeLoading, answer.Choice, picker.SelectedItem, picker.SelectedIndex), Is.EqualTo(("b", "b", "b", 1)));
	}

	// iOS can give a row its next item without taking it off the page
	[Test]
	public void PageListNotLoadedYet_RowRecycledForAnotherItem_KeepsBothChoicesAndShowsTheNewOne([Values] bool isRelative, [Values] bool isBoundWithASetter, [Values("b", null)] string? firstChoice, [Values] bool isTakenOffThePage)
	{
		// Arrange
		var page = new SurveyViewModel { Choices = null! };
		var (first, second) = (new Answer { Choice = firstChoice }, new Answer { Choice = "c" });
		var picker = BindChoice(CreatePicker(page, isRelative), isBoundWithASetter);
		picker.BindingContext = first;
		var rows = new VerticalStackLayout { picker };
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		if (isTakenOffThePage)
		{
			rows.Remove(picker);
		}

		picker.BindingContext = null;
		picker.BindingContext = second;
		if (isTakenOffThePage)
		{
			rows.Add(picker);
		}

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
		var page = new SurveyViewModel { Choices = null! };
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

	[Test]
	public void ValueInsideTheLimitsOfThePage_RowAddedRemovedAndAddedAgain_DoesNotWarn([Values] FirstPageValue firstPageValue, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var page = new SurveyViewModel { Minimum = 10, Maximum = 100, Accent = Colors.Red, CanAnswer = false };
		var answer = new Answer { Stars = 80 };
		var slider = CreateLimitedSlider(firstPageValue, isBoundWithASetter);
		slider.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = page, Content = rows };

		// Act
		rows.Add(slider);
		rows.Remove(slider);
		rows.Add(slider);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((answer.Stars, slider.Value), Is.EqualTo((80d, 80d)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	[Test]
	public void NegativeValueInsideTheLimitsOfThePage_RowComesBackAndMaximumArrivesFirst_DoesNotWarn([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = -5 };
		var source = Relative.AncestorBindingContext<SurveyViewModel>();
		var slider = BindStars(
			new Slider()
				.Bind(Slider.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: source)
				.Bind(Slider.MinimumProperty, static (SurveyViewModel survey) => survey.Minimum, source: source),
			isBoundWithASetter);
		slider.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = new SurveyViewModel { Minimum = -20, Maximum = 20 }, Content = rows };

		// Act
		rows.Add(slider);
		rows.Remove(slider);
		rows.Add(slider);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((answer.Stars, slider.Value), Is.EqualTo((-5d, -5d)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	// A DatePicker allows 1900 to 2100 by default and, unlike a Slider, doesn't go back to the date by itself when its limit arrives
	[Test]
	public void DateOutsideTheDefaultLimits_KeepsAndShowsTheItemsDateAndDoesNotWarn([Values] bool isBoundWithASetter, [Values(1890, 9999)] int year, [Values] bool isMinimumBoundFirst)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Day = new DateTime(year, 1, 1) };
		var datePicker = CreateLimitedDatePicker(isMinimumBoundFirst, isBoundWithASetter);
		datePicker.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = new SurveyViewModel { FirstDay = new DateTime(1850, 1, 1), LastDay = DateTime.MaxValue }, Content = rows };

		// Act
		rows.Add(datePicker);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((answer.Day?.Year, datePicker.Date?.Year), Is.EqualTo((year, year)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	// Minimum 0 and IsEnabled true are the control's defaults, so the page's Maximum is all that changes
	[Test]
	public void ValueOutsideTheMaximumOfThePage_Warns([Values] FirstPageValue firstPageValue, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var slider = CreateLimitedSlider(firstPageValue, isBoundWithASetter);
		slider.BindingContext = new Answer { Stars = 150 };
		var rows = new VerticalStackLayout();
		_ = new SurveyPage { BindingContext = new SurveyViewModel { Maximum = 100 }, Content = rows };

		// Act
		rows.Add(slider);

		// Assert
		Assert.That(warnings.Messages, Has.One.Contains("outside the control's minimum and maximum"));
	}

	// The minimum arrives before the maximum, so the value is shown while the maximum is still the Slider's default
	[Test]
	public void MaximumOfThePageArrivesAfterItsMinimum_ValueAboveIt_WarnsOnce([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = 150 };
		var slider = CreateLimitedSlider(FirstPageValue.Minimum, isBoundWithASetter);
		slider.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel { Minimum = 10, Maximum = 100 }, Content = rows });

		// Act
		rows.Add(slider);
		var replacedStars = answer.Stars;
		slider.Value = 90;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((replacedStars, answer.Stars), Is.EqualTo((100d, 90d)));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	[Test]
	[SetCulture("tr-TR"), SetUICulture("tr-TR")]
	public void OverdueDateBelowTheFirstDayOfThePage_WarnsOnce([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var today = DateTime.Today;
		var answer = new Answer { Day = today.AddDays(-3) };
		var datePicker = CreateLimitedDatePicker(isMinimumBoundFirst: true, isBoundWithASetter);
		datePicker.BindingContext = answer;
		var rows = new VerticalStackLayout();
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel { FirstDay = today, LastDay = DateTime.MaxValue }, Content = rows });

		// Act
		rows.Add(datePicker);
		var replacedDay = answer.Day;
		datePicker.Date = today.AddDays(1);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((replacedDay, answer.Day), Is.EqualTo(((DateTime?)today, (DateTime?)today.AddDays(1))));
			Assert.That(warnings.Messages, Has.Exactly(1).StartsWith("Microsoft.Maui.Controls.DatePicker.Date has a two-way binding to a value outside"));
		}
	}

	[Test]
	public void ValueOutsideALimitThatNoAncestorSupplies_Warns([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer();
		var slider = CreateLimitedSlider(FirstPageValue.Minimum, isBoundWithASetter);
		slider.BindingContext = answer;
		_ = new Window(new SurveyPage { Content = new VerticalStackLayout { slider } });

		// Act
		answer.Stars = 80;

		// Assert
		Assert.That(warnings.Messages, Has.One.Contains("outside the control's minimum and maximum"));
	}

	[Test]
	public void LimitOfThePageDropsAfterAnEditAndStillAllowsIt_NextEditDoesNotWarn([Values] bool isLimitFromAnAncestor, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var page = new SurveyViewModel { Maximum = 20 };
		var answer = new PlainAnswer { Stars = 10 };
		var stepper = CreateStepperWithAPageMaximum(page, isLimitFromAnAncestor, isBoundWithASetter);
		stepper.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { stepper } });

		// Act
		stepper.Value = 5;
		page.Maximum = 8;
		stepper.Value = 6;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((answer.Stars, stepper.Value), Is.EqualTo((6d, 6d)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	[Test]
	public void LimitOfThePageDropsBelowAnEdit_WarnsOnce([Values] bool isLimitFromAnAncestor, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var page = new SurveyViewModel { Maximum = 20 };
		var answer = new PlainAnswer { Stars = 10 };
		var stepper = CreateStepperWithAPageMaximum(page, isLimitFromAnAncestor, isBoundWithASetter);
		stepper.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { stepper } });

		// Act
		stepper.Value = 18;
		page.Maximum = 12;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((answer.Stars, stepper.Value), Is.EqualTo((12d, 12d)));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	// 1900-01-01 is the DatePicker's default minimum, so the control can't tell whether the page's limit has arrived
	[Test]
	public void FirstDayOfThePageEqualsTheDefault_EditsWarnAtMostOnce([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Day = new DateTime(2026, 1, 5) };
		var datePicker = new DatePicker()
			.Bind(DatePicker.MinimumDateProperty, static (SurveyViewModel survey) => survey.FirstDay, source: Relative.AncestorBindingContext<SurveyViewModel>());
		_ = isBoundWithASetter
			? datePicker.Bind(DatePicker.DateProperty, static (Answer answer) => answer.Day, static (answer, day) => answer.Day = day)
			: datePicker.BindTwoWay(DatePicker.DateProperty, static (Answer answer) => answer.Day);
		datePicker.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel { FirstDay = new DateTime(1900, 1, 1) }, Content = new VerticalStackLayout { datePicker } });

		// Act
		for (var day = 10; day < 15; day++)
		{
			datePicker.Date = new DateTime(2026, 1, day);
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(answer.Day, Is.EqualTo(new DateTime(2026, 1, 14)));
			Assert.That(warnings.Messages, Has.Count.LessThanOrEqualTo(1));
		}
	}

	[Test]
	public void LimitsAndListOfThePageInOneRow_RowComesBackBeforeTheListIsLoadedAgain_KeepsTheItemAndDoesNotWarn([Values] bool isBoundWithASetter, [Values] bool isRecycled)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var page = new SurveyViewModel { Minimum = 10, Maximum = 100, Choices = ["a", "b", "c"] };
		var (first, second) = (new Answer { Choice = "b", Stars = 80 }, new Answer { Choice = "c", Stars = 60 });
		var picker = BindChoice(CreatePicker(page, isRelative: true), isBoundWithASetter);
		var slider = CreateLimitedSlider(FirstPageValue.Minimum, isBoundWithASetter);
		var row = new HorizontalStackLayout { slider, picker };
		row.BindingContext = first;
		var rows = new VerticalStackLayout { row };
		_ = new SurveyPage { BindingContext = page, Content = rows };
		var shownItem = isRecycled ? second : first;

		// Act
		rows.Remove(row);
		page.Choices = null!;
		row.BindingContext = shownItem;
		rows.Add(row);
		LoadChoices(page, isFilledInPlace: false);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((first.Choice, first.Stars, second.Choice, second.Stars), Is.EqualTo(("b", 80d, "c", 60d)));
			Assert.That((picker.SelectedItem, slider.Value), Is.EqualTo((shownItem.Choice, shownItem.Stars)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	// A BindableLayout reuses its rows, so they read the next items while they still have the previous survey's limit and list
	[Test]
	public void NextSurveyInTheSameRows_ChangesItsAnswersAsDotNetMauiDoes([Values] bool isBoundWithASetter)
	{
		// Arrange
		var createMarkupRow = () => CreateSurveyRow(isBoundWithASetter);

		// Act
		var answerInMarkupRow = GetAnswerAfterTheNextSurveyIsShown(createMarkupRow, areRowsRemovedFirst: false);
		var answerInDotNetMauiRow = GetAnswerAfterTheNextSurveyIsShown(CreateDotNetMauiSurveyRow, areRowsRemovedFirst: false);

		// Assert
		Assert.That((answerInMarkupRow.Stars, answerInMarkupRow.Choice), Is.EqualTo((answerInDotNetMauiRow.Stars, answerInDotNetMauiRow.Choice)));
	}

	[Test]
	public void NextSurveyAfterTheRowsWereRemoved_KeepsItsAnswers([Values] bool isBoundWithASetter)
	{
		// Arrange
		var createRow = () => CreateSurveyRow(isBoundWithASetter);

		// Act
		var answer = GetAnswerAfterTheNextSurveyIsShown(createRow, areRowsRemovedFirst: true);

		// Assert
		Assert.That((answer.Stars, answer.Choice), Is.EqualTo((50d, "z")));
	}

	[Test]
	public async Task PagePoppedFromTheNavigationPage_KeepsTheItemsValuesAndShowsThemWhenPushedAgain([Values] bool isViewModelAboveThePage)
	{
		// Arrange
		var survey = CreateSurveyWithLimitsAndChoices();
		var answer = CreateAnswerInsideThoseLimits();
		var row = CreateLimitedRow(survey);
		row.BindingContext = answer;
		var page = new SurveyPage { Content = row, BindingContext = isViewModelAboveThePage ? null : survey };
		var navigation = new NavigationPage(new ContentPage()) { BindingContext = isViewModelAboveThePage ? survey : null };
		_ = new Window(navigation);
		await navigation.PushAsync(page, false);

		// Act
		await navigation.PopAsync(false);
		if (!isViewModelAboveThePage)
		{
			page.BindingContext = null;
		}

		var itemAfterThePop = (answer.Stars, answer.Choice, answer.Day?.Year);
		if (!isViewModelAboveThePage)
		{
			page.BindingContext = survey;
		}

		await navigation.PushAsync(page, false);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(itemAfterThePop, Is.EqualTo((80d, "b", 1850)));
			Assert.That(GetShownValues((Layout)page.Content), Is.EqualTo((80d, 80d, "b", 1850)));
		}
	}

	[Test]
	public async Task PageBuiltBeforeItIsPushed_KeepsTheItemsValuesAndShowsThemOnceItIsPushed()
	{
		// Arrange
		var survey = CreateSurveyWithLimitsAndChoices();
		var answer = CreateAnswerInsideThoseLimits();
		var navigation = new NavigationPage(new ContentPage()) { BindingContext = survey };
		_ = new Window(navigation);

		// Act
		var row = CreateLimitedRow(survey);
		var page = new SurveyPage { Content = row };
		row.BindingContext = answer;
		var itemBeforeThePush = (answer.Stars, answer.Choice, answer.Day?.Year);
		await navigation.PushAsync(page, false);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(itemBeforeThePush, Is.EqualTo((80d, "b", 1850)));
			Assert.That(GetShownValues((Layout)page.Content), Is.EqualTo((80d, 80d, "b", 1850)));
		}
	}

	// The second source is found too late or never, and its value equals the control's default, so only the first date can bring back the item's date
	[Test]
	public async Task FirstDayArrivesBeforeTheWindowAndASecondAncestorSourceDoesNotChangeTheControl_ShowsTheItemsDate([Values] bool isSecondSourceFound)
	{
		// Arrange
		var answer = new Answer { Day = new DateTime(1850, 1, 1) };
		var datePicker = new DatePicker()
			.Bind(DatePicker.MinimumDateProperty, static (SurveyViewModel survey) => survey.FirstDay, source: Relative.AncestorBindingContext<SurveyViewModel>())
			.Bind(VisualElement.IsEnabledProperty, static (AppViewModel app) => app.CanEdit, source: Relative.AncestorBindingContext<AppViewModel>())
			.BindTwoWay(DatePicker.DateProperty, static (Answer answer) => answer.Day);
		var page = new SurveyPage { Content = new VerticalStackLayout { datePicker } };
		datePicker.BindingContext = answer;
		var navigation = new NavigationPage(new ContentPage()) { BindingContext = isSecondSourceFound ? new AppViewModel() : null };
		_ = new Window(navigation);

		// Act
		page.BindingContext = new SurveyViewModel { FirstDay = new DateTime(1850, 1, 1) };
		await navigation.PushAsync(page, false);

		// Assert
		Assert.That((answer.Day?.Year, datePicker.Date?.Year), Is.EqualTo((1850, 1850)));
	}

	// A DatePicker doesn't remember a date that it couldn't show, so the item's date has to be read again
	[Test]
	public void FirstDayArrivesAfterThePageIsShown_ShowsTheItemsDate([Values] bool isFirstDayLoadedAfterTheViewModel, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var answer = new Answer { Day = new DateTime(1850, 1, 1) };
		var datePicker = new DatePicker()
			.Bind(DatePicker.MinimumDateProperty, static (SurveyViewModel survey) => survey.FirstDay, source: Relative.AncestorBindingContext<SurveyViewModel>());
		_ = isBoundWithASetter
			? datePicker.Bind(DatePicker.DateProperty, static (Answer answer) => answer.Day, static (answer, day) => answer.Day = day)
			: datePicker.BindTwoWay(DatePicker.DateProperty, static (Answer answer) => answer.Day);
		datePicker.BindingContext = answer;
		var page = new SurveyPage { Content = new VerticalStackLayout { datePicker } };
		_ = new Window(page);
		var survey = new SurveyViewModel { FirstDay = new DateTime(isFirstDayLoadedAfterTheViewModel ? 1900 : 1850, 1, 1) };

		// Act
		page.BindingContext = survey;
		survey.FirstDay = new DateTime(1850, 1, 1);

		// Assert
		Assert.That((answer.Day?.Year, datePicker.Date?.Year), Is.EqualTo((1850, 1850)));
	}

	// .NET MAUI gives the section's controls their answer before it updates their limits from the page
	[Test]
	public void SectionBoundToAnAnswerOfThePage_PageIsBuilt_KeepsTheAnswersValue([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = 80 };
		var slider = BindStars(
			new Slider().Bind(Slider.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: Relative.AncestorBindingContext<SurveyViewModel>()),
			isBoundWithASetter);
		var section = CreateSectionOfTheSelectedAnswer(slider);

		// Act
		_ = new SurveyPage { BindingContext = new SurveyViewModel { Maximum = 100, SelectedAnswer = answer }, Content = section };

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((answer.Stars, slider.Value), Is.EqualTo((80d, 80d)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	[Test]
	public void SectionThatAlreadyHasItsAnswer_ControlsAreAdded_KeepsTheAnswersValuesAndWritesTheNextEdits([Values] bool isInAWindow, [Values(1850, 9999)] int year)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var survey = CreateSurveyWithLimitsAndChoices();
		survey.Maximum = 200;
		survey.SelectedAnswer = new Answer { Stars = 180, Choice = "b", Day = new DateTime(year, 1, 1) };
		var section = CreateSectionOfTheSelectedAnswer();
		var page = new SurveyPage { BindingContext = survey, Content = section };
		if (isInAWindow)
		{
			_ = new Window(page);
		}

		var row = CreateLimitedRow(survey);
		var (stepper, datePicker) = ((Stepper)row.Children[1], (DatePicker)row.Children[3]);

		// Act
		section.Add(row);
		var shownValues = GetShownValues(row);
		var answerBeforeTheEdits = (survey.SelectedAnswer.Stars, survey.SelectedAnswer.Choice, survey.SelectedAnswer.Day?.Year);
		stepper.Value = 170;
		datePicker.Date = new DateTime(2026, 1, 1);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(shownValues, Is.EqualTo((180d, 180d, "b", year)));
			Assert.That(answerBeforeTheEdits, Is.EqualTo((180d, "b", year)));
			Assert.That((survey.SelectedAnswer.Stars, survey.SelectedAnswer.Day?.Year), Is.EqualTo((170d, 2026)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	[Test]
	public void SectionBoundToAnAnswerOfThePage_AnotherPageValueArrivesBeforeTheFirstDay_ShowsTheAnswersDate()
	{
		// Arrange
		var answer = new Answer { Day = new DateTime(1850, 1, 1) };
		var datePicker = new DatePicker()
			.Bind(VisualElement.IsEnabledProperty, static (SurveyViewModel survey) => survey.CanAnswer, source: Relative.AncestorBindingContext<SurveyViewModel>())
			.Bind(DatePicker.MinimumDateProperty, static (SurveyViewModel survey) => survey.FirstDay, source: Relative.AncestorBindingContext<SurveyViewModel>())
			.BindTwoWay(DatePicker.DateProperty, static (Answer answer) => answer.Day);
		var section = CreateSectionOfTheSelectedAnswer(datePicker);

		// Act
		_ = new SurveyPage { BindingContext = new SurveyViewModel { FirstDay = new DateTime(1850, 1, 1), CanAnswer = false, SelectedAnswer = answer }, Content = section };

		// Assert
		Assert.That((answer.Day?.Year, datePicker.Date?.Year, datePicker.IsEnabled), Is.EqualTo((1850, 1850, false)));
	}

	[Test]
	public void SectionBoundToAnAnswerOfThePage_ValueAboveTheMaximumOfThePage_ChangesToItAndWarnsOnce([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = 80 };
		var section = CreateSectionOfTheSelectedAnswer(CreateLimitedSlider(FirstPageValue.IsEnabled, isBoundWithASetter));

		// Act
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel { Maximum = 50, SelectedAnswer = answer }, Content = section });

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(answer.Stars, Is.EqualTo(50));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	// 1 is the Slider's default maximum, so only the page's own value tells that no other maximum is to come
	[Test]
	public void MaximumOfThePageEqualsTheDefault_AnswerAboveIt_ChangesToItAndEveryEditIsWritten([Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = 80 };
		var slider = CreateLimitedSlider(FirstPageValue.IsEnabled, isBoundWithASetter);
		var section = CreateSectionOfTheSelectedAnswer(slider);
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel { Maximum = 1, SelectedAnswer = answer }, Content = section });

		// Act
		var (shownStars, keptStars) = (slider.Value, answer.Stars);
		slider.Value = 0.5;
		var starsAfterTheFirstEdit = answer.Stars;
		slider.Value = 1;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((shownStars, keptStars, starsAfterTheFirstEdit, answer.Stars), Is.EqualTo((1d, 1d, 0.5, 1d)));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	[Test]
	public void MaximumOfThePageEqualsTheDefault_ItemIsSetAboveItInAWindow_ChangesToItAndWarnsOnce([Values] PageMaximum pageMaximum, [Values] bool isBoundWithASetter)
	{
		// Arrange
		const double defaultMaximum = 100;
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = 80 };
		var source = Relative.AncestorBindingContext<SurveyViewModel>();
		var stepper = new Stepper();
		_ = pageMaximum switch
		{
			PageMaximum.Converted => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, convert: static (double half) => half * 2, source: source),
			PageMaximum.Null => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Cap, source: source, targetNullValue: defaultMaximum),
			PageMaximum.Text => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.MaximumText, source: source),
			PageMaximum.WholeNumber => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.WholeMaximum, source: source),
			_ => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: source)
		};
		_ = isBoundWithASetter
			? stepper.Bind(Stepper.ValueProperty, static (Answer answer) => answer.Stars, static (answer, stars) => answer.Stars = stars)
			: stepper.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
		stepper.BindingContext = answer;
		var page = new SurveyViewModel { Maximum = pageMaximum is PageMaximum.Converted ? defaultMaximum / 2 : defaultMaximum, MaximumText = "100", WholeMaximum = 100 };
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { stepper } });

		// Act
		var starsBeforeItIsSet = (answer.Stars, stepper.Value);
		answer.Stars = 130;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(starsBeforeItIsSet, Is.EqualTo((80d, 80d)));
			Assert.That((answer.Stars, stepper.Value), Is.EqualTo((defaultMaximum, defaultMaximum)));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	[Test]
	[SetCulture("tr-TR")]
	public void MaximumTextWithADecimalCommaEqualsTheDefault_ItemIsSetAboveItInAWindow_ChangesToItAndWarnsOnce([Values] bool isBoundWithASetter)
	{
		// Arrange
		const double defaultMaximum = 100;
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = 80 };
		var stepper = new Stepper().Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.MaximumText, source: Relative.AncestorBindingContext<SurveyViewModel>());
		_ = isBoundWithASetter
			? stepper.Bind(Stepper.ValueProperty, static (Answer answer) => answer.Stars, static (answer, stars) => answer.Stars = stars)
			: stepper.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
		stepper.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel { MaximumText = "100,0" }, Content = new VerticalStackLayout { stepper } });

		// Act
		answer.Stars = 130;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((answer.Stars, stepper.Value), Is.EqualTo((defaultMaximum, defaultMaximum)));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	[Test]
	public void MinimumOfThePageEqualsTheDefault_UserMovesToItWhileTheItemIsAboveTheMaximum_WritesTheEdit([Values] bool isMinimumText, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var answer = new Answer { Stars = 100 };
		var source = Relative.AncestorBindingContext<SurveyViewModel>();
		var limitedSlider = new Slider().Bind(Slider.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: source);
		_ = isMinimumText
			? limitedSlider.Bind(Slider.MinimumProperty, static (SurveyViewModel survey) => survey.MinimumText, source: source)
			: limitedSlider.Bind(Slider.MinimumProperty, static (SurveyViewModel survey) => survey.Minimum, source: source);
		var slider = BindStars(limitedSlider, isBoundWithASetter);
		slider.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel { Minimum = 0, MinimumText = "0", Maximum = 100 }, Content = new VerticalStackLayout { slider } });
		answer.Stars = 130;

		// Act
		slider.Value = 0;

		// Assert
		Assert.That((answer.Stars, slider.Value), Is.EqualTo((0d, 0d)));
	}

	[Test]
	public void MaximumOfThePageCannotBeReadYet_RowGetsAnotherItem_KeepsTheItemsValueAndShowsIt([Values] UnreadableMaximum unreadableMaximum, [Values(60, 180)] double stars, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var page = new SurveyViewModel();
		var nextAnswer = new Answer { Stars = stars };
		var stepper = CreateStepperWithAnUnreadableMaximum(unreadableMaximum, isBoundWithASetter);
		stepper.BindingContext = new Answer { Stars = 40 };
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { stepper } });

		// Act
		stepper.BindingContext = nextAnswer;
		var starsBeforeTheMaximum = nextAnswer.Stars;
		LoadUnreadableMaximum(page);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((starsBeforeTheMaximum, nextAnswer.Stars, stepper.Value), Is.EqualTo((stars, stars, stars)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	[Test]
	public void MaximumOfThePageCannotBeReadYet_AnotherPageValueChanges_DoesNotThrowAndKeepsTheItemsValue([Values] UnreadableMaximum unreadableMaximum, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel();
		var answer = new Answer { Stars = 180 };
		var stepper = CreateStepperWithAnUnreadableMaximum(unreadableMaximum, isBoundWithASetter)
			.Bind(VisualElement.IsEnabledProperty, static (SurveyViewModel survey) => survey.CanAnswer, source: Relative.AncestorBindingContext<SurveyViewModel>());
		stepper.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { stepper } });

		// Act
		page.CanAnswer = false;
		var starsBeforeTheMaximum = answer.Stars;
		LoadUnreadableMaximum(page);

		// Assert
		Assert.That((stepper.IsEnabled, starsBeforeTheMaximum, answer.Stars, stepper.Value), Is.EqualTo((false, 180d, 180d, 180d)));
	}

	[Test]
	public void MaximumOfThePageCanNeverBeRead_UserEdits_WritesEveryEditAndWarnsOnce([Values] UnreadableMaximum unreadableMaximum, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var answer = new Answer { Stars = 180 };
		var stepper = CreateStepperWithAnUnreadableMaximum(unreadableMaximum, isBoundWithASetter);
		stepper.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel(), Content = new VerticalStackLayout { stepper } });

		// Act
		var (shownStars, keptStars) = (stepper.Value, answer.Stars);
		stepper.Value = 90;
		var starsAfterTheFirstEdit = (answer.Stars, stepper.Value);
		stepper.Value = 100;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((shownStars, keptStars), Is.EqualTo((100d, 180d)));
			Assert.That(starsAfterTheFirstEdit, Is.EqualTo((90d, 90d)));
			Assert.That((answer.Stars, stepper.Value), Is.EqualTo((100d, 100d)));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	// .NET MAUI shows the fallback value of a limit that it can't read, so that is the limit and no other one is to come
	[Test]
	public void MaximumOfThePageCannotBeRead_FallbackValueEqualsTheDefault_ChangesTheItemAsDotNetMauiDoes([Values] bool isLimitFromAnAncestor)
	{
		// Arrange
		const double defaultMaximum = 100;
		var page = new SurveyViewModel();
		var answer = new Answer { Stars = 180 };
		BindingSource<SurveyViewModel> source = isLimitFromAnAncestor ? Relative.AncestorBindingContext<SurveyViewModel>() : page;
		var stepper = new Stepper()
			.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Cap!.Value, convert: static double? (double cap) => cap, source: source, fallbackValue: defaultMaximum)
			.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
		stepper.BindingContext = new Answer { Stars = 40 };
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { stepper } });

		// Act
		stepper.BindingContext = answer;

		// Assert
		Assert.That((answer.Stars, stepper.Value), Is.EqualTo((defaultMaximum, defaultMaximum)));
	}

	// .NET MAUI uses targetNullValue only for a null that it could read
	[Test]
	public void OwnerOfTheMaximumIsNotLoadedYet_TargetNullValueEqualsTheDefault_KeepsTheItemsValue()
	{
		// Arrange
		const double defaultMaximum = 100;
		var answer = new Answer { Stars = 180 };
		var stepper = new Stepper()
			.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.SelectedAnswer!.Stars, convert: static double? (double stars) => stars, source: Relative.AncestorBindingContext<SurveyViewModel>(), targetNullValue: defaultMaximum)
			.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
		stepper.BindingContext = new Answer { Stars = 40 };
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel(), Content = new VerticalStackLayout { stepper } });

		// Act
		stepper.BindingContext = answer;

		// Assert
		Assert.That((answer.Stars, stepper.Value), Is.EqualTo((180d, defaultMaximum)));
	}

	// .NET MAUI uses only the fallback value for a limit whose getter or converter throws
	[TestCase(100d, null, 100d)]
	[TestCase(null, 100d, 180d)]
	public void ConverterOfTheMaximumThrows_FallbackOrTargetNullValueEqualsTheDefault_OnlyTheFallbackValueIsTheLimit(double? fallbackValue, double? targetNullValue, double expectedStars)
	{
		// Arrange
		const double defaultMaximum = 100;
		var answer = new Answer { Stars = 180 };
		var stepper = new Stepper()
			.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.MaximumText, convert: static double? (string? text) => double.Parse(text ?? string.Empty, CultureInfo.InvariantCulture), source: Relative.AncestorBindingContext<SurveyViewModel>(), fallbackValue: fallbackValue, targetNullValue: targetNullValue)
			.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
		stepper.BindingContext = new Answer { Stars = 40 };
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel(), Content = new VerticalStackLayout { stepper } });

		// Act
		stepper.BindingContext = answer;

		// Assert
		Assert.That((answer.Stars, stepper.Value), Is.EqualTo((expectedStars, defaultMaximum)));
	}

	[Test]
	public void FirstDayOfThePageCannotBeReadYet_RowGetsAnotherItem_KeepsTheItemsDateAndShowsIt([Values] bool isBoundWithASetter)
	{
		// Arrange
		var page = new SurveyViewModel();
		var nextAnswer = new Answer { Day = new DateTime(1850, 1, 1) };
		var datePicker = new DatePicker().Bind(DatePicker.MinimumDateProperty, static (SurveyViewModel survey) => survey.FirstDay!.Value, source: Relative.AncestorBindingContext<SurveyViewModel>());
		_ = isBoundWithASetter
			? datePicker.Bind(DatePicker.DateProperty, static (Answer answer) => answer.Day, static (answer, day) => answer.Day = day)
			: datePicker.BindTwoWay(DatePicker.DateProperty, static (Answer answer) => answer.Day);
		datePicker.BindingContext = new Answer { Day = new DateTime(2026, 1, 1) };
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { datePicker } });

		// Act
		datePicker.BindingContext = nextAnswer;
		page.FirstDay = new DateTime(1800, 1, 1);

		// Assert
		Assert.That((nextAnswer.Day?.Year, datePicker.Date?.Year), Is.EqualTo((1850, 1850)));
	}

	[Test]
	public void SectionBoundToAnAnswerOfThePage_MaximumCannotBeReadYet_KeepsTheAnswersValueAndShowsIt([Values] UnreadableMaximum unreadableMaximum, [Values(60, 180)] double stars, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var answer = new Answer { Stars = stars };
		var page = new SurveyViewModel { SelectedAnswer = answer };
		var stepper = CreateStepperWithAnUnreadableMaximum(unreadableMaximum, isBoundWithASetter);
		_ = new Window(new SurveyPage { BindingContext = page, Content = CreateSectionOfTheSelectedAnswer(stepper) });

		// Act
		LoadUnreadableMaximum(page);

		// Assert
		Assert.That((answer.Stars, stepper.Value), Is.EqualTo((stars, stars)));
	}

	[Test]
	public void ValueReadThroughThePage_MaximumFromTheViewModelArrivesAfterIt_KeepsTheItemsValueAndShowsIt()
	{
		// Arrange
		var answer = new Answer { Stars = 80 };
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: Relative.AncestorBindingContext<SurveyViewModel>())
			.Bind(Slider.ValueProperty,
				static (ContentPage page) => page.BindingContext is SurveyViewModel { SelectedAnswer: Answer selected } ? selected.Stars : 0,
				[
					(static page => page, nameof(BindableObject.BindingContext)),
					(static page => page.BindingContext, nameof(SurveyViewModel.SelectedAnswer)),
					(static page => (page.BindingContext as SurveyViewModel)?.SelectedAnswer, nameof(Answer.Stars))
				],
				static (ContentPage page, double stars) =>
				{
					if (page.BindingContext is SurveyViewModel { SelectedAnswer: Answer selected })
					{
						selected.Stars = stars;
					}
				},
				source: Relative.Ancestor<ContentPage>());
		var page = new SurveyPage { Content = new VerticalStackLayout { slider } };
		_ = new Window(page);

		// Act
		page.BindingContext = new SurveyViewModel { Maximum = 100, SelectedAnswer = answer };

		// Assert
		Assert.That((answer.Stars, slider.Value), Is.EqualTo((80d, 80d)));
	}

	[Test]
	public void MaximumOfThePageIsNull_UserEdits_WritesTheEdit([Values(80, 180)] double stars, [Values] bool isBoundWithASetter)
	{
		// Arrange
		var answer = new Answer { Stars = stars };
		var stepper = new Stepper().Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Cap, source: Relative.AncestorBindingContext<SurveyViewModel>());
		_ = isBoundWithASetter
			? stepper.Bind(Stepper.ValueProperty, static (Answer answer) => answer.Stars, static (answer, stars) => answer.Stars = stars)
			: stepper.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
		stepper.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = new SurveyViewModel(), Content = new VerticalStackLayout { stepper } });

		// Act
		var starsBeforeTheEdit = answer.Stars;
		stepper.Value = 90;

		// Assert
		Assert.That((starsBeforeTheEdit, answer.Stars, stepper.Value), Is.EqualTo((stars, 90d, 90d)));
	}

	[Test]
	public void MaximumOfThePageDropsToTheDefault_ChangesTheItemAsDotNetMauiDoes([Values] bool isLimitFromAnAncestor, [Values] bool isBoundWithASetter)
	{
		// Arrange
		const double defaultMaximum = 100;
		var page = new SurveyViewModel { Maximum = 200 };
		var answer = new PlainAnswer { Stars = 150 };
		var stepper = CreateStepperWithAPageMaximum(page, isLimitFromAnAncestor, isBoundWithASetter);
		stepper.BindingContext = answer;
		_ = new Window(new SurveyPage { BindingContext = page, Content = new VerticalStackLayout { stepper } });

		// Act
		page.Maximum = defaultMaximum;

		// Assert
		Assert.That((answer.Stars, stepper.Value), Is.EqualTo((defaultMaximum, defaultMaximum)));
	}

	static VerticalStackLayout CreateSectionOfTheSelectedAnswer(params ReadOnlySpan<View> controls)
	{
		var section = new VerticalStackLayout();
		foreach (var control in controls)
		{
			section.Add(control);
		}

		return section.Bind(BindableObject.BindingContextProperty, static (SurveyViewModel survey) => survey.SelectedAnswer);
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

	static Stepper CreateStepperWithAPageMaximum(SurveyViewModel page, bool isLimitFromAnAncestor, bool isBoundWithASetter)
	{
		BindingSource<SurveyViewModel>? source = isLimitFromAnAncestor ? Relative.AncestorBindingContext<SurveyViewModel>() : page;
		var stepper = new Stepper().Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: source);

		return isBoundWithASetter
			? stepper.Bind(Stepper.ValueProperty, static (PlainAnswer answer) => answer.Stars, static (answer, stars) => answer.Stars = stars)
			: stepper.BindTwoWay(Stepper.ValueProperty, static (PlainAnswer answer) => answer.Stars);
	}

	static Stepper CreateStepperWithAnUnreadableMaximum(UnreadableMaximum unreadableMaximum, bool isBoundWithASetter)
	{
		var source = Relative.AncestorBindingContext<SurveyViewModel>();
		var stepper = new Stepper();
		_ = unreadableMaximum switch
		{
			UnreadableMaximum.HighestOfAnEmptyList => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Answers.Max(static answer => answer.Stars), [(static survey => survey, nameof(SurveyViewModel.Answers))], source: source),
			UnreadableMaximum.ConverterThrows => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.MaximumText, convert: static double? (string? text) => double.Parse(text ?? string.Empty, CultureInfo.InvariantCulture), source: source),
			_ => stepper.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Cap!.Value, source: source)
		};

		return isBoundWithASetter
			? stepper.Bind(Stepper.ValueProperty, static (Answer answer) => answer.Stars, static (answer, stars) => answer.Stars = stars)
			: stepper.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
	}

	static void LoadUnreadableMaximum(SurveyViewModel page)
	{
		page.Cap = 200;
		page.Answers = [new Answer { Stars = 200 }];
		page.MaximumText = "200";
	}

	static Slider CreateLimitedSlider(FirstPageValue firstPageValue, bool isBoundWithASetter)
	{
		var slider = new Slider();
		_ = firstPageValue switch
		{
			FirstPageValue.Minimum => slider.Bind(Slider.MinimumProperty, static (SurveyViewModel survey) => survey.Minimum, source: Relative.AncestorBindingContext<SurveyViewModel>()),
			FirstPageValue.MinimumTrackColor => slider.Bind(Slider.MinimumTrackColorProperty, static (SurveyViewModel survey) => survey.Accent, source: Relative.AncestorBindingContext<SurveyViewModel>()),
			_ => slider.Bind(VisualElement.IsEnabledProperty, static (SurveyViewModel survey) => survey.CanAnswer, source: Relative.AncestorBindingContext<SurveyViewModel>())
		};

		return BindStars(
			slider.Bind(Slider.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: Relative.AncestorBindingContext<SurveyViewModel>()),
			isBoundWithASetter);
	}

	static Slider BindStars(Slider slider, bool isBoundWithASetter) => isBoundWithASetter
		? slider.Bind(Slider.ValueProperty, static (Answer answer) => answer.Stars, static (answer, stars) => answer.Stars = stars)
		: slider.BindTwoWay(Slider.ValueProperty, static (Answer answer) => answer.Stars);

	static DatePicker CreateLimitedDatePicker(bool isMinimumBoundFirst, bool isBoundWithASetter)
	{
		var source = Relative.AncestorBindingContext<SurveyViewModel>();
		var datePicker = new DatePicker();
		if (isMinimumBoundFirst)
		{
			datePicker.Bind(DatePicker.MinimumDateProperty, static (SurveyViewModel survey) => survey.FirstDay, source: source);
		}

		datePicker.Bind(DatePicker.MaximumDateProperty, static (SurveyViewModel survey) => survey.LastDay, source: source);
		if (!isMinimumBoundFirst)
		{
			datePicker.Bind(DatePicker.MinimumDateProperty, static (SurveyViewModel survey) => survey.FirstDay, source: source);
		}

		return isBoundWithASetter
			? datePicker.Bind(DatePicker.DateProperty, static (Answer answer) => answer.Day, static (answer, day) => answer.Day = day)
			: datePicker.BindTwoWay(DatePicker.DateProperty, static (Answer answer) => answer.Day);
	}

	static SurveyViewModel CreateSurveyWithLimitsAndChoices()
		=> new() { Maximum = 100, FirstDay = new DateTime(1850, 1, 1), LastDay = DateTime.MaxValue, Choices = ["a", "b"] };

	static Answer CreateAnswerInsideThoseLimits() => new() { Stars = 80, Choice = "b", Day = new DateTime(1850, 1, 1) };

	static VerticalStackLayout CreateLimitedRow(SurveyViewModel survey)
	{
		var stepper = new Stepper()
			.Bind(Stepper.MaximumProperty, static (SurveyViewModel survey) => survey.Maximum, source: Relative.AncestorBindingContext<SurveyViewModel>())
			.BindTwoWay(Stepper.ValueProperty, static (Answer answer) => answer.Stars);
		return new VerticalStackLayout
		{
			CreateLimitedSlider(FirstPageValue.Minimum, isBoundWithASetter: true),
			stepper,
			BindChoice(CreatePicker(survey, isRelative: true), isBoundWithASetter: true),
			CreateLimitedDatePicker(isMinimumBoundFirst: true, isBoundWithASetter: true)
		};
	}

	static (double Slider, double Stepper, string? Choice, int? Year) GetShownValues(Layout row)
		=> (((Slider)row[0]).Value, ((Stepper)row[1]).Value, (string?)((Picker)row[2]).SelectedItem, ((DatePicker)row[3]).Date?.Year);

	static HorizontalStackLayout CreateSurveyRow(bool isBoundWithASetter) =>
	[
		CreateLimitedSlider(FirstPageValue.Minimum, isBoundWithASetter),
		BindChoice(CreatePicker(new SurveyViewModel(), isRelative: true), isBoundWithASetter)
	];

	static HorizontalStackLayout CreateDotNetMauiSurveyRow()
	{
		var source = new RelativeBindingSource(RelativeBindingSourceMode.FindAncestorBindingContext, typeof(SurveyViewModel));
		var slider = new Slider();
		slider.SetBinding(Slider.MinimumProperty, BindingBase.Create(static (SurveyViewModel survey) => survey.Minimum, source: source));
		slider.SetBinding(Slider.MaximumProperty, BindingBase.Create(static (SurveyViewModel survey) => survey.Maximum, source: source));
		slider.SetBinding(Slider.ValueProperty, BindingBase.Create(static (Answer answer) => answer.Stars, BindingMode.TwoWay));
		var picker = new Picker();
		picker.SetBinding(Picker.ItemsSourceProperty, BindingBase.Create(static (SurveyViewModel survey) => survey.Choices, source: source));
		picker.SetBinding(Picker.SelectedItemProperty, BindingBase.Create(static (Answer answer) => answer.Choice, BindingMode.TwoWay));

		return [slider, picker];
	}

	static Answer GetAnswerAfterTheNextSurveyIsShown(Func<View> createRow, bool areRowsRemovedFirst)
	{
		var nextAnswer = new Answer { Stars = 50, Choice = "z" };
		var rows = new VerticalStackLayout()
			.ItemTemplate(new DataTemplate(createRow))
			.Bind(BindableLayout.ItemsSourceProperty, static (SurveyViewModel survey) => survey.Answers);
		var page = new SurveyPage
		{
			BindingContext = new SurveyViewModel { Maximum = 10, Choices = ["a", "b"], Answers = [new Answer { Stars = 5, Choice = "a" }] },
			Content = rows
		};

		if (areRowsRemovedFirst)
		{
			page.BindingContext = null;
		}

		page.BindingContext = new SurveyViewModel { Maximum = 100, Choices = ["w", "x", "y", "z"], Answers = [nextAnswer] };

		return nextAnswer;
	}

	static void AddRowAndHandler(VerticalStackLayout rows, Picker picker, bool isOnThePageFirst)
	{
		if (isOnThePageFirst)
		{
			rows.Add(picker);
		}

		picker.Handler = CreateViewHandler<PickerHandlerStub>(picker);
		if (!isOnThePageFirst)
		{
			rows.Add(picker);
		}
	}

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

	internal sealed class SurveyViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string? Question { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Question))); } }
		public double Minimum { get; init; }
		public double Maximum { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Maximum))); } } = 1;
		public int WholeMaximum { get; init; }
		public double? Cap { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Cap))); } }
		public string? MinimumText { get; init; }
		public string? MaximumText { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(MaximumText))); } }
		public Color? Accent { get; init; }
		public bool CanAnswer { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(CanAnswer))); } } = true;
		public DateTime? FirstDay { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(FirstDay))); } }
		public DateTime? LastDay { get; init; }
		public IReadOnlyList<Answer> Answers { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Answers))); } } = [];
		public Answer? SelectedAnswer { get; set; }

		public ObservableCollection<string> Choices { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Choices))); } } = [];
	}

	internal sealed class AppViewModel
	{
		public bool CanEdit { get; init; } = true;
	}

	internal sealed class RatingViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public ObservableCollection<int> Ratings { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Ratings))); } } = [];
	}

	internal sealed class PlainAnswer
	{
		public double Stars { get; set; }
	}

	internal sealed class Answer : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string? Choice { get; set { field = value; OnPropertyChanged(); } }
		public int Index { get; set { field = value; OnPropertyChanged(); } }
		public double Stars { get; set { field = value; OnPropertyChanged(); } }
		public DateTime? Day { get; set { field = value; OnPropertyChanged(); } }

		void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new(propertyName));
	}

	// An element holds its parent weakly, so without this a garbage collection could take the page away in the middle of a test
	sealed class SurveyPage : ContentPage
	{
		static SurveyPage? shownPage;

		public SurveyPage() => shownPage = this;
	}

	// Lowers its value together with its maximum, as some rating controls do
	sealed class RatingStub : View
	{
		public static readonly BindableProperty MaximumRatingProperty = BindableProperty.Create(nameof(MaximumRating), typeof(double), typeof(RatingStub), 5d,
			propertyChanged: static (bindable, _, _) => bindable.CoerceValue(RatingProperty));

		public static readonly BindableProperty RatingProperty = BindableProperty.Create(nameof(Rating), typeof(double), typeof(RatingStub), 0d, BindingMode.TwoWay,
			coerceValue: static (bindable, value) => Math.Min((double)value, ((RatingStub)bindable).MaximumRating));

		public double MaximumRating { get => (double)GetValue(MaximumRatingProperty); set => SetValue(MaximumRatingProperty, value); }
		public double Rating { get => (double)GetValue(RatingProperty); set => SetValue(RatingProperty, value); }
	}

	sealed class PickerHandlerStub() : ViewHandler<IPicker, object>(new PropertyMapper<IPicker, PickerHandlerStub>(ElementMapper))
	{
		protected override object CreatePlatformView() => new();
	}

	sealed class LetterConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int index ? "abc"[index].ToString() : null;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is string letter ? "abc".IndexOf(letter, StringComparison.Ordinal) : null;
	}
}