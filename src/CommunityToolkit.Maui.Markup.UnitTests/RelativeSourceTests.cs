using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class RelativeSourceTests : BaseMarkupTestFixture
{
	static readonly BindableProperty sourceNoteProperty = BindableProperty.CreateAttached("SourceNote", typeof(string), typeof(RelativeSourceTests), null);

	static readonly BindableProperty copiedNoteProperty = BindableProperty.CreateAttached("CopiedNote", typeof(string), typeof(RelativeSourceTests), null);

	interface INamed
	{
		string Name { get; }
	}

	[Test]
	public void Self_ReadsAndTracksTheElement()
	{
		// Arrange
		var label = new Label { FontSize = 10 }
			.Bind(Label.TextProperty, static (Label label) => label.FontSize, convert: static (double size) => $"{size} points", source: Relative.Self);
		var firstText = label.Text;

		// Act
		label.FontSize = 20;

		// Assert
		Assert.That((firstText, label.Text), Is.EqualTo(("10 points", "20 points")));
	}

	[Test]
	public void Self_BindTwoWay_WritesToTheElement()
	{
		// Arrange
		var entry = new Entry { Placeholder = "first" }
			.BindTwoWay(Entry.TextProperty, static (Entry entry) => entry.Placeholder, source: Relative.Self);
		var firstText = entry.Text;

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That((firstText, entry.Placeholder), Is.EqualTo(("first", "typed")));
	}

	[Test]
	public void TemplatedParent_BindTwoWayInControlTemplate_WritesTheControl()
	{
		// Arrange
		var card = new CardView { Title = "first", BindingContext = new Story("unrelated") };
		card.ControlTemplate = new ControlTemplate(static () => new VerticalStackLayout
		{
			new Label(),
			new Entry().BindTwoWay(Entry.TextProperty, static (CardView card) => card.Title, source: Relative.TemplatedParent)
		});
		_ = new ContentPage { Content = card };
		var (_, entry) = GetTemplateChildren(card);
		var firstText = entry.Text;

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That((firstText, card.Title), Is.EqualTo(("first", "typed")));
	}

	[Test]
	public void Instance_BindTwoWayInAnItemRow_WritesTheObjectAndKeepsItWhenTheRowIsRecycled()
	{
		// Arrange
		var viewModel = new NewsViewModel { Filter = "kept" };
		var entry = new Entry().BindTwoWay(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, source: viewModel);
		var row = new HorizontalStackLayout { entry };
		row.BindingContext = new Story("one");
		var list = new VerticalStackLayout { row };
		_ = new NewsPage { Content = list };

		// Act
		list.Remove(row);
		row.BindingContext = new Story("two");
		list.Add(row);
		var textAfterRecycling = entry.Text;
		entry.Text = "typed";

		// Assert
		Assert.That((textAfterRecycling, viewModel.Filter), Is.EqualTo(("kept", "typed")));
	}

	[Test]
	public void Self_TwoWay_WritesToTheElement()
	{
		// Arrange
		var entry = new Entry { Placeholder = "first" }
			.Bind(Entry.TextProperty, static (Entry entry) => entry.Placeholder, static (entry, text) => entry.Placeholder = text ?? string.Empty, source: Relative.Self);
		var firstText = entry.Text;

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That((firstText, entry.Placeholder), Is.EqualTo(("first", "typed")));
	}

	[Test]
	public void TemplatedParent_InControlTemplate_ReadsAndWritesTheControl()
	{
		// Arrange
		var card = new CardView { Title = "first", BindingContext = new Story("unrelated") };
		card.ControlTemplate = new ControlTemplate(static () => new VerticalStackLayout
		{
			new Label().Bind(Label.TextProperty, static (CardView card) => card.Title, source: Relative.TemplatedParent),
			new Entry().Bind(Entry.TextProperty, static (CardView card) => card.Title, static (card, text) => card.Title = text ?? string.Empty, source: Relative.TemplatedParent)
		});
		var page = new ContentPage { Content = card };
		var (label, entry) = GetTemplateChildren(card);
		var firstText = (label.Text, entry.Text);

		// Act
		entry.Text = "typed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(firstText, Is.EqualTo(("first", "first")));
			Assert.That((page.Content, card.Title, label.Text), Is.EqualTo((card, "typed", "typed")));
		}
	}

	[Test]
	public void Ancestor_AddedToThePageLater_ReadsAndWritesThePage()
	{
		// Arrange
		var source = Relative.Ancestor<NewsPage>();
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsPage page) => page.Title, static (page, title) => page.Title = title ?? string.Empty, source: source);
		var textBeforeThePage = entry.Text;

		// Act
		var page = new NewsPage { Title = "News", Content = new VerticalStackLayout { new Border { Content = entry } } };
		var textOnThePage = entry.Text;
		page.Title = "Sport";
		var textAfterTheTitleChange = entry.Text;
		entry.Text = "typed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(textBeforeThePage, Is.Null.Or.Empty);
			Assert.That((textOnThePage, textAfterTheTitleChange, page.Title), Is.EqualTo(("News", "Sport", "typed")));
		}
	}

	[Test]
	public void Ancestor_LevelTwo_FindsTheSecondParent()
	{
		// Arrange
		var typed = new Label().Bind(Label.TextProperty, static (Layout layout) => layout.AutomationId, source: Relative.Ancestor<Layout>(2));

		// Act
		_ = new Grid { AutomationId = "outer", Children = { new ContentView { Content = new VerticalStackLayout { AutomationId = "inner", Children = { typed } } } } };

		// Assert
		Assert.That(typed.Text, Is.EqualTo("outer"));
	}

	[Test]
	public void AncestorBindingContext_InDataTemplate_BindsThePagesCommandAndTheItem()
	{
		// Arrange
		var source = Relative.AncestorBindingContext<NewsViewModel>();
		var viewModel = new NewsViewModel { Stories = [new("one"), new("two")] };
		var list = new VerticalStackLayout()
			.ItemsSource(viewModel.Stories)
			.ItemTemplate(new DataTemplate(() => new HorizontalStackLayout
			{
				new Label().Bind(Label.TextProperty, static (Story story) => story.Title),
				new Button().BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: source, parameterGetter: static (Story story) => story)
			}));
		var page = new NewsPage { Content = new ScrollView { Content = list } };

		// Act
		page.BindingContext = viewModel;
		var secondRow = (HorizontalStackLayout)list.Children[1];
		var button = (Button)secondRow.Children[1];
		button.Command?.Execute(button.CommandParameter);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((Label)secondRow.Children[0]).Text, Is.EqualTo("two"));
			Assert.That(button.Command, Is.SameAs(viewModel.OpenCommand));
			Assert.That(viewModel.Opened, Is.SameAs(viewModel.Stories[1]));
		}
	}

	[Test]
	public void AncestorBindingContext_NewViewModel_ReadsAndWritesTheNewOne()
	{
		// Arrange
		var source = Relative.AncestorBindingContext<NewsViewModel>();
		var first = new NewsViewModel { Filter = "first" };
		var second = new NewsViewModel { Filter = "second" };
		var entry = new Entry { BindingContext = new Story("own context") }
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, text) => vm.Filter = text ?? string.Empty, source: source);
		var page = new NewsPage { BindingContext = first, Content = new VerticalStackLayout { entry } };
		var firstText = entry.Text;

		// Act
		page.BindingContext = second;
		var secondText = entry.Text;
		((ITextInput)entry).Text = "typed";
		second.Filter = "changed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((firstText, secondText, entry.Text), Is.EqualTo(("first", "second", "changed")));
			Assert.That(first.Filter, Is.EqualTo("first"));
			Assert.That(second.Writes, Is.EqualTo(new[] { "second", "typed", "changed" }));
		}
	}

	[Test]
	public void AncestorBindingContext_NearerViewModelArrivesLater_DoesNotWriteIntoTheFirstOne()
	{
		// Arrange
		var pageViewModel = new NewsViewModel { Maximum = 100, Volume = 80 };
		var cardViewModel = new NewsViewModel { Maximum = 10, Volume = 5 };
		var source = Relative.AncestorBindingContext<NewsViewModel>();
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (NewsViewModel vm) => vm.Maximum, source: source)
			.Bind(Slider.ValueProperty, static (NewsViewModel vm) => vm.Volume, static (vm, volume) => vm.Volume = volume, source: source);
		var card = new ContentView { Content = new VerticalStackLayout { slider } };
		_ = new NewsPage { BindingContext = pageViewModel, Content = card };

		// Act
		card.BindingContext = cardViewModel;

		// Assert
		Assert.That((pageViewModel.Volume, cardViewModel.Volume), Is.EqualTo((80d, 5d)));
	}

	[Test]
	public void AncestorBindingContext_LevelTwo_SkipsTheNearerViewModel()
	{
		// Arrange
		var source = Relative.AncestorBindingContext<NewsViewModel>(2);
		var label = new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: source);

		// Act
		_ = new NewsPage
		{
			BindingContext = new NewsViewModel { Filter = "outer" },
			Content = new VerticalStackLayout { new ContentView { BindingContext = new NewsViewModel { Filter = "inner" }, Content = new ContentView { Content = label } } }
		};

		// Assert
		Assert.That(label.Text, Is.EqualTo("outer"));
	}

	[Test]
	public void AncestorBindingContext_LevelTwo_TwoWay_CountsAnInheritedViewModelOnce()
	{
		// Arrange
		var outerViewModel = new NewsViewModel { Filter = "outer" };
		var innerViewModel = new NewsViewModel { Filter = "inner" };
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, text) => vm.Filter = text ?? string.Empty, source: Relative.AncestorBindingContext<NewsViewModel>(2));
		_ = new NewsPage
		{
			BindingContext = outerViewModel,
			Content = new VerticalStackLayout { new ContentView { BindingContext = innerViewModel, Content = new ContentView { Content = entry } } }
		};

		// Act
		((ITextInput)entry).Text = "typed";

		// Assert
		Assert.That((outerViewModel.Filter, innerViewModel.Filter), Is.EqualTo(("typed", "inner")));
	}

	// MAUI sets the Parent of a ContentPresenter's content to the templated control, and searches the RealParent chain
	[TestCase(true)]
	[TestCase(false)]
	public void Ancestor_InAContentPresenter_TwoWay_WritesToWhatItReads(bool isBindingContext)
	{
		// Arrange
		var templateViewModel = new NewsViewModel { Filter = "template" };
		var card = new ContentView
		{
			ControlTemplate = new ControlTemplate(() => new Border { AutomationId = "border", BindingContext = templateViewModel, Content = new ContentPresenter() })
		};
		var border = (Border)((IVisualTreeElement)card).GetVisualChildren()[0];
		var entry = new Entry();
		// A layout has the card's own BindingContext, so only the parent search can go through one
		card.Content = isBindingContext ? entry : new VerticalStackLayout { entry };
		_ = new NewsPage { BindingContext = new NewsViewModel { Filter = "page" }, Content = card };

		if (isBindingContext)
		{
			entry.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, text) => vm.Filter = text ?? string.Empty, source: Relative.AncestorBindingContext<NewsViewModel>());
		}
		else
		{
			entry.Bind(Entry.TextProperty, static (Border view) => view.AutomationId, static (view, text) => view.StyleId = text, source: Relative.Ancestor<Border>());
		}

		var firstText = entry.Text;

		// Act
		((ITextInput)entry).Text = "typed";

		// Assert
		Assert.That((firstText, isBindingContext ? templateViewModel.Filter : border.StyleId), Is.EqualTo((isBindingContext ? "template" : "border", "typed")));
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public void AncestorBindingContext_TurkishDecimal_WritesTheTypedNumber()
	{
		// Arrange
		var viewModel = new NewsViewModel { Price = 3.5m };
		var entry = new Entry { BindingContext = new Story("own context") }
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Price, static (vm, price) => vm.Price = price, source: Relative.AncestorBindingContext<NewsViewModel>());
		_ = new NewsPage { BindingContext = viewModel, Content = entry };
		var firstText = entry.Text;

		// Act
		entry.Text = "4,25";

		// Assert
		Assert.That((firstText, viewModel.Price, entry.Text), Is.EqualTo(("3,5", 4.25m, "4,25")));
	}

	[Test]
	public void AncestorBindingContext_ConvertBack_WritesTheConvertedValue()
	{
		// Arrange
		var viewModel = new NewsViewModel { Filter = "a" };
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, filter) => vm.Filter = filter ?? string.Empty,
				convert: static (string? filter) => $"[{filter}]", convertBack: static (string? text) => text?.Trim('[', ']') ?? string.Empty,
				source: Relative.AncestorBindingContext<NewsViewModel>());
		_ = new NewsPage { BindingContext = viewModel, Content = entry };
		var firstText = entry.Text;

		// Act
		entry.Text = "[b]";

		// Assert
		Assert.That((firstText, viewModel.Filter), Is.EqualTo(("[a]", "b")));
	}

	[Test]
	public void AncestorBindingContext_OneWayToSource_WritesOnceTheViewModelIsFound()
	{
		// Arrange
		var viewModel = new NewsViewModel { Filter = "old" };
		var entry = new Entry { Text = "typed" }
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, filter) => vm.Filter = filter ?? string.Empty, BindingMode.OneWayToSource, source: Relative.AncestorBindingContext<NewsViewModel>());

		// Act
		_ = new NewsPage { BindingContext = viewModel, Content = entry };

		// Assert
		Assert.That(viewModel.Filter, Is.EqualTo("typed"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AncestorBindingContext_PickerItemsChangeWithTheViewModel_LeavesTheOldViewModelAlone(bool isRelative)
	{
		// Arrange
		var first = new NewsViewModel { Choices = ["a", "b", "c"], SelectedIndex = 2 };
		var second = new NewsViewModel { Choices = ["x"], SelectedIndex = 0 };
		BindingSource<NewsViewModel>? source = null;
		if (isRelative)
		{
			source = Relative.AncestorBindingContext<NewsViewModel>();
		}
		var picker = new Picker()
			.Bind(Picker.ItemsSourceProperty, static (NewsViewModel vm) => vm.Choices, source: source)
			.Bind(Picker.SelectedIndexProperty, static (NewsViewModel vm) => vm.SelectedIndex, static (vm, index) => vm.SelectedIndex = index, source: source);
		var page = new NewsPage { BindingContext = first, Content = new VerticalStackLayout { picker } };

		// Act
		page.BindingContext = second;

		// Assert
		Assert.That((first.SelectedIndex, second.SelectedIndex, picker.SelectedIndex), Is.EqualTo((2, 0, 0)));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AncestorBindingContext_SliderMaximumShrinksWithTheViewModel_LeavesTheOldViewModelAlone(bool isRelative)
	{
		// Arrange
		var first = new NewsViewModel { Maximum = 100, Volume = 80 };
		var second = new NewsViewModel { Maximum = 10, Volume = 5 };
		BindingSource<NewsViewModel>? source = null;
		if (isRelative)
		{
			source = Relative.AncestorBindingContext<NewsViewModel>();
		}
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (NewsViewModel vm) => vm.Maximum, source: source)
			.Bind(Slider.ValueProperty, static (NewsViewModel vm) => vm.Volume, static (vm, volume) => vm.Volume = volume, source: source);
		var page = new NewsPage { BindingContext = first, Content = new VerticalStackLayout { slider } };

		// Act
		page.BindingContext = second;

		// Assert
		Assert.That((first.Volume, second.Volume), Is.EqualTo((80d, 5d)));
	}

	[TestCase(true, false)]
	[TestCase(false, false)]
	[TestCase(true, true)]
	[TestCase(false, true)]
	public void AncestorLimit_InAnItemRow_KeepsTheItemsValueWhileTheRowIsAdded(bool isBindingContext, bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var ratings = new[] { new Rating { Stars = 80 }, new Rating { Stars = 60 } };
		var list = new VerticalStackLayout()
			.ItemTemplate(new DataTemplate(() =>
			{
				var slider = new Slider();
				_ = isBindingContext
					? slider.Bind(Slider.MaximumProperty, static (NewsViewModel vm) => vm.Maximum, source: Relative.AncestorBindingContext<NewsViewModel>())
					: slider.Bind(Slider.MaximumProperty, static (NewsPage page) => page.MaximumStars, source: Relative.Ancestor<NewsPage>());
				return isBoundWithASetter
					? slider.Bind(Slider.ValueProperty, static (Rating rating) => rating.Stars, static (rating, stars) => rating.Stars = stars)
					: slider.BindTwoWay(Slider.ValueProperty, static (Rating rating) => rating.Stars);
			}));
		_ = new NewsPage { BindingContext = new NewsViewModel { Maximum = 100 }, Content = list };

		// Act
		list.ItemsSource(ratings);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(ratings.Select(static rating => rating.Stars), Is.EqualTo(new[] { 80d, 60d }));
			Assert.That(list.Children.Cast<Slider>().Select(static slider => slider.Value), Is.EqualTo(new[] { 80d, 60d }));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	[Test]
	public void AncestorItemsSource_ItemMovedAndRemoved_KeepsEveryItemsChoice()
	{
		// Arrange
		var ratings = new ObservableCollection<Rating> { new() { Choice = "a" }, new() { Choice = "b" }, new() { Choice = "c" } };
		var allRatings = ratings.ToList();
		var list = new VerticalStackLayout()
			.ItemsSource(ratings)
			.ItemTemplate(new DataTemplate(static () => CreateChoicePicker()));
		_ = new NewsPage { BindingContext = new NewsViewModel { Choices = ["a", "b", "c"] }, Content = list };

		// Act
		ratings.Move(0, 2);
		ratings.RemoveAt(0);

		// Assert
		Assert.That(allRatings.Select(static rating => rating.Choice), Is.EqualTo(new[] { "a", "b", "c" }));
	}

	// Android's CollectionView removes a row while it still has its item, and gives it the next item before it adds it again
	[TestCase(false)]
	[TestCase(true)]
	public void AncestorItemsSource_RowRecycledForAnotherItem_KeepsBothItemsAndShowsTheNewOne(bool isBoundWithASetter)
	{
		// Arrange
		var (first, second) = (new Rating { Choice = "c" }, new Rating { Choice = "b" });
		var picker = CreateChoicePicker(isBoundWithASetter);
		picker.BindingContext = first;
		var list = new VerticalStackLayout { picker };
		_ = new NewsPage { BindingContext = new NewsViewModel { Choices = ["a", "b", "c"] }, Content = list };

		// Act
		list.Remove(picker);
		picker.BindingContext = second;
		list.Add(picker);

		// Assert
		Assert.That((first.Choice, second.Choice, picker.SelectedItem), Is.EqualTo(("c", "b", "b")));
	}

	// Android's CollectionView can give a recycled row the same item back, without a BindingContext change
	[TestCase(false)]
	[TestCase(true)]
	public void AncestorItemsSource_RowRemovedAndAddedWithTheSameItem_ShowsTheItemsChoiceAgain(bool isBoundWithASetter)
	{
		// Arrange
		var rating = new Rating { Choice = "b" };
		var picker = CreateChoicePicker(isBoundWithASetter);
		picker.BindingContext = rating;
		var list = new VerticalStackLayout { picker };
		_ = new NewsPage { BindingContext = new NewsViewModel { Choices = ["a", "b", "c"] }, Content = list };

		// Act
		list.Remove(picker);
		list.Add(picker);

		// Assert
		Assert.That((rating.Choice, picker.SelectedItem), Is.EqualTo(("b", "b")));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AncestorItemsSource_ViewWithASourceObjectLeavesAndReturns_ShowsTheObjectsChoiceAgain(bool isBoundWithASetter)
	{
		// Arrange
		var rating = new Rating { Choice = "b" };
		var picker = new Picker()
			.Bind(Picker.ItemsSourceProperty, static (NewsViewModel vm) => vm.Choices, source: Relative.AncestorBindingContext<NewsViewModel>());
		_ = isBoundWithASetter
			? picker.Bind(Picker.SelectedItemProperty, static (Rating rating) => rating.Choice, static (rating, choice) => rating.Choice = choice, source: rating)
			: picker.BindTwoWay(Picker.SelectedItemProperty, static (Rating rating) => rating.Choice, source: rating);
		var section = new VerticalStackLayout { picker };
		var layout = new VerticalStackLayout { section };
		_ = new NewsPage { BindingContext = new NewsViewModel { Choices = ["a", "b", "c"] }, Content = layout };

		// Act
		layout.Remove(section);
		layout.Add(section);

		// Assert
		Assert.That((rating.Choice, picker.SelectedItem), Is.EqualTo(("b", "b")));
	}

	[Test]
	public void OneWayToSource_SourceObjectNextToAnAncestorBinding_WritesTheFirstValueOnThePage()
	{
		// Arrange
		var rating = new Rating { Choice = "old" };
		var entry = new Entry { Text = "typed" }
			.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>())
			.Bind(Entry.TextProperty, static (Rating rating) => rating.Choice, static (rating, choice) => rating.Choice = choice, BindingMode.OneWayToSource, source: rating);

		// Act
		_ = new NewsPage { BindingContext = new NewsViewModel { Filter = "hint" }, Content = entry };

		// Assert
		Assert.That(rating.Choice, Is.EqualTo("typed"));
	}

	[Test]
	public void OneWayToSource_NextToAnAncestorSourceThatIsNull_WritesTheFirstValueOnceInAWindow()
	{
		// Arrange
		var rating = new Rating { Choice = "old" };
		var entry = new Entry { Text = "typed" }
			.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Hint, source: Relative.AncestorBindingContext<NewsViewModel>())
			.Bind(Entry.TextProperty, static (Rating rating) => rating.Choice, static (rating, choice) => rating.Choice = choice, BindingMode.OneWayToSource, source: rating);

		// Act
		_ = new Window(new NewsPage { BindingContext = new NewsViewModel(), Content = entry });

		// Assert
		Assert.That(rating.Choice, Is.EqualTo("typed"));
	}

	[Test]
	public void BindTwoWay_TextSetBeforeThePageIsShownNextToANullAncestorSource_ShowsTheItemsValueInAWindow()
	{
		// Arrange
		var rating = new Rating { Choice = "item" };
		var entry = new Entry()
			.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Hint, source: Relative.AncestorBindingContext<NewsViewModel>())
			.BindTwoWay(Entry.TextProperty, static (Rating rating) => rating.Choice, source: rating);
		entry.Text = "set by code";

		// Act
		_ = new Window(new NewsPage { BindingContext = new NewsViewModel(), Content = entry });

		// Assert
		Assert.That((rating.Choice, entry.Text), Is.EqualTo(("item", "item")));
	}

	[Test]
	public void AncestorItemsSource_BindingRemovedWhileTheRowIsOffThePage_DoesNotComeBack()
	{
		// Arrange
		var rating = new Rating { Choice = "b" };
		var picker = CreateChoicePicker();
		picker.BindingContext = rating;
		var list = new VerticalStackLayout { picker };
		_ = new NewsPage { BindingContext = new NewsViewModel { Choices = ["a", "b", "c"] }, Content = list };

		// Act
		list.Remove(picker);
		picker.RemoveTypedBinding(Picker.SelectedItemProperty);
		list.Add(picker);
		picker.SelectedItem = "c";

		// Assert
		Assert.That(rating.Choice, Is.EqualTo("b"));
	}

	[TestCase(ReplacingBind.Binding)]
	[TestCase(ReplacingBind.MultiBinding)]
	[TestCase(ReplacingBind.Path)]
	public void BindAgainWhileTheRowIsOffThePage_LeavesTheOldItemAlone(ReplacingBind replacingBind)
	{
		// Arrange
		var first = new Rating { Stars = 80 };
		var second = new Rating { Stars = 30 };
		var otherItem = new Binding(nameof(Rating.Stars), BindingMode.TwoWay, source: second);
		var slider = new Slider { BindingContext = first }
			.Bind(Slider.MaximumProperty, static (NewsPage page) => page.MaximumStars, source: Relative.Ancestor<NewsPage>())
			.BindTwoWay(Slider.ValueProperty, static (Rating rating) => rating.Stars);
		var list = new VerticalStackLayout { slider };
		_ = new NewsPage { Content = list };

		// Act
		list.Remove(slider);
		_ = replacingBind switch
		{
			ReplacingBind.MultiBinding => slider.Bind(Slider.ValueProperty, otherItem, otherItem, static ((double First, double Second) values) => values.First, static (double value) => (value, value), mode: BindingMode.TwoWay),
			ReplacingBind.Path => slider.Bind(Slider.ValueProperty, nameof(Rating.Stars), BindingMode.TwoWay, source: second),
			_ => slider.Bind(Slider.ValueProperty, otherItem)
		};
		list.Add(slider);
		var shownValue = slider.Value;
		slider.Value = 20;

		// Assert
		Assert.That((shownValue, first.Stars), Is.EqualTo((30d, 80d)));
	}

	[TestCase(ReplacingBind.Binding)]
	[TestCase(ReplacingBind.MultiBinding)]
	[TestCase(ReplacingBind.Path)]
	public void AncestorSourceReplacedOutsideAWindow_EditOfTheItem_IsWritten(ReplacingBind replacingBind)
	{
		// Arrange
		var rating = new Rating { Choice = "a" };
		var hint = new Binding(nameof(Rating.Choice), source: rating);
		var entry = new Entry { BindingContext = rating }
			.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Hint, source: Relative.AncestorBindingContext<NewsViewModel>())
			.BindTwoWay(Entry.TextProperty, static (Rating rating) => rating.Choice);

		// Act
		_ = replacingBind switch
		{
			ReplacingBind.MultiBinding => entry.Bind(Entry.PlaceholderProperty, hint, hint, static ((string? First, string? Second) values) => values.First),
			ReplacingBind.Path => entry.Bind(Entry.PlaceholderProperty, nameof(Rating.Choice), source: rating),
			_ => entry.Bind(Entry.PlaceholderProperty, hint)
		};
		entry.Text = "typed";

		// Assert
		Assert.That(rating.Choice, Is.EqualTo("typed"));
	}

	[TestCase(nameof(NewsViewModel.Hint), "typed")]
	[TestCase(null, "a")]
	public void AncestorCommandReplacedByAPathOutsideAWindow_EditOfTheItem_IsWrittenOnceNoAncestorSourceIsLeft(string? parameterPath, string expectedChoice)
	{
		// Arrange
		var rating = new Rating { Choice = "a" };
		var viewModel = new NewsViewModel();
		var entry = new Entry { BindingContext = rating }
			.BindCommand(
				static (NewsViewModel vm) => vm.OpenCommand,
				source: Relative.AncestorBindingContext<NewsViewModel>(),
				parameterGetter: static (NewsViewModel vm) => vm.Hint,
				parameterSource: Relative.AncestorBindingContext<NewsViewModel>())
			.BindTwoWay(Entry.TextProperty, static (Rating rating) => rating.Choice);

		// Act
		entry.BindCommand(nameof(NewsViewModel.OpenCommand), source: viewModel, parameterPath: parameterPath, parameterSource: viewModel);
		entry.Text = "typed";

		// Assert
		Assert.That(rating.Choice, Is.EqualTo(expectedChoice));
	}

	[Test]
	public void AncestorSourceNotFoundOnThePage_EditOfTheItem_IsWritten()
	{
		// Arrange
		var rating = new Rating { Choice = "a" };
		var entry = new Entry { BindingContext = rating }
			.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>())
			.BindTwoWay(Entry.TextProperty, static (Rating rating) => rating.Choice);
		_ = new Window(new NewsPage { Content = new VerticalStackLayout { entry } });

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That(rating.Choice, Is.EqualTo("typed"));
	}

	[Test]
	public void AncestorSourceNotFoundInATitleBar_EditOfTheItem_IsWritten()
	{
		// Arrange
		var rating = new Rating { Choice = "a" };
		var entry = new Entry { BindingContext = rating }
			.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>())
			.BindTwoWay(Entry.TextProperty, static (Rating rating) => rating.Choice);
		_ = new Window(new ContentPage()) { TitleBar = new TitleBar { Content = entry } };

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That(rating.Choice, Is.EqualTo("typed"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void RowsOwnAncestorSource_WithTheItemsSourceOfThePage_KeepsTheItemsChoice(bool isBoundWithASetter)
	{
		// Arrange
		var ratings = new[] { new Rating { Choice = "b" }, new Rating { Choice = "c" } };
		var list = new VerticalStackLayout()
			.ItemTemplate(new DataTemplate(() =>
			{
				var picker = new Picker()
					.Bind(Picker.ItemsSourceProperty, static (NewsViewModel vm) => vm.Choices, source: Relative.AncestorBindingContext<NewsViewModel>());
				_ = isBoundWithASetter
					? picker.Bind(Picker.SelectedItemProperty, static (Rating rating) => rating.Choice, static (rating, choice) => rating.Choice = choice, source: Relative.AncestorBindingContext<Rating>())
					: picker.BindTwoWay(Picker.SelectedItemProperty, static (Rating rating) => rating.Choice, source: Relative.AncestorBindingContext<Rating>());

				// The content has its own BindingContext, so the picker has to look further up for the item
				return new Grid
				{
					new VerticalStackLayout { picker }.Bind(BindableObject.BindingContextProperty, static (Rating rating) => rating.Stars)
				};
			}));
		_ = new NewsPage { BindingContext = new NewsViewModel { Choices = ["a", "b", "c"] }, Content = list };
		list.ItemsSource(ratings);
		var row = list.Children[0];

		// Act
		list.Remove(row);
		list.Insert(0, row);

		// Assert
		Assert.That(ratings.Select(static rating => rating.Choice), Is.EqualTo(new[] { "b", "c" }));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void TemplatedParentSource_WithTheMaximumOfThePage_KeepsTheItemsValue(bool isBoundWithASetter)
	{
		// Arrange
		var ratings = new[] { new Rating { Stars = 80 }, new Rating { Stars = 60 } };
		var list = new VerticalStackLayout()
			.ItemTemplate(new DataTemplate(() => new StarsCard
			{
				ControlTemplate = new ControlTemplate(() =>
				{
					var slider = new Slider()
						.Bind(Slider.MaximumProperty, static (NewsViewModel vm) => vm.Maximum, source: Relative.AncestorBindingContext<NewsViewModel>());
					return isBoundWithASetter
						? slider.Bind(Slider.ValueProperty, static (StarsCard card) => card.Stars, static (card, stars) => card.Stars = stars, source: Relative.TemplatedParent)
						: slider.BindTwoWay(Slider.ValueProperty, static (StarsCard card) => card.Stars, source: Relative.TemplatedParent);
				})
			}.BindTwoWay(StarsCard.StarsProperty, static (Rating rating) => rating.Stars)));
		_ = new NewsPage { BindingContext = new NewsViewModel { Maximum = 100 }, Content = list };

		// Act
		list.ItemsSource(ratings);

		// Assert
		Assert.That(ratings.Select(static rating => rating.Stars), Is.EqualTo(new[] { 80d, 60d }));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AncestorSourceRemovedOrReplaced_ViewWithoutAPage_WritesTheItemAgain(bool isRemoved)
	{
		// Arrange
		var rating = new Rating { Choice = "a" };
		var entry = new Entry { BindingContext = rating }
			.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>())
			.BindTwoWay(Entry.TextProperty, static (Rating rating) => rating.Choice);

		// Act
		_ = isRemoved
			? entry.RemoveTypedBinding(Entry.PlaceholderProperty)
			: entry.Bind(Entry.PlaceholderProperty, static (NewsViewModel vm) => vm.Filter, source: new NewsViewModel());
		entry.Text = "typed";

		// Assert
		Assert.That(rating.Choice, Is.EqualTo("typed"));
	}

	[Test]
	public void AncestorBindingContext_RowRecycledForAnotherItem_KeepsThePagesValueAndTakesTheNewItem()
	{
		// Arrange
		var viewModel = new NewsViewModel { Filter = "kept" };
		var entry = new Entry().BindTwoWay(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>());
		var button = new Button().BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.AncestorBindingContext<NewsViewModel>(), parameterGetter: static (Story story) => story);
		var row = new HorizontalStackLayout { entry, button };
		row.BindingContext = new Story("one");
		var list = new VerticalStackLayout { row };
		_ = new NewsPage { BindingContext = viewModel, Content = list };
		var secondStory = new Story("two");

		// Act
		list.Remove(row);
		row.BindingContext = secondStory;
		list.Add(row);
		var textAfterRecycling = entry.Text;
		entry.Text = "typed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((textAfterRecycling, viewModel.Filter), Is.EqualTo(("kept", "typed")));
			Assert.That((button.Command, button.CommandParameter), Is.EqualTo((viewModel.OpenCommand, secondStory)));
		}
	}

	[Test]
	public void AncestorOfATypeDerivedFromTheGetters_IsRead()
	{
		// Arrange
		var fromPage = new Label().Bind(Label.TextProperty, static (ContentPage page) => page.Title, source: Relative.Ancestor<NewsPage>());
		var fromInterface = new Label().Bind(Label.TextProperty, static (INamed named) => named.Name, source: Relative.AncestorBindingContext<NewsViewModel>());

		// Act
		_ = new NewsPage { Title = "News", BindingContext = new NewsViewModel(), Content = new VerticalStackLayout { fromPage, fromInterface } };

		// Assert
		Assert.That((fromPage.Text, fromInterface.Text), Is.EqualTo(("News", "name")));
	}

	[Test]
	public void AncestorOfABaseTypeOfTheGetters_Throws()
	{
		// Act & Assert
		var exception = Assert.Throws<ArgumentException>(() => new Label().Bind(Label.TextProperty, static (NewsPage page) => page.Title, source: Relative.Ancestor<ContentPage>()));
		Assert.That(exception?.ParamName, Is.EqualTo("source"));
	}

	[Test]
	public void EveryBindOverload_ReadsItsSource([Values] bool isRelative)
	{
		// Arrange
		var viewModel = new NewsViewModel { Filter = "a" };
		BindingSource<NewsViewModel>? source = isRelative ? Relative.AncestorBindingContext<NewsViewModel>() : viewModel;
		var converter = new SameValueConverter();
		(Func<NewsViewModel, object?>, string)[] handlers = [(static vm => vm, nameof(NewsViewModel.Filter))];

		// Act
		Label[] labels =
		[
			new Label().Bind(static (NewsViewModel vm) => vm.Filter, source: source),
			new Label().Bind(static (NewsViewModel vm) => vm.Filter, convert: static (string? filter) => filter, source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, convert: static (string? filter) => filter, source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, converter: converter, targetNullValue: "", source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, convert: static (string? filter, int _) => filter, converterParameter: 1, source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, converter: converter, converterParameter: 1, targetNullValue: "", source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, handlers, source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, handlers, convert: static (string? filter) => filter, source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, handlers, convert: static (string? filter, int _) => filter, converterParameter: 1, source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, handlers, converter: converter, targetNullValue: "", source: source),
			new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, handlers, converter: converter, converterParameter: 1, targetNullValue: "", source: source)
		];
		_ = new NewsPage { BindingContext = isRelative ? viewModel : null, Content = CreateLayout(labels) };

		// Assert
		Assert.That(labels.Select(static label => label.Text), Is.All.EqualTo("a"));
	}

	[Test]
	public void EveryCommandAndGestureOverload_ReadsItsSourceAndParameterSource([Values] bool isRelative)
	{
		// Arrange
		var viewModel = new NewsViewModel();
		var story = new Story("one");
		BindingSource<NewsViewModel>? source = isRelative ? Relative.AncestorBindingContext<NewsViewModel>() : viewModel;
		BindingSource<Story>? parameterSource = isRelative ? Relative.AncestorBindingContext<Story>() : story;
		(Func<NewsViewModel, object?>, string)[] handlers = [(static vm => vm, nameof(NewsViewModel.OpenCommand))];
		(Func<Story, object?>, string)[] parameterHandlers = [(static story => story, nameof(Story.Title))];

		// Act
		View[] views =
		[
			new Button().BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: source),
			new Button().BindCommand(static (NewsViewModel vm) => vm.OpenCommand, handlers, source: source),
			new Label().BindTapGesture(static (NewsViewModel vm) => vm.OpenCommand, source: source),
			new Label().BindTapGesture(static (NewsViewModel vm) => vm.OpenCommand, handlers, source: source),
			new Label().BindSwipeGesture(static (NewsViewModel vm) => vm.OpenCommand, source: source),
			new Label().BindSwipeGesture(static (NewsViewModel vm) => vm.OpenCommand, handlers, source: source)
		];
		View[] viewsWithParameter =
		[
			new Button().BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: source, parameterGetter: static (Story story) => story.Title, parameterSource: parameterSource),
			new Button().BindCommand(static (NewsViewModel vm) => vm.OpenCommand, handlers, source: source, parameterGetter: static (Story story) => story.Title, parameterHandlers: parameterHandlers, parameterSource: parameterSource),
			new Label().BindTapGesture(static (NewsViewModel vm) => vm.OpenCommand, source: source, parameterGetter: static (Story story) => story.Title, parameterSource: parameterSource),
			new Label().BindTapGesture(static (NewsViewModel vm) => vm.OpenCommand, handlers, source: source, parameterGetter: static (Story story) => story.Title, parameterHandlers: parameterHandlers, parameterSource: parameterSource),
			new Label().BindSwipeGesture(static (NewsViewModel vm) => vm.OpenCommand, source: source, parameterGetter: static (Story story) => story.Title, parameterSource: parameterSource),
			new Label().BindSwipeGesture(static (NewsViewModel vm) => vm.OpenCommand, handlers, source: source, parameterGetter: static (Story story) => story.Title, parameterHandlers: parameterHandlers, parameterSource: parameterSource)
		];
		_ = new NewsPage
		{
			BindingContext = isRelative ? viewModel : null,
			Content = new ContentView { BindingContext = isRelative ? story : null, Content = CreateLayout([.. views, .. viewsWithParameter]) }
		};

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(views.Select(GetCommandAndParameter), Is.All.EqualTo((viewModel.OpenCommand, (object?)null)));
			Assert.That(viewsWithParameter.Select(GetCommandAndParameter), Is.All.EqualTo((viewModel.OpenCommand, (object?)"one")));
		}
	}

	[Test]
	public void AncestorBindingContext_OnTapGesture_FindsThePagesViewModel()
	{
		// Arrange
		var viewModel = new NewsViewModel();
		var story = new Story("one");
		var label = new Label { BindingContext = story }
			.BindTapGesture(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.AncestorBindingContext<NewsViewModel>(), parameterGetter: static (Story story) => story);

		// Act
		_ = new NewsPage { BindingContext = viewModel, Content = new VerticalStackLayout { label } };
		var tapGesture = (TapGestureRecognizer)label.GestureRecognizers[0];

		// Assert
		Assert.That((tapGesture.Command, tapGesture.CommandParameter), Is.EqualTo((viewModel.OpenCommand, story)));
	}

	[Test]
	public void Self_OnTapGesture_IsTheRecognizer()
	{
		// Arrange
		var command = new Command(static () => { });

		// Act
		var exception = Assert.Throws<ArgumentException>(() => new Button { Command = command }.BindTapGesture(static (Button button) => button.Command, source: Relative.Self));

		// Assert
		Assert.That(exception?.Message, Does.Contain(nameof(TapGestureRecognizer)));
	}

	[Test]
	public void RelativeSourceThatCannotSupplyTheGetter_ThrowsAndNamesTheParameter()
	{
		// Arrange
		var button = new Button();

		// Act
		var wrongParameterSource = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, parameterGetter: static (Story story) => story, parameterSource: Relative.Self));
		var wrongHandlersParameterSource = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, [(static vm => vm, nameof(NewsViewModel.OpenCommand))], parameterGetter: static (Story story) => story, parameterHandlers: [(static story => story, nameof(Story.Title))], parameterSource: Relative.Self));
		var wrongSelf = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.Self));
		var ancestorElement = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.Ancestor<Grid>()));
		var otherAncestorType = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.AncestorBindingContext<Story>()));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(wrongParameterSource?.ParamName, Is.EqualTo("parameterSource"));
			Assert.That(wrongHandlersParameterSource?.ParamName, Is.EqualTo("parameterSource"));
			Assert.That(wrongSelf?.ParamName, Is.EqualTo("source"));
			Assert.That(ancestorElement?.ParamName, Is.EqualTo("source"));
			Assert.That(otherAncestorType?.ParamName, Is.EqualTo("source"));
			Assert.That(button.IsSet(Button.CommandProperty), Is.False);
		}
	}

	[Test]
	public void BindTwoWay_SourceThatCannotSupplyTheLambda_DoesNotTalkAboutAGetter()
	{
		// Arrange
		var entry = new Entry();

		// Act
		var wrongSelf = Assert.Throws<ArgumentException>(() => entry.BindTwoWay(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.Self));
		var otherAncestorType = Assert.Throws<ArgumentException>(() => entry.BindTwoWay(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<Story>()));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(wrongSelf?.Message, Does.Contain("but the lambda takes a").And.Not.Contains("getter"));
			Assert.That(otherAncestorType?.Message, Does.Contain("but the lambda takes a").And.Not.Contains("getter"));
		}
	}

	[TestCase(0)]
	[TestCase(-1)]
	public void Level_BelowOne_Throws(int level)
	{
		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => Relative.Ancestor<Grid>(level));
			Assert.Throws<ArgumentOutOfRangeException>(() => Relative.AncestorBindingContext<NewsViewModel>(level));
		}
	}

	[Test]
	public void NoAncestorFound_ShowsTheDefaultValueWithoutAnError()
	{
		// Arrange
		var label = new Label { BindingContext = new Story("own context") }
			.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>());

		// Act
		_ = new NewsPage { BindingContext = new Story("wrong"), Content = label };

		// Assert
		Assert.That(label.Text, Is.Null.Or.Empty);
	}

	[Test]
	public void RelativeSource_WithBindingContextOfAnotherType_IsNotChecked()
	{
		// Arrange
		var label = new Label { BindingContext = new Story("own context") };

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.DoesNotThrow(() => label.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>()));
			Assert.DoesNotThrow(() => label.BindingContext = new Story("another"));
			Assert.Throws<InvalidOperationException>(() => label.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: null));
		}
	}

	[Test]
	public void RelativeSource_AfterBindingContextBinding_RemovesTheCheck()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter);

		// Act
		label.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>());

		// Assert
		Assert.DoesNotThrow(() => label.BindingContext = new Story("one"));
	}

	[Test]
	public void Self_BindOnSearchHandler_TracksTheHandler()
	{
		// Arrange
		var searchHandler = new SearchHandler { Query = "first" }
			.Bind(SearchHandler.CommandParameterProperty, static (SearchHandler handler) => handler.Query, source: Relative.Self);
		var firstParameter = searchHandler.CommandParameter;

		// Act
		searchHandler.Query = "second";

		// Assert
		Assert.That((firstParameter, searchHandler.CommandParameter), Is.EqualTo(((object?)"first", (object?)"second")));
	}

	[Test]
	public void Self_BindTwoWayOnSearchHandler_WritesToTheHandler()
	{
		// Arrange
		var searchHandler = new SearchHandler { Placeholder = "first" }
			.BindTwoWay(SearchHandler.QueryProperty, static (SearchHandler handler) => handler.Placeholder, source: Relative.Self);
		var firstQuery = searchHandler.Query;

		// Act
		searchHandler.Query = "typed";

		// Assert
		Assert.That((firstQuery, searchHandler.Placeholder), Is.EqualTo(("first", "typed")));
	}

	[Test]
	public void Self_BindCommandParameterSourceOnSearchHandler_TracksTheHandler()
	{
		// Arrange
		var viewModel = new NewsViewModel();
		var searchHandler = new SearchHandler { Query = "first" }
			.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: viewModel, parameterGetter: static (SearchHandler handler) => handler.Query, parameterSource: Relative.Self);
		var firstParameter = searchHandler.CommandParameter;

		// Act
		searchHandler.Query = "second";

		// Assert
		Assert.That((searchHandler.Command, firstParameter, searchHandler.CommandParameter), Is.EqualTo((viewModel.OpenCommand, (object?)"first", (object?)"second")));
	}

	[Test]
	public void Self_MultiBindOnSearchHandler_TracksTheHandler()
	{
		// Arrange
		var typedBinding = BindingBase.Create(static (SearchHandler handler) => handler.Query, source: Relative.Self);
		var pathBinding = new Binding(nameof(SearchHandler.Placeholder), source: Relative.Self);
		IList<BindingBase> bindings = [typedBinding, pathBinding];
		var searchHandler = new SearchHandler { Query = "first", Placeholder = "hint" }
			.Bind(SearchHandler.CommandParameterProperty, bindings, new FuncMultiConverter<string, string, string>(static values => $"{values.Item1} {values.Item2}"));
		var firstParameter = searchHandler.CommandParameter;

		// Act
		searchHandler.Query = "second";
		searchHandler.Placeholder = "clue";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((firstParameter, searchHandler.CommandParameter), Is.EqualTo(((object?)"first hint", (object?)"second clue")));
			Assert.That(bindings, Is.EqualTo(new BindingBase[] { typedBinding, pathBinding }));
		}
	}

	[Test]
	public void Self_TwoBindingMultiBindOnSearchHandler_TracksTheHandler()
	{
		// Arrange
		var searchHandler = new SearchHandler { Query = "first", Placeholder = "hint" }
			.Bind(
				SearchHandler.CommandParameterProperty,
				BindingBase.Create(static (SearchHandler handler) => handler.Query, source: Relative.Self),
				new Binding(nameof(SearchHandler.Placeholder), source: Relative.Self),
				convert: static ((string? Query, string? Placeholder) values) => $"{values.Query} {values.Placeholder}");
		var firstParameter = searchHandler.CommandParameter;

		// Act
		searchHandler.Query = "second";

		// Assert
		Assert.That((firstParameter, searchHandler.CommandParameter), Is.EqualTo(((object?)"first hint", (object?)"second hint")));
	}

	[Test]
	public void Self_BindingBaseOnSearchHandler_TracksTheHandler()
	{
		// Arrange
		var searchHandler = new SearchHandler { Query = "first" }
			.Bind(SearchHandler.CommandParameterProperty, BindingBase.Create(static (SearchHandler handler) => handler.Query, source: Relative.Self));
		var firstParameter = searchHandler.CommandParameter;

		// Act
		searchHandler.Query = "second";

		// Assert
		Assert.That((firstParameter, searchHandler.CommandParameter), Is.EqualTo(((object?)"first", (object?)"second")));
	}

	[Test]
	public void Self_StringPathBindsOnSearchHandler_TrackTheHandler()
	{
		// Arrange
		var plain = new SearchHandler { Query = "a" }
			.Bind(SearchHandler.CommandParameterProperty, nameof(SearchHandler.Query), source: Relative.Self);
		var converted = new SearchHandler { Query = "a" }
			.Bind(SearchHandler.CommandParameterProperty, nameof(SearchHandler.Query), convert: static (string? query) => $"{query}!", source: Relative.Self);
		var convertedWithParameter = new SearchHandler { Query = "a" }
			.Bind(SearchHandler.CommandParameterProperty, nameof(SearchHandler.Query), convert: static (string? query, string? suffix) => query + suffix, converterParameter: "?", source: Relative.Self);
		SearchHandler[] searchHandlers = [plain, converted, convertedWithParameter];

		// Act
		foreach (var searchHandler in searchHandlers)
		{
			searchHandler.Query = "b";
		}

		// Assert
		Assert.That(searchHandlers.Select(static handler => handler.CommandParameter), Is.EqualTo(new object[] { "b", "b!", "b?" }));
	}

	[Test]
	public void Self_StringPathBindCommandOnSearchHandler_TracksTheHandler()
	{
		// Arrange
		var command = new Command(static () => { });
		var searchHandler = new SearchHandler { Query = "first", ClearPlaceholderCommand = command }
			.BindCommand(nameof(SearchHandler.ClearPlaceholderCommand), source: Relative.Self, parameterPath: nameof(SearchHandler.Query), parameterSource: Relative.Self);

		// Act
		searchHandler.Query = "second";

		// Assert
		Assert.That((searchHandler.Command, searchHandler.CommandParameter), Is.EqualTo(((ICommand)command, (object?)"second")));
	}

	[TestCaseSource(nameof(BindableObjectsThatAreNotElements))]
	public void Self_TargetThatIsNotAnElement_TracksTheTarget(Func<BindableObject> createTarget)
	{
		// Arrange
		var target = createTarget();
		target.SetValue(sourceNoteProperty, "first");
		target.Bind(copiedNoteProperty, static (BindableObject bindable) => (string?)bindable.GetValue(sourceNoteProperty), [(static bindable => bindable, sourceNoteProperty.PropertyName)], source: Relative.Self);
		var firstNote = target.GetValue(copiedNoteProperty);

		// Act
		target.SetValue(sourceNoteProperty, "second");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(target, Is.Not.InstanceOf<Element>());
			Assert.That((firstNote, target.GetValue(copiedNoteProperty)), Is.EqualTo(((object?)"first", (object?)"second")));
		}
	}

	[Test]
	public void Self_TargetThatIsAnElement_KeepsTheRelativeSource()
	{
		// Arrange
		var childBinding = BindingBase.Create(static (Label label) => label.ClassId, source: Relative.Self);
		var label = new Label { ClassId = "id" };

		// Act
		label.Bind(Label.TextProperty, static (Label label) => label.ClassId, source: Relative.Self)
			.Bind(SemanticProperties.DescriptionProperty, [childBinding], new FuncMultiConverter<string, string>(static values => values[0]?.ToString() ?? string.Empty))
			.Bind(SemanticProperties.HintProperty, nameof(Label.ClassId), source: Relative.Self);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(BindingHelpers.GetTypedBinding(label, Label.TextProperty)?.Source, Is.SameAs(Relative.Self));
			Assert.That(((Microsoft.Maui.Controls.Internals.TypedBindingBase)childBinding).Source, Is.SameAs(Relative.Self));
			Assert.That(BindingHelpers.GetBinding(label, SemanticProperties.HintProperty)?.Source, Is.SameAs(Relative.Self));
		}
	}

	[Test]
	public void Self_GetterOfAnotherTypeOnSearchHandler_ThrowsWithoutSuggestingAncestor()
	{
		// Arrange
		var searchHandler = new SearchHandler();

		// Act
		var exception = Assert.Throws<ArgumentException>(() => searchHandler.Bind(SearchHandler.CommandParameterProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.Self));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(exception?.ParamName, Is.EqualTo("source"));
			Assert.That(exception?.Message, Does.Contain(nameof(SearchHandler)).And.Not.Contain("Relative.Ancestor"));
		}
	}

	[TestCase(true, "Relative.Self")]
	[TestCase(false, "such as the view model")]
	public void WrongBindingContext_OnSearchHandler_AdvisesASourceThatWorksThere(bool isGetterOfTheHandler, string advice)
	{
		// Arrange
		var searchHandler = new SearchHandler();
		if (isGetterOfTheHandler)
		{
			searchHandler.Bind(SearchHandler.CommandParameterProperty, static (SearchHandler handler) => handler.Query);
		}
		else
		{
			searchHandler.Bind(SearchHandler.CommandParameterProperty, static (NewsViewModel vm) => vm.Filter);
		}

		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => searchHandler.BindingContext = new Story("one"));

		// Assert
		Assert.That(exception?.Message, Does.Contain(advice).And.Not.Contain("Relative.Ancestor"));
	}

	[Test]
	public void AncestorBindingContext_TargetThatIsNotAnElement_Throws()
	{
		// Arrange
		var behavior = new BackButtonBehavior();

		// Act
		var exception = Assert.Throws<ArgumentException>(() => behavior.Bind(BackButtonBehavior.CommandProperty, static (NewsViewModel vm) => vm.OpenCommand, source: Relative.AncestorBindingContext<NewsViewModel>()));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(exception?.ParamName, Is.EqualTo("source"));
			Assert.That(exception?.Message, Does.Contain(nameof(BackButtonBehavior)));
		}
	}

	[Test]
	public void RelativeParameterSource_TargetThatIsNotAnElement_ThrowsBeforeTheCommandIsBound()
	{
		// Arrange
		var behavior = new BackButtonBehavior();

		// Act
		var exception = Assert.Throws<ArgumentException>(() => behavior.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: new NewsViewModel(), parameterGetter: static (Story story) => story, parameterSource: Relative.AncestorBindingContext<Story>()));

		// Assert
		Assert.That((exception?.ParamName, behavior.Command), Is.EqualTo(("parameterSource", (ICommand?)null)));
	}

	[Test]
	public void Ancestor_ViewRemovedFromThePage_LeavesThePageAlone()
	{
		// Arrange
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsPage page) => page.Title, static (page, title) => page.Title = title ?? string.Empty, source: Relative.Ancestor<NewsPage>());
		var row = new HorizontalStackLayout { entry };
		var list = new VerticalStackLayout { row };
		var page = new NewsPage { Title = "News", Content = list };

		// Act
		list.Remove(row);

		// Assert
		Assert.That(page.Title, Is.EqualTo("News"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void TemplatedParent_ViewLeavesTheTemplate_LeavesTheControlAlone(bool isTemplateReplaced)
	{
		// Arrange
		var card = new CardView { Title = "first" };
		card.ControlTemplate = new ControlTemplate(static () => new VerticalStackLayout
		{
			new Entry().Bind(Entry.TextProperty, static (CardView card) => card.Title, static (card, text) => card.Title = text ?? string.Empty, source: Relative.TemplatedParent)
		});
		_ = new ContentPage { Content = card };
		var layout = (VerticalStackLayout)((IVisualTreeElement)card).GetVisualChildren()[0];

		// Act
		if (isTemplateReplaced)
		{
			card.ControlTemplate = new ControlTemplate(static () => new Label());
		}
		else
		{
			layout.RemoveAt(0);
		}

		// Assert
		Assert.That(card.Title, Is.EqualTo("first"));
	}

	[Test]
	public void Instance_DerivedInterfaceAndNullSources_AreRead()
	{
		// Arrange
		var viewModel = new DerivedViewModel { Filter = "derived" };
		NewsViewModel? noViewModel = null;

		// Act
		var fromDerived = new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: viewModel);
		var fromInterface = new Label().Bind(Label.TextProperty, static (INamed named) => named.Name, source: viewModel);
		var fromNullVariable = new Label { BindingContext = viewModel }.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: noViewModel);

		// Assert
		Assert.That((fromDerived.Text, fromInterface.Text, fromNullVariable.Text), Is.EqualTo(("derived", "name", "derived")));
	}

	[Test]
	public void RelativeSources_WorkInMauiAndStringPathBindings()
	{
		// Arrange
		var mauiBinding = new Label();
		var stringPath = new Label().Bind(Label.TextProperty, nameof(NewsViewModel.Filter), source: Relative.AncestorBindingContext<NewsViewModel>());
		mauiBinding.SetBinding(Label.TextProperty, BindingBase.Create(static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>()));

		// Act
		_ = new NewsPage { BindingContext = new NewsViewModel { Filter = "news" }, Content = new VerticalStackLayout { mauiBinding, stringPath } };

		// Assert
		Assert.That((mauiBinding.Text, stringPath.Text), Is.EqualTo(("news", "news")));
	}

	static IEnumerable<TestCaseData> BindableObjectsThatAreNotElements()
	{
		yield return Case(nameof(SearchHandler), static () => new SearchHandler());
		yield return Case(nameof(BackButtonBehavior), static () => new BackButtonBehavior());
		yield return Case(nameof(LinearItemsLayout), static () => new LinearItemsLayout(ItemsLayoutOrientation.Vertical));
		yield return Case(nameof(Behavior), static () => new NoteBehavior());
		yield return Case(nameof(StateTrigger), static () => new StateTrigger());
		yield return Case(nameof(KeyboardAccelerator), static () => new KeyboardAccelerator());
		yield return Case(nameof(ColumnDefinition), static () => new ColumnDefinition());
		yield return Case(nameof(RowDefinition), static () => new RowDefinition());
		yield return Case(nameof(UrlWebViewSource), static () => new UrlWebViewSource());
		yield return Case("Geometry", static () => new Microsoft.Maui.Controls.Shapes.LineGeometry());
		yield return Case("Transform", static () => new Microsoft.Maui.Controls.Shapes.RotateTransform());
		yield return Case(nameof(TableSection), static () => new TableSection());

		static TestCaseData Case(string name, Func<BindableObject> createTarget) => new TestCaseData(createTarget).SetArgDisplayNames(name);
	}

	static (Label Label, Entry Entry) GetTemplateChildren(ContentView control)
	{
		var layout = (VerticalStackLayout)((IVisualTreeElement)control).GetVisualChildren()[0];
		return ((Label)layout.Children[0], (Entry)layout.Children[1]);
	}

	static Picker CreateChoicePicker() => CreateChoicePicker(isBoundWithASetter: false);

	static Picker CreateChoicePicker(bool isBoundWithASetter)
	{
		var picker = new Picker()
			.Bind(Picker.ItemsSourceProperty, static (NewsViewModel vm) => vm.Choices, source: Relative.AncestorBindingContext<NewsViewModel>());

		return isBoundWithASetter
			? picker.Bind(Picker.SelectedItemProperty, static (Rating rating) => rating.Choice, static (rating, choice) => rating.Choice = choice)
			: picker.BindTwoWay(Picker.SelectedItemProperty, static (Rating rating) => rating.Choice);
	}

	static VerticalStackLayout CreateLayout(IEnumerable<View> views)
	{
		var layout = new VerticalStackLayout();
		foreach (var view in views)
		{
			layout.Add(view);
		}

		return layout;
	}

	static (ICommand? Command, object? Parameter) GetCommandAndParameter(View view) => view switch
	{
		Button button => (button.Command, button.CommandParameter),
		{ GestureRecognizers: [TapGestureRecognizer tap] } => (tap.Command, tap.CommandParameter),
		{ GestureRecognizers: [SwipeGestureRecognizer swipe] } => (swipe.Command, swipe.CommandParameter),
		_ => (null, null)
	};

	internal sealed record Story(string Title);

	internal enum ReplacingBind
	{
		Binding,
		MultiBinding,
		Path
	}

	internal class NewsViewModel : INotifyPropertyChanged, INamed
	{
		public NewsViewModel() => OpenCommand = new Command<Story>(story => Opened = story);

		public event PropertyChangedEventHandler? PropertyChanged;

		public IReadOnlyList<Story> Stories { get; init; } = [];
		public ICommand OpenCommand { get; }
		public string Name { get; } = "name";
		public string? Hint { get; init; }
		public Story? Opened { get; private set; }
		public List<string> Writes { get; } = [];
		public List<string> Choices { get; init; } = [];
		public double Maximum { get; init; } = 1;

		public string Filter { get; set { field = value; Writes.Add(value); OnPropertyChanged(); } } = string.Empty;
		public decimal Price { get; set { field = value; OnPropertyChanged(); } }
		public int SelectedIndex { get; set { field = value; OnPropertyChanged(); } }
		public double Volume { get; set { field = value; OnPropertyChanged(); } }

		void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new(propertyName));
	}

	sealed class NoteBehavior : Behavior<View>;

	sealed class DerivedViewModel : NewsViewModel;

	// An element holds its parent weakly, so without this a garbage collection could take the page away in the middle of a test
	sealed class NewsPage : ContentPage
	{
		static NewsPage? shownPage;

		public NewsPage() => shownPage = this;

		public double MaximumStars { get; } = 100;
	}

	sealed class SameValueConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
	}

	sealed class Rating : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public double Stars { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Stars))); } }
		public string? Choice { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Choice))); } }
	}

	sealed class StarsCard : ContentView
	{
		public static readonly BindableProperty StarsProperty = BindableProperty.Create(nameof(Stars), typeof(double), typeof(StarsCard), 0d, BindingMode.TwoWay);

		public double Stars
		{
			get => (double)GetValue(StarsProperty);
			set => SetValue(StarsProperty, value);
		}
	}

	sealed class CardView : ContentView
	{
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(CardView), string.Empty);

		public string Title
		{
			get => (string)GetValue(TitleProperty);
			set => SetValue(TitleProperty, value);
		}
	}
}