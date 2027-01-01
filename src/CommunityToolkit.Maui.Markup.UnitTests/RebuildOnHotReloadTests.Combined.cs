using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Pages where the parts of a rebuild meet: paused bindings, values of other code, and the methods that .NET MAUI calls again
partial class RebuildOnHotReloadTests
{
	[Test]
	public void BoundPickerAndTheValuesOfOtherCode_StayAfterTwoEdits()
	{
		// Arrange
		var order = new OrderViewModel();
		var page = new CheckoutPage(order);
		OpenWindow(page);
		var oldSizePicker = page.SizePicker;
		page.SelectSecondSize("L", title: "Second size");

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.SizePicker, Is.Not.SameAs(oldSizePicker));
			Assert.That(page.SizePicker.SelectedItem, Is.EqualTo("M"));
			Assert.That(page.SecondSizePicker.SelectedItem, Is.EqualTo("L"));
			Assert.That(page.SecondSizePicker.Title, Is.EqualTo("Second size"));
			Assert.That(order.Order, Is.EqualTo(new OrderViewModel().Order));
		});
	}

	[Test]
	public void PanelThatOtherCodeGaveAViewModel_KeepsIt_AndNoViewModelChanges()
	{
		// Arrange
		var order = new OrderViewModel();
		var gift = new OrderViewModel { Size = "S" };
		var page = new CheckoutPage(order);
		OpenWindow(page);
		page.ShowGift(gift);
		order.Size = "M";

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.GiftPanel.BindingContext, Is.SameAs(gift));
			Assert.That(page.GiftPanel.Children.OfType<Picker>().Single().SelectedItem, Is.EqualTo("S"));
			Assert.That(gift.Size, Is.EqualTo("S"));
			Assert.That(order.Size, Is.EqualTo("M"));
		});
	}

	[Test]
	public void BoundPickerWhoseItemsOtherCodeSet_KeepsItsSelection()
	{
		// Arrange
		var order = new OrderViewModel();
		var page = new SizePage(order);
		OpenWindow(page);
		page.ShowSizes(["S", "M", "L"]);

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(order.Size, Is.EqualTo("M"));
			Assert.That(page.SizePicker.SelectedItem, Is.EqualTo("M"));
			Assert.That(page.SizePicker.SelectedIndex, Is.EqualTo(1));
		});
	}

	[Test]
	public void BoundEntryThatOtherCodeAdded_MovesWithItsBinding()
	{
		// Arrange
		var textChanges = 0;
		var order = new OrderViewModel();
		var entry = (Entry)inputs.Single(static input => input.Name is "Entry").Create();
		var page = new CheckoutPage(order);
		OpenWindow(page);
		page.AddNote(entry);
		entry.TextChanged += (_, _) => textChanges++;

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Notes.Children, Is.EqualTo(new[] { entry }));
			Assert.That(textChanges, Is.Zero);
		});

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That(order.Note, Is.EqualTo("typed"));
	}

	[Test]
	public void EachMethod_FindsWhatTheStepsBeforeItLeft()
	{
		// Arrange
		var page = new PageWithWidgets();
		OpenWindow(page);
		GiveSize(page);
		page.AddWidget("Sales", new Label());
		page.Steps.Clear();

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		string[] stepsOfOneEdit = ["OnDisappearing: Sales, 1 widget", "Build", "OnSizeAllocated: Sales, 1 widget", "OnAppearing: Sales, 1 widget"];
		Assert.Multiple(() =>
		{
			Assert.That(page.Steps, Is.EqualTo([.. stepsOfOneEdit, .. stepsOfOneEdit]));
			Assert.That(page.Columns.Children, Has.Count.EqualTo(1));
		});
	}

	// The splash screen of GitTrends subscribes each time it appears
	[Test]
	public void PageWhoseOnAppearingCanNotRunAgain_KeepsWhatItGaveTheViews()
	{
		// Arrange
		var page = new SplashPage();
		OpenWindow(page);
		var previousContent = page.Content;

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(previousContent));
			Assert.That(page.AppearingCount, Is.EqualTo(1));
			Assert.That(page.Status.Text, Is.EqualTo("Loading"));
			Assert.That(page.Status.Opacity, Is.EqualTo(1));
			Assert.That(page.Badges.Children, Has.Count.EqualTo(1));
		});
	}

	[Test]
	public void BaseAndDerivedPage_EachKeepWhatTheirOwnCodeSet()
	{
		// Arrange
		var deposit = new Label();
		var page = new SavingsPage();
		OpenWindow(page);
		var (oldBalance, oldGoal) = (page.Balance, page.Goal);
		page.ShowBalance("$100");
		page.ShowGoal("Bike");
		page.AddDeposit(deposit);

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Balance, Is.Not.SameAs(oldBalance));
			Assert.That(page.Balance.Text, Is.EqualTo("$100"));
			Assert.That(page.Goal, Is.Not.SameAs(oldGoal));
			Assert.That(page.Goal.Text, Is.EqualTo("Bike"));
			Assert.That(page.Deposits.Children, Is.EqualTo(new[] { deposit }));
			Assert.That(page.Sections.Children, Is.EqualTo(new View[] { page.Goal, page.Deposits }));
			Assert.That(page.AppearingCount, Is.EqualTo(3));
		});
	}

	[Test]
	public void EditOfAStartValueInTheDerivedPage_LeavesTheValuesOfTheBasePage()
	{
		// Arrange
		var page = new SavingsPage();
		OpenWindow(page);
		page.ShowBalance("$100");
		page.ShowGoal("Bike");
		ChangeStartValue(page, "goal.Text");

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Balance.Text, Is.EqualTo("$100"));
			Assert.That(page.Goal.Text, Is.EqualTo(SavingsPage.StartGoal));
		});
	}

	[Test]
	public void PageThatBuildsInOnHandlerChanging_KeepsOnlyWhatThatMethodDoesNotSet()
	{
		// Arrange
		var page = new GreetingPage();
		OpenWindow(page);
		page.Handler = new PageHandlerStub();
		page.Save();

		// Act
		page.EditedGreeting = "Good morning";
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.TextsOnScreen, Is.EqualTo(["Good morning", "Saved"]));
			Assert.That(page.CountOfSubscriptions, Is.EqualTo(1));
		});
	}

	[RebuildOnHotReload]
	sealed partial class CheckoutPage : ContentPage
	{
		readonly Picker sizePicker = new();
		readonly Picker secondSizePicker = new();
		readonly VerticalStackLayout giftPanel = new() { IsVisible = false };
		readonly VerticalStackLayout notes = new();

		public CheckoutPage(OrderViewModel order)
		{
			BindingContext = order;
			sizePicker.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(OrderViewModel.Sizes)));
			sizePicker.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(OrderViewModel.Size)));
			secondSizePicker.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(OrderViewModel.Sizes)));
			var giftPicker = new Picker();
			giftPicker.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(OrderViewModel.Sizes)));
			giftPicker.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(OrderViewModel.Size)));
			giftPanel.Add(giftPicker);
			Content = new VerticalStackLayout { sizePicker, secondSizePicker, giftPanel, notes };
		}

		public Picker SizePicker => sizePicker;

		public Picker SecondSizePicker => secondSizePicker;

		public VerticalStackLayout GiftPanel => giftPanel;

		public VerticalStackLayout Notes => notes;

		public void AddNote(View note) => notes.Add(note);

		public void SelectSecondSize(string size, string title)
		{
			secondSizePicker.Title = title;
			secondSizePicker.SelectedItem = size;
		}

		public void ShowGift(OrderViewModel gift)
		{
			giftPanel.BindingContext = gift;
			giftPanel.IsVisible = true;
		}
	}

	[RebuildOnHotReload]
	sealed partial class SizePage : ContentPage
	{
		readonly Picker sizePicker = new();

		public SizePage(OrderViewModel order)
		{
			BindingContext = order;
			sizePicker.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(OrderViewModel.Size)));
			Content = new VerticalStackLayout { sizePicker };
		}

		public Picker SizePicker => sizePicker;

		public void ShowSizes(string[] sizes) => sizePicker.ItemsSource = sizes;
	}

	[RebuildOnHotReload]
	sealed partial class PageWithWidgets : ContentPage
	{
		readonly Label title = new();
		readonly VerticalStackLayout columns = new();
		readonly VerticalStackLayout widgets = new();

		public PageWithWidgets() => Build();

		public List<string> Steps { get; } = [];

		public VerticalStackLayout Columns => columns;

		public void AddWidget(string name, View widget)
		{
			title.Text = name;
			widgets.Add(widget);
		}

		protected override void OnAppearing()
		{
			base.OnAppearing();
			AddStep(nameof(OnAppearing));
		}

		protected override void OnDisappearing()
		{
			base.OnDisappearing();
			AddStep(nameof(OnDisappearing));
		}

		protected override void OnSizeAllocated(double width, double height)
		{
			base.OnSizeAllocated(width, height);
			columns.Clear();
			columns.Add(new Label());
			AddStep(nameof(OnSizeAllocated));
		}

		void Build()
		{
			Content = new VerticalStackLayout { title, columns, widgets };
			Steps.Add(nameof(Build));
		}

		void AddStep(string method) => Steps.Add($"{method}: {title.Text}, {widgets.Count} widget");
	}

	[RebuildOnHotReload]
	sealed partial class SplashPage : ContentPage
	{
		readonly OrderViewModel viewModel = new();
		readonly Label status = new() { Opacity = 0 };
		readonly VerticalStackLayout badges = new();

		public SplashPage() => Content = new VerticalStackLayout { status, badges };

		public int AppearingCount { get; private set; }

		public Label Status => status;

		public VerticalStackLayout Badges => badges;

		protected override void OnAppearing()
		{
			base.OnAppearing();
			viewModel.PropertyChanged += (_, _) => Title = "Loaded";
			status.Text = "Loading";
			status.Opacity = 1;
			badges.Add(new Label());
			AppearingCount++;
		}
	}

	[RebuildOnHotReload]
	partial class AccountPage : ContentPage
	{
		public AccountPage()
		{
			Balance = new Label { Text = "$0" };
			Sections = new VerticalStackLayout();
			Content = BaseShouldThrow ? throw new InvalidOperationException("The edit has a mistake") : new VerticalStackLayout { Balance, Sections };
		}

		public bool BaseShouldThrow { get; set; }

		public Label Balance { get; private set; }

		public VerticalStackLayout Sections { get; private set; }

		public void ShowBalance(string balance) => Balance.Text = balance;
	}

	[RebuildOnHotReload]
	sealed partial class SavingsPage : AccountPage
	{
		public const string StartGoal = "No goal";

		readonly Label goal = new() { Text = StartGoal };
		readonly VerticalStackLayout deposits = new();

		public SavingsPage()
		{
			Sections.Add(goal);
			Sections.Add(ShouldThrow ? throw new InvalidOperationException("The edit has a mistake") : deposits);
		}

		public bool ShouldThrow { get; set; }

		public int AppearingCount { get; private set; }

		public Label Goal => goal;

		public VerticalStackLayout Deposits => deposits;

		public void ShowGoal(string text) => goal.Text = text;

		public void AddDeposit(View deposit) => deposits.Add(deposit);

		protected override void OnAppearing()
		{
			base.OnAppearing();
			goal.FontSize = 20;
			AppearingCount++;
		}
	}

	[RebuildOnHotReload]
	sealed partial class GreetingPage : PageWithSubscriptions
	{
		Label? greeting;
		Label? status;

		public string EditedGreeting { get; set; } = "Hello";

		public IEnumerable<string> TextsOnScreen => ((Layout)Content).Children.OfType<Label>().Select(static label => label.Text);

		public void Save()
		{
			if (status is not null)
			{
				status.Text = "Saved";
			}
		}

		protected override void SetupUserInterface() => Content = new VerticalStackLayout
		{
			new Label().Assign(out greeting),
			new Label().Assign(out status)
		};

		protected override void SetupObservables()
		{
			Subscriptions.Add(new Subscription(static () => { }));
			if (greeting is not null)
			{
				greeting.Text = EditedGreeting;
			}
		}
	}
}