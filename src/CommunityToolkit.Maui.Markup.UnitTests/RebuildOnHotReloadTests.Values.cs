using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// What the new views take over from the old ones, because code that the rebuild doesn't run set it
partial class RebuildOnHotReloadTests
{
	public enum DashboardBuild
	{
		Succeeds,
		ThrowsAfterTheViews,
		ThrowsAfterTheContent
	}

	public enum LogBuild
	{
		Succeeds,
		ReturnsEarly,
		ThrowsBeforeTheGrid,
		ThrowsAfterTheGrid
	}

	[Test]
	public void ValuesThatOtherCodeSet_AreOnTheNewViews_AlsoAfterASecondEdit()
	{
		// Arrange
		var page = new DetailsPage();
		OpenWindow(page);
		var oldTitle = page.TitleLabel;
		page.ShowDetails("Markup", isFavorite: true);

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.TitleLabel, Is.Not.SameAs(oldTitle));
			Assert.That(page.TitleLabel.Text, Is.EqualTo("Markup"));
			Assert.That(page.TitleLabel.FontSize, Is.EqualTo(20));
			Assert.That(page.Favorite.IsVisible, Is.True);
			Assert.That(page.Favorite.BindingContext, Is.EqualTo("Markup"));
		});
	}

	[Test]
	public void ViewsThatOtherCodeNeverChanged_GetTheirStartValues()
	{
		// Arrange
		var page = new DetailsPage();
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.TitleLabel.Text, Is.EqualTo(DetailsPage.StartTitle));
			Assert.That(page.Favorite.IsVisible, Is.False);
			Assert.That(page.Favorite.IsSet(BindableObject.BindingContextProperty), Is.False);
		});
	}

	[Test]
	public void EditOfAStartValue_ShowsInsteadOfTheOldValue_AndTheOtherValuesStay()
	{
		// Arrange
		var page = new DetailsPage();
		OpenWindow(page);
		page.ShowDetails("Markup", isFavorite: true);
		ChangeStartValue(page, "titleLabel.Text");

		// Act
		ApplyHotReload();
		var titleAfterTheEdit = page.TitleLabel.Text;
		page.ShowDetails("Toolkit", isFavorite: true);
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(titleAfterTheEdit, Is.EqualTo(DetailsPage.StartTitle));
			Assert.That(page.Favorite.IsVisible, Is.True);
			Assert.That(page.TitleLabel.Text, Is.EqualTo("Toolkit"), "The next edit is somewhere else");
		});
	}

	// Otherwise the value would no longer follow the style, for example when the user changes the theme
	[Test]
	public void ValueOfAStyle_StaysAValueOfTheStyle()
	{
		// Arrange
		var page = new DetailsPage();
		page.Resources.Add(CreateStyle(scale: 2));
		OpenWindow(page);

		// Act
		ApplyHotReload();
		var scale = page.Favorite.Scale;
		page.Favorite.Style = CreateStyle(scale: 3);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(scale, Is.EqualTo(2));
			Assert.That(page.Favorite.Scale, Is.EqualTo(3));
		});

		static Style CreateStyle(double scale) => new(typeof(Image)) { Setters = { new Setter { Property = VisualElement.ScaleProperty, Value = scale } } };
	}

	[TestCase(true)]
	[TestCase(false)]
	public void EditOfAStyleInThePage_Shows(bool hasKey)
	{
		// Arrange
		var page = new FormPage(hasKey);
		OpenWindow(page);
		var colorBeforeTheEdit = page.Save.TextColor;

		// Act
		page.TextColor = Colors.Blue;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(colorBeforeTheEdit, Is.EqualTo(Colors.Gray));
			Assert.That(page.Save.TextColor, Is.EqualTo(Colors.Blue));
		});
	}

	[Test]
	public void ColorOfADisabledButton_GoesAwayWhenTheButtonIsOnAgain()
	{
		// Arrange
		var page = new FormPage(hasKey: true);
		OpenWindow(page);
		page.PaintAndDisableSave();

		// Act
		ApplyHotReload();
		var (isEnabled, disabledColor) = (page.Save.IsEnabled, page.Save.BackgroundColor);
		page.Save.IsEnabled = true;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(isEnabled, Is.False);
			Assert.That(disabledColor, Is.EqualTo(FormPage.DisabledColor));
			Assert.That(page.Save.BackgroundColor, Is.EqualTo(FormPage.PaintedColor));
		});
	}

	// For example while the app saves
	[TestCase(true)]
	[TestCase(false)]
	public void ButtonInAFormThatIsOff_IsOnAgainWithTheForm(bool didOtherCodeSetIt)
	{
		// Arrange
		var page = new FormPage(hasKey: true);
		OpenWindow(page);
		if (didOtherCodeSetIt)
		{
			page.Save.IsEnabled = true;
		}

		page.EnableForm(false);

		// Act
		ApplyHotReload();
		var isEnabledInTheForm = page.Save.IsEnabled;
		page.EnableForm(true);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(isEnabledInTheForm, Is.False);
			Assert.That(page.Save.IsEnabled, Is.True);
		});
	}

	[Test]
	public void ContentThatTheNewViewAlreadyHas_StaysInTheNewView()
	{
		// Arrange
		var page = new TabPage(new Label());
		OpenWindow(page);
		page.ShowTab();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Host.Content, Is.SameAs(page.Tab));
			Assert.That(page.Tab.Parent, Is.SameAs(page.Host));
		});
	}

	// A handler could write the lost selection into the view model
	[Test]
	public void ListOfAPickerAndMaximumOfASlider_MoveWithoutAnEvent()
	{
		// Arrange
		var page = new ShirtPage();
		OpenWindow(page);
		page.ShowSizes(["S", "M"], maximumCount: 60);
		(page.Size.SelectedIndex, page.Count.Value) = (1, 30);
		page.ChangeCount = 0;

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Size.ItemsSource, Is.EqualTo(new[] { "S", "M" }));
			Assert.That(page.Count.Maximum, Is.EqualTo(60));
			Assert.That(page.ChangeCount, Is.Zero);
		});
	}

	// For example after the user turned the phone
	[Test]
	public void ValueThatOnlyTheNewViewHas_Stays()
	{
		// Arrange
		var page = new DetailsPage();
		OpenWindow(page);

		// Act
		page.IsWide = true;
		ApplyHotReload();

		// Assert
		Assert.That(page.Favorite.Scale, Is.EqualTo(DetailsPage.WideScale));
	}

	[Test]
	public void ChildrenAndContentThatOtherCodeAdded_MoveToTheNewViews_AlsoAfterASecondEdit()
	{
		// Arrange
		var page = new HostPage();
		OpenWindow(page);
		var (oldLayout, oldHost) = (page.Presenter, page.Host);
		var (first, second, tab) = (new Label(), new Button(), new Entry());
		Grid.SetRow(second, 1);
		page.Show(first, second, tab);
		using var log = new RecordingTraceListener();

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Presenter, Is.Not.SameAs(oldLayout));
			Assert.That(page.Presenter.Children, Is.EqualTo(new View[] { first, second }));
			Assert.That(page.Presenter.RowSpacing, Is.EqualTo(4));
			Assert.That(Grid.GetRow(second), Is.EqualTo(1));
			Assert.That(first.Parent, Is.SameAs(page.Presenter));
			Assert.That(oldLayout.Children, Is.Empty);
			Assert.That(page.Host.Content, Is.SameAs(tab));
			Assert.That(tab.Parent, Is.SameAs(page.Host));
			Assert.That(oldHost.Content, Is.Null);
			Assert.That(log.Text, Is.Empty);
		});
	}

	[Test]
	public void RowsAndColumnsThatOtherCodeAdded_MoveWithTheirChildren_AlsoAfterASecondEdit()
	{
		// Arrange
		var page = new TablePage();
		OpenWindow(page);
		var oldTable = page.Table;
		page.AddRow("Apples", "3");
		page.AddRow("Pears", "5");

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Table, Is.Not.SameAs(oldTable));
			Assert.That(page.Table.RowDefinitions.Select(static row => row.Height), Is.EqualTo(new[] { TablePage.HeaderHeight, TablePage.RowHeight, TablePage.RowHeight }));
			Assert.That(page.Table.ColumnDefinitions, Has.Count.EqualTo(2));
			Assert.That(page.Table.Children.OfType<Label>().Select(static label => (Grid.GetRow(label), Grid.GetColumn(label), label.Text)), Is.EqualTo(new[] { (1, 0, "Apples"), (1, 1, "3"), (2, 0, "Pears"), (2, 1, "5") }));
			Assert.That(oldTable.RowDefinitions, Is.Empty);
			Assert.That(oldTable.ColumnDefinitions, Is.Empty);
		});
	}

	// Many pages only fill the layout when they get another size
	[Test]
	public void ChildrenFromAnOnSizeAllocatedThatDoesNothingForTheSameSize_MoveToTheNewLayout()
	{
		// Arrange
		var page = new RotatingPage();
		OpenWindow(page);
		GiveSize(page);
		var (oldLayout, child) = (page.Layout, page.Layout.Children.Single());

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Layout, Is.Not.SameAs(oldLayout));
			Assert.That(page.Layout.Children, Is.EqualTo(new[] { child }));
		});
	}

	[Test]
	public void ChildrenThatTheLayoutCreatesItself_AppearOnce()
	{
		// Arrange
		var page = new HostPage();
		OpenWindow(page);
		page.AddRow();

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.Rows.Children.OfType<Label>().Count(), Is.EqualTo(1));
	}

	[Test]
	public void ValueThatABaseClassSet_IsOnTheNewViewOfADerivedPage()
	{
		// Arrange
		var page = new DerivedStatusPage();
		OpenWindow(page);
		var oldStatus = page.Status;
		page.ShowStatus("Saved");

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Status, Is.Not.SameAs(oldStatus));
			Assert.That(page.Status.Text, Is.EqualTo("Saved"));
		});
	}

	// The next edit fixes the page
	[Test]
	public void RebuildThatThrows_LosesNoValue()
	{
		// Arrange
		var page = new DetailsPage();
		OpenWindow(page);
		page.ShowDetails("Markup", isFavorite: true);
		var titleOnScreen = page.TitleLabel;
		using var console = new RecordingErrorConsole();

		// Act
		page.ShouldThrow = true;
		ApplyHotReload();
		var textOnScreen = titleOnScreen.Text;
		page.ShouldThrow = false;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain(DetailsPage.ExceptionMessage));
			Assert.That(textOnScreen, Is.EqualTo("Markup"));
			Assert.That(page.TitleLabel.Text, Is.EqualTo("Markup"));
			Assert.That(page.Favorite.IsVisible, Is.True);
		});
	}

	// The UI code returns early, or throws before or after it creates the grid
	[TestCase(LogBuild.ReturnsEarly)]
	[TestCase(LogBuild.ThrowsBeforeTheGrid)]
	[TestCase(LogBuild.ThrowsAfterTheGrid)]
	[TestCase(LogBuild.ThrowsAfterTheGrid, LogBuild.ThrowsAfterTheGrid)]
	[TestCase(LogBuild.ThrowsAfterTheGrid, LogBuild.ThrowsBeforeTheGrid)]
	public void GridOnScreen_KeepsItsRowsAndChildren_UntilTheNextGoodEdit(params LogBuild[] buildsThatChangeNothing)
	{
		// Arrange
		var page = new LogPage();
		OpenWindow(page);
		page.AddEntry("First");
		page.AddEntry("Second");
		var gridBeforeTheEdits = page.LogOnScreen;
		using var console = new RecordingErrorConsole();

		// Act
		foreach (var build in buildsThatChangeNothing)
		{
			page.Build = build;
			ApplyHotReload();
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.LogOnScreen, Is.SameAs(gridBeforeTheEdits));
			AssertBothEntries(page.LogOnScreen);
		});

		// Act
		page.Build = LogBuild.Succeeds;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.LogOnScreen, Is.Not.SameAs(gridBeforeTheEdits));
			Assert.That(page.LogOnScreen, Is.SameAs(page.Log));
			AssertBothEntries(page.LogOnScreen);
			Assert.That(gridBeforeTheEdits.Children, Is.Empty);
		});

		static void AssertBothEntries(Grid grid) => Assert.Multiple(() =>
		{
			Assert.That(grid.RowDefinitions.Select(static row => row.Height), Is.EqualTo(new[] { LogPage.HeaderHeight, LogPage.EntryHeight, LogPage.EntryHeight }));
			Assert.That(grid.Children.OfType<Label>().Select(static label => (Grid.GetRow(label), label.Text)), Is.EqualTo(new[] { (1, "First"), (2, "Second") }));
		});
	}

	[TestCase(DashboardBuild.ThrowsAfterTheViews)]
	[TestCase(DashboardBuild.ThrowsAfterTheContent)]
	public void ValuesThatOtherCodeSet_StayOnScreen_WhenTheUICodeThrows(DashboardBuild build)
	{
		// Arrange
		var page = new DashboardPage();
		OpenWindow(page);
		page.ShowTab("Orders");
		page.SelectCard();
		var (hostOnScreen, cardOnScreen) = (page.Host, page.Card);
		using var console = new RecordingErrorConsole();

		// Act
		page.Build = build;
		ApplyHotReload();

		// Assert
		Assert.That(hostOnScreen.Window, Is.Not.Null);
		AssertValues(hostOnScreen, cardOnScreen);

		// Act
		page.Build = DashboardBuild.Succeeds;
		ApplyHotReload();

		// Assert
		Assert.That(page.Host, Is.Not.SameAs(hostOnScreen));
		AssertValues(page.Host, page.Card);

		static void AssertValues(ContentView host, Border card) => Assert.Multiple(() =>
		{
			Assert.That((host.Content as Label)?.Text, Is.EqualTo("Orders"));
			Assert.That((card.Stroke as SolidColorBrush)?.Color, Is.EqualTo(Colors.Red));
			Assert.That(card.Shadow?.Radius, Is.EqualTo(DashboardPage.ShadowRadiusOfSelectedCard));
		});
	}

	// The page loads data while an edit has a mistake
	[Test]
	public void ValuesThatOtherCodeSetAfterARebuildThatThrew_AreOnTheNextNewViews()
	{
		// Arrange
		var page = new DashboardPage();
		OpenWindow(page);
		page.SetIsBusy(true);
		page.ShowPhoto("first.png");
		using var console = new RecordingErrorConsole();
		page.Build = DashboardBuild.ThrowsAfterTheViews;
		ApplyHotReload();

		// Act
		page.SetIsBusy(false);
		page.ShowPhoto("second.png");
		page.Build = DashboardBuild.Succeeds;
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Overlay.IsVisible, Is.False);
			Assert.That((page.Photo.Source as FileImageSource)?.File, Is.EqualTo("second.png"));
		});
	}

	[Test]
	public void BrushWithABinding_KeepsItsColor()
	{
		// Arrange
		var page = new DashboardPage { BindingContext = Colors.Green };
		OpenWindow(page);
		var stroke = new SolidColorBrush();
		stroke.SetBinding(SolidColorBrush.ColorProperty, static (Color color) => color);
		page.SetStroke(stroke);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Card.Stroke, Is.SameAs(stroke));
			Assert.That(stroke.Color, Is.EqualTo(Colors.Green));
		});
	}

	[TestCase(DashboardBuild.ThrowsAfterTheViews)]
	[TestCase(DashboardBuild.ThrowsAfterTheContent)]
	public void StartValueOfAnEditThatThrew_IsGoneAfterTheUndo(DashboardBuild build)
	{
		// Arrange
		var page = new DashboardPage();
		OpenWindow(page);
		var startValuesBeforeTheEdit = ChangeStartValue(page, "Overlay.IsVisible");
		using var console = new RecordingErrorConsole();
		(page.HidesOverlay, page.Build) = (true, build);
		ApplyHotReload();

		// Act
		(page.HidesOverlay, page.Build) = (false, DashboardBuild.Succeeds);
		SetStartValues(page, startValuesBeforeTheEdit);
		ApplyHotReload();

		// Assert
		Assert.That(page.Overlay.IsVisible, Is.True);
	}

	[Test]
	public void StartValueOfAnEditThatThrew_IsGoneAfterTheUndo_OnAPageThatChangesTheContentOfItsBasePage()
	{
		// Arrange
		var page = new TotalsPage();
		OpenWindow(page);
		page.ShowOwner("Ann");
		page.ShowTotal("$12");
		ChangeStartValue(page, "Total.Text");
		using var console = new RecordingErrorConsole();
		(page.StartTotal, page.ShouldThrow) = ("Please wait", true);
		ApplyHotReload();

		// Act
		(page.StartTotal, page.ShouldThrow) = (TotalsPage.FirstStartTotal, false);
		// The UI code is the one from before the edit again, and so are its start values
		SetStartValues(page, GetStartValues(page).Replace("|Total.Text=0", "|Total.Text=", StringComparison.Ordinal));
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Total.Text, Is.EqualTo(TotalsPage.FirstStartTotal));
			Assert.That(page.Owner.Text, Is.EqualTo("Ann"));
		});
	}

	[TestCase(1)]
	[TestCase(2)]
	public void ValueThatOtherCodeSet_IsOnTheNewView_AfterTheUndoOfEditsThatChangedTheStartValueAndThrew(int editCount)
	{
		// Arrange
		var page = new DashboardPage();
		OpenWindow(page);
		page.SetStatus("3 orders");
		var startValuesBeforeTheEdit = ChangeStartValue(page, "Status.Text");
		using var console = new RecordingErrorConsole();
		(page.StartText, page.Build) = ("Please wait", DashboardBuild.ThrowsAfterTheViews);
		for (var edit = 0; edit < editCount; edit++)
		{
			ApplyHotReload();
		}

		// Act
		(page.StartText, page.Build) = (DashboardPage.FirstStartText, DashboardBuild.Succeeds);
		SetStartValues(page, startValuesBeforeTheEdit);
		ApplyHotReload();

		// Assert
		Assert.That(page.Status.Text, Is.EqualTo("3 orders"));
	}

	[Test]
	public void EditedStartValue_IsOnTheNewView_WhenTheUICodeThrewBefore()
	{
		// Arrange
		var page = new DashboardPage();
		OpenWindow(page);
		page.SetStatus("3 orders");
		ChangeStartValue(page, "Status.Text");
		using var console = new RecordingErrorConsole();
		(page.StartText, page.Build) = ("Please wait", DashboardBuild.ThrowsAfterTheViews);
		ApplyHotReload();

		// Act
		page.Build = DashboardBuild.Succeeds;
		ApplyHotReload();

		// Assert
		Assert.That(page.Status.Text, Is.EqualTo("Please wait"));
	}

	[Test]
	public void ColumnsAndPositionThatASizeChangedHandlerSets_AreOnTheNewViews()
	{
		// Arrange
		var page = new WidePage();
		OpenWindow(page);
		((IView)page).Arrange(new Rect(0, 0, 800, 400));
		var oldDetails = page.Details;

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Details, Is.Not.SameAs(oldDetails));
			Assert.That(page.Table.ColumnDefinitions.Select(static column => column.Width), Is.EqualTo(new[] { WidePage.ListWidth, GridLength.Star }));
			Assert.That(Grid.GetColumn(page.Details), Is.EqualTo(1));
		});
	}

	[Test]
	public void AttachedValuesThatOtherCodeSet_AreOnTheNewViews_AlsoAfterASecondEdit()
	{
		// Arrange
		var page = new PositionsPage();
		OpenWindow(page);
		var oldTitle = page.Heading;
		page.MoveViews(["First", "Second"]);

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Heading, Is.Not.SameAs(oldTitle));
			Assert.That((Grid.GetRow(page.Heading), Grid.GetRowSpan(page.Heading), Grid.GetColumn(page.Heading), Grid.GetColumnSpan(page.Heading)), Is.EqualTo((1, 2, 3, 4)));
			Assert.That(AbsoluteLayout.GetLayoutBounds(page.Heading), Is.EqualTo(new Rect(1, 2, 3, 4)));
			Assert.That(FlexLayout.GetGrow(page.Heading), Is.EqualTo(2));
			Assert.That(page.Items.Children.OfType<Label>().Select(static label => label.Text), Is.EqualTo(new[] { "First", "Second" }));
		});
	}

	[Test]
	public void EditOfAStartPosition_ShowsInsteadOfTheOneThatOtherCodeSet()
	{
		// Arrange
		var page = new PositionsPage();
		OpenWindow(page);
		page.MoveViews([]);
		ChangeStartValue(page, "Heading.Row");

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(Grid.GetRow(page.Heading), Is.EqualTo(PositionsPage.StartRow));
			Assert.That(Grid.GetColumn(page.Heading), Is.EqualTo(3));
		});
	}

	[Test]
	public void ValueThatTheNewViewRefuses_IsLogged_AndTheOthersArrive()
	{
		// Arrange
		var page = new DetailsPage();
		OpenWindow(page);
		page.ShowDetails("Markup", isFavorite: true);
		page.ShouldRefuseTitles = true;
		using var console = new RecordingErrorConsole();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(console.Text, Does.Contain($"{typeof(Label)} threw an exception after a Hot Reload"));
			Assert.That(page.Favorite.IsVisible, Is.True);
		});
	}

	// The page was built with other code, as before an edit
	static string ChangeStartValue(object page, string name)
	{
		var startValues = GetStartValues(page);
		Assert.That(startValues, Does.Contain($"|{name}="));
		SetStartValues(page, startValues.Replace($"|{name}=", $"|{name}=0", StringComparison.Ordinal));
		return startValues;
	}

	static string GetStartValues(object page) => GetFieldOfStartValues(page).GetValue(page) as string ?? throw new InvalidOperationException("The page has no start values");

	static void SetStartValues(object page, string startValues) => GetFieldOfStartValues(page).SetValue(page, startValues);

	static FieldInfo GetFieldOfStartValues(object page) => page.GetType().GetField("__startValues", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new MissingFieldException();

	[RebuildOnHotReload]
	sealed partial class DetailsPage : ContentPage
	{
		public const string StartTitle = "Title";
		public const string ExceptionMessage = "Build failed";
		public const double WideScale = 1.5;

		readonly Label titleLabel = new() { Text = StartTitle, FontSize = 20 };

		public DetailsPage() => Content = CreateContent();

		public bool ShouldThrow { get; set; }

		public bool ShouldRefuseTitles { get; set; }

		public bool IsWide { get; set; }

		public Label TitleLabel => titleLabel;

		public Image Favorite { get; private set; }

		public void ShowDetails(string title, bool isFavorite)
		{
			titleLabel.Text = title;
			Favorite.IsVisible = isFavorite;
			Favorite.BindingContext = title;
		}

		public void Enlarge() => Favorite.Scale = 4;

		[MemberNotNull(nameof(Favorite))]
		VerticalStackLayout CreateContent()
		{
			Favorite = new Image { IsVisible = false };
			if (IsWide)
			{
				Favorite.Scale = WideScale;
			}

			titleLabel.PropertyChanged += (_, e) =>
			{
				if (ShouldRefuseTitles && e.PropertyName is nameof(Label.Text))
				{
					throw new InvalidOperationException(ExceptionMessage);
				}
			};

			return ShouldThrow ? throw new InvalidOperationException(ExceptionMessage) : new VerticalStackLayout { titleLabel, Favorite };
		}
	}

	[RebuildOnHotReload]
	sealed partial class LogPage : ContentPage
	{
		public static readonly GridLength HeaderHeight = 40;
		public static readonly GridLength EntryHeight = 20;

		public LogPage() => BuildContent();

		public LogBuild Build { get; set; }

		public Grid Log { get; private set; }

		public Grid LogOnScreen => (Grid)((VerticalStackLayout)Content).Children[0];

		public void AddEntry(string text)
		{
			Log.RowDefinitions.Add(new RowDefinition(EntryHeight));
			Log.Add(new Label { Text = text }, 0, Log.RowDefinitions.Count - 1);
		}

		[MemberNotNull(nameof(Log))]
		void BuildContent()
		{
#pragma warning disable CS8774 // The page already has its content, and with it the log
			if (Build is LogBuild.ReturnsEarly && Content is not null)
			{
				return;
			}
#pragma warning restore CS8774

			if (Build is LogBuild.ThrowsBeforeTheGrid)
			{
				throw new InvalidOperationException("Build failed before the grid");
			}

			Log = new Grid { RowDefinitions = [new RowDefinition(HeaderHeight)] };

			if (Build is LogBuild.ThrowsAfterTheGrid)
			{
				throw new InvalidOperationException("Build failed after the grid");
			}

			Content = new VerticalStackLayout { Log };
		}
	}

	[RebuildOnHotReload]
	sealed partial class DashboardPage : ContentPage
	{
		public const string FirstStartText = "Loading";
		public const float ShadowRadiusOfSelectedCard = 7;

		public DashboardPage() => BuildContent();

		public DashboardBuild Build { get; set; }

		public string StartText { get; set; } = FirstStartText;

		public bool HidesOverlay { get; set; }

		public ContentView Host { get; private set; }

		public Border Card { get; private set; }

		public Label Status { get; private set; }

		public Image Photo { get; private set; }

		public Grid Overlay { get; private set; }

		public void ShowTab(string name) => Host.Content = new Label { Text = name };

		public void SelectCard()
		{
			SetStroke(Colors.Red);
			Card.Shadow = new Shadow { Radius = ShadowRadiusOfSelectedCard };
		}

		public void SetStroke(Brush stroke) => Card.Stroke = stroke;

		public void ShowPhoto(string file) => Photo.Source = file;

		public void SetIsBusy(bool isBusy) => Overlay.IsVisible = isBusy;

		public void SetStatus(string status) => Status.Text = status;

		[MemberNotNull(nameof(Host), nameof(Card), nameof(Status), nameof(Photo), nameof(Overlay))]
		void BuildContent()
		{
			Host = new ContentView();
			Card = new Border();
			Status = new Label { Text = StartText };
			Photo = new Image();
			Overlay = new Grid();

			if (HidesOverlay)
			{
				Overlay.IsVisible = false;
			}

			if (Build is DashboardBuild.ThrowsAfterTheViews)
			{
				throw new InvalidOperationException("Build failed after the views");
			}

			Content = new VerticalStackLayout { Host, Card, Status, Photo, Overlay };

			if (Build is DashboardBuild.ThrowsAfterTheContent)
			{
				throw new InvalidOperationException("Build failed after the content");
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class WidePage : ContentPage
	{
		public static readonly GridLength ListWidth = 300;

		public WidePage()
		{
			Content = Table = new Grid { new Label(), new Label().Assign(out Label details) };
			Details = details;
			SizeChanged += OnPageSizeChanged;
		}

		public Grid Table { get; private set; }

		public Label Details { get; private set; }

		void OnPageSizeChanged(object? sender, EventArgs e)
		{
			if (Width > Height)
			{
				Table.ColumnDefinitions = [new ColumnDefinition(ListWidth), new ColumnDefinition()];
				Grid.SetColumn(Details, 1);
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class PositionsPage : ContentPage
	{
		public const int StartRow = 5;

		public PositionsPage()
		{
			Content = new Grid
			{
				new Label().Row(StartRow).Assign(out Label heading),
				new VerticalStackLayout().Assign(out VerticalStackLayout items)
			};
			Heading = heading;
			Items = items;
		}

		public Label Heading { get; private set; }

		public VerticalStackLayout Items { get; private set; }

		public void MoveViews(string[] items)
		{
			Heading.Row(1, 2).Column(3);
			Grid.SetColumnSpan(Heading, 4);
			AbsoluteLayout.SetLayoutBounds(Heading, new Rect(1, 2, 3, 4));
			Heading.Grow(2);
			Items.ItemsSource(items);
		}
	}

	[RebuildOnHotReload]
	sealed partial class HostPage : ContentPage
	{
		public HostPage()
		{
			Presenter = new Grid { RowSpacing = 4 };
			Host = new ContentView();
			Rows = new RowsWithHeader();
			Content = new VerticalStackLayout { Presenter, Host, Rows };
		}

		public Grid Presenter { get; private set; }

		public ContentView Host { get; private set; }

		public RowsWithHeader Rows { get; private set; }

		public void AddRow() => Rows.Add(new Button());

		public void Show(View first, View second, View content)
		{
			Presenter.Children.Add(first);
			Presenter.Add(second);
			Host.Content = content;
		}
	}

	[RebuildOnHotReload]
	sealed partial class TabPage : ContentPage
	{
		public TabPage(View tab)
		{
			Tab = tab;
			Host = new ContentView { Content = Tab };
			Content = new VerticalStackLayout { Host };
		}

		public View Tab { get; }

		public ContentView Host { get; private set; }

		public void ShowTab() => Host.Content = Tab;
	}

	[RebuildOnHotReload]
	sealed partial class FormPage : ContentPage
	{
		public static readonly Color DisabledColor = Colors.Red;
		public static readonly Color PaintedColor = Colors.Yellow;

		readonly bool hasKey;
		VerticalStackLayout form;

		public FormPage(bool hasKey)
		{
			this.hasKey = hasKey;
			Build();
		}

		public Color TextColor { get; set; } = Colors.Gray;

		public Button Save { get; private set; }

		public void EnableForm(bool isEnabled) => form.IsEnabled = isEnabled;

		public void ShowError() => Save.TextColor = Colors.Red;

		public void PaintAndDisableSave()
		{
			Save.BackgroundColor = PaintedColor;
			Save.IsEnabled = false;
		}

		[MemberNotNull(nameof(form), nameof(Save))]
		void Build()
		{
			var style = new Style(typeof(Button)) { Setters = { new Setter { Property = Button.TextColorProperty, Value = TextColor } } };
			Resources = hasKey ? new() { { "SaveStyle", style } } : new() { style };
			Save = new Button();
			if (hasKey)
			{
				Save.Style = (Style)Resources["SaveStyle"];
			}

			VisualStateManager.SetVisualStateGroups(Save,
			[
				new VisualStateGroup
				{
					Name = "CommonStates",
					States =
					{
						new VisualState { Name = "Normal" },
						new VisualState { Name = "Disabled", Setters = { new Setter { Property = BackgroundColorProperty, Value = DisabledColor } } }
					}
				}
			]);
			Content = form = new VerticalStackLayout { Save };
		}
	}

	[RebuildOnHotReload]
	sealed partial class ShirtPage : ContentPage
	{
		public ShirtPage()
		{
			Size = new Picker();
			Size.SelectedIndexChanged += (_, _) => ChangeCount++;
			Count = new Slider();
			Count.ValueChanged += (_, _) => ChangeCount++;
			Content = new VerticalStackLayout { Size, Count };
		}

		public Picker Size { get; private set; }

		public Slider Count { get; private set; }

		public int ChangeCount { get; set; }

		public void ShowSizes(string[] sizes, double maximumCount)
		{
			Size.ItemsSource = sizes;
			Count.Maximum = maximumCount;
		}
	}

	[RebuildOnHotReload]
	sealed partial class TablePage : ContentPage
	{
		public static readonly GridLength HeaderHeight = 40;
		public static readonly GridLength RowHeight = 20;

		public TablePage() => Content = Table = new Grid { RowDefinitions = [new RowDefinition(HeaderHeight)] };

		public Grid Table { get; private set; }

		public void AddRow(params string[] cells)
		{
			Table.RowDefinitions.Add(new RowDefinition(RowHeight));
			foreach (var (column, text) in cells.Index())
			{
				if (Table.ColumnDefinitions.Count == column)
				{
					Table.ColumnDefinitions.Add(new ColumnDefinition());
				}

				Table.Add(new Label { Text = text }, column, Table.RowDefinitions.Count - 1);
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class RotatingPage : ContentPage
	{
		double lastWidth;

		public RotatingPage() => Content = Layout = [];

		public new VerticalStackLayout Layout { get; private set; }

		protected override void OnSizeAllocated(double width, double height)
		{
			base.OnSizeAllocated(width, height);
			if (width != lastWidth)
			{
				lastWidth = width;
				Layout.Clear();
				Layout.Add(new Label());
			}
		}
	}

	sealed class RowsWithHeader : VerticalStackLayout
	{
		public RowsWithHeader() => Add(new Label());
	}

	[RebuildOnHotReload]
	partial class StatusPage : ContentPage
	{
		public StatusPage() => Content = Status = new Label();

		public Label Status { get; private set; }

		public void ShowStatus(string status) => Status.Text = status;
	}

	[RebuildOnHotReload]
	sealed partial class DerivedStatusPage : StatusPage
	{
		public DerivedStatusPage() => Padding = 4;
	}

	[RebuildOnHotReload]
	partial class SummaryPage : ContentPage
	{
		public SummaryPage() => Content = Rows = new VerticalStackLayout();

		public VerticalStackLayout Rows { get; private set; }
	}

	[RebuildOnHotReload]
	sealed partial class TotalsPage : SummaryPage
	{
		public const string FirstStartTotal = "$0";

		public TotalsPage() => AddViews();

		public string StartTotal { get; set; } = FirstStartTotal;

		public bool ShouldThrow { get; set; }

		public Label Owner { get; private set; }

		public Label Total { get; private set; }

		public void ShowOwner(string owner) => Owner.Text = owner;

		public void ShowTotal(string total) => Total.Text = total;

		[MemberNotNull(nameof(Owner), nameof(Total))]
		void AddViews()
		{
			Owner = new Label { Text = "Nobody" };
			Total = new Label { Text = StartTotal };
			Rows.Add(Owner);
			Rows.Add(Total);

			if (ShouldThrow)
			{
				throw new InvalidOperationException("Build failed after the views");
			}
		}
	}
}