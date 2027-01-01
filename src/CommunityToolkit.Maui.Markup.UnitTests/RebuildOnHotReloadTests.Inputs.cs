using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Pages with inputs that are bound to a view model
partial class RebuildOnHotReloadTests
{
	static readonly BoundInput[] inputsThatResetTheirValue =
	[
		new("Picker with SelectedItem", static () => new Picker(), (Picker.ItemsSourceProperty, nameof(OrderViewModel.Sizes)), (Picker.SelectedItemProperty, nameof(OrderViewModel.Size))),
		new("Picker with SelectedIndex", static () => new Picker(), (Picker.ItemsSourceProperty, nameof(OrderViewModel.Sizes)), (Picker.SelectedIndexProperty, nameof(OrderViewModel.SizeIndex))),
		new("Picker with both", static () => new Picker { ItemsSource = new[] { "S", "M", "L" } }, (Picker.SelectedItemProperty, nameof(OrderViewModel.Size)), (Picker.SelectedIndexProperty, nameof(OrderViewModel.SizeIndex))),
		new("Slider", static () => new Slider(), (Slider.MaximumProperty, nameof(OrderViewModel.MaximumAmount)), (Slider.ValueProperty, nameof(OrderViewModel.Amount))),
		new("Control of the app with a Picker inside", static () => new SizeView(), (SizeView.SizesProperty, nameof(OrderViewModel.Sizes)), (SizeView.SizeProperty, nameof(OrderViewModel.Size)))
	];

	static readonly BoundInput[] inputs =
	[
		new("Picker", static () => new Picker { ItemsSource = new[] { "S", "M", "L" } }, (Picker.SelectedItemProperty, nameof(OrderViewModel.Size))),
		new("Slider", static () => new Slider { Maximum = 100 }, (Slider.ValueProperty, nameof(OrderViewModel.Amount))),
		new("Stepper", static () => new Stepper(), (Stepper.ValueProperty, nameof(OrderViewModel.Amount))),
		new("Switch", static () => new Switch(), (Switch.IsToggledProperty, nameof(OrderViewModel.IsGift))),
		new("CheckBox", static () => new CheckBox(), (CheckBox.IsCheckedProperty, nameof(OrderViewModel.IsGift))),
		new("RadioButton", static () => new RadioButton(), (RadioButton.IsCheckedProperty, nameof(OrderViewModel.IsGift))),
		new("Entry", static () => new Entry(), (Entry.TextProperty, nameof(OrderViewModel.Note))),
		new("Editor", static () => new Editor(), (Editor.TextProperty, nameof(OrderViewModel.Note))),
		new("SearchBar", static () => new SearchBar(), (SearchBar.TextProperty, nameof(OrderViewModel.Note))),
		new("DatePicker", static () => new DatePicker(), (DatePicker.DateProperty, nameof(OrderViewModel.DeliveryDate))),
		new("TimePicker", static () => new TimePicker(), (TimePicker.TimeProperty, nameof(OrderViewModel.DeliveryTime))),
		new("CollectionView", static () => new CollectionView { SelectionMode = SelectionMode.Single }, (CollectionView.SelectedItemProperty, nameof(OrderViewModel.Size)), (CollectionView.ItemsSourceProperty, nameof(OrderViewModel.Sizes)))
	];

	[Test]
	public void Rebuild_LeavesTheValuesOfTheViewModel(
		[ValueSource(nameof(inputsThatResetTheirValue))] BoundInput input,
		[Values] bool isKeptByThePage,
		[Values] bool hasControlTemplate)
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var firstView = input.Create();
		var page = new RebuildablePage { BindingContext = viewModel };
		page.ControlTemplate = hasControlTemplate ? new ControlTemplate(static () => new Grid { new ContentPresenter() }) : null;
		page.Content = new Grid { firstView };
		page.AssignContent = () => page.Content = new Grid { isKeptByThePage ? firstView : input.Create() };
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(viewModel.Order, Is.EqualTo(new OrderViewModel().Order));
	}

	[Test]
	public void PickerInACell_LeavesTheValuesOfTheViewModel()
	{
		// Arrange
		var viewModel = new OrderViewModel();
#pragma warning disable CS0618 // Apps still use cells
		var table = new TableView([new TableSection { new ViewCell { View = inputsThatResetTheirValue[0].Create() } }]);
#pragma warning restore CS0618
		var page = new RebuildablePage { BindingContext = viewModel, Content = new Grid { table } };
		page.AssignContent = () => page.Content = new Label();
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(viewModel.Order, Is.EqualTo(new OrderViewModel().Order));
	}

	// Its events run the app's handlers, such as a search for the new text
	[Test]
	public void Rebuild_ChangesNoValueOfAnInput([ValueSource(nameof(inputs))] BoundInput input, [Values] bool isKeptByThePage)
	{
		// Arrange
		var valueChanges = 0;
		var view = input.Create();
		var page = new RebuildablePage { BindingContext = new OrderViewModel(), Content = new Grid { view } };
		page.AssignContent = () => page.Content = new Grid { isKeptByThePage ? view : new Label() };
		OpenWindow(page);
		view.PropertyChanged += (_, args) => valueChanges += args.PropertyName == input.Bindings[0].Property.PropertyName ? 1 : 0;

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(valueChanges, Is.Zero);
	}

	// An edit adds a choice to a Picker, and the developer selects it. If the old Picker writes null, the new one writes the choice again, and the app hangs
	[Test]
	public void ChoiceThatTheOldPickerDoesNotHave_StaysInTheViewModel([Values("page", "layout", "source")] string viewModelOwner)
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var oldPicker = new Picker { ItemsSource = new[] { "S", "M" } }.Bind(
			Picker.SelectedItemProperty,
			getter: static (OrderViewModel order) => order.Size,
			setter: static (OrderViewModel order, string? size) => order.Size = size,
			source: viewModelOwner is "source" ? viewModel : null);
		var layout = new Grid { oldPicker };
		var page = new RebuildablePage { Content = layout };
		page.AssignContent = () => page.Content = new Label();
		BindableObject? bindingContextOwner = viewModelOwner switch { "page" => page, "layout" => layout, _ => null };
		bindingContextOwner?.BindingContext = viewModel;
		OpenWindow(page);
		ApplyHotReload();

		// Act
		viewModel.Size = "XL";

		// Assert
		Assert.That(viewModel.Size, Is.EqualTo("XL"));
		GC.KeepAlive(oldPicker);
	}

	// The old Picker inherits the page's BindingContext once it is back on screen, and .NET MAUI binds it again when it leaves the next time
	[Test]
	public void ChoiceThatAPickerOfAFailedEditDoesNotHave_StaysInTheViewModel()
	{
		// Arrange
		using var errorConsole = new RecordingErrorConsole();
		var viewModel = new OrderViewModel();
		var firstPicker = CreateBoundSizePicker("S", "M");
		var pickerOfFailedEdit = CreateBoundSizePicker("S", "M");
		var repairedPicker = CreateBoundSizePicker("S", "M", "XL");
		var page = new RebuildablePage { BindingContext = viewModel, Content = new Grid { firstPicker } };
		OpenWindow(page);
		page.AssignContent = () =>
		{
			page.Content = new Grid { pickerOfFailedEdit };
			throw new InvalidOperationException("The edit has a mistake");
		};
		ApplyHotReload();
		page.AssignContent = () => page.Content = new Grid { repairedPicker };
		ApplyHotReload();

		FailWhenTheSelectionNeverSettles(repairedPicker);

		// Act
		repairedPicker.SelectedItem = "XL";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Size, Is.EqualTo("XL"));
			Assert.That(repairedPicker.SelectedItem, Is.EqualTo("XL"));
		});
		GC.KeepAlive(firstPicker);
		GC.KeepAlive(pickerOfFailedEdit);
	}

	[Test]
	public void ChoiceThatAKeptThenReplacedPickerDoesNotHave_StaysInTheViewModel()
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var keptPicker = CreateBoundSizePicker("S", "M");
		var newPicker = CreateBoundSizePicker("S", "M", "XL");
		var page = new RebuildablePage { BindingContext = viewModel, Content = new Grid { keptPicker } };
		page.AssignContent = () => page.Content = new Grid { keptPicker };
		OpenWindow(page);
		ApplyHotReload();
		page.AssignContent = () => page.Content = new Grid { newPicker };
		ApplyHotReload();

		FailWhenTheSelectionNeverSettles(newPicker);

		// Act
		newPicker.SelectedItem = "XL";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Size, Is.EqualTo("XL"));
			Assert.That(newPicker.SelectedItem, Is.EqualTo("XL"));
		});
		GC.KeepAlive(keptPicker);
	}

	// Also covers the private method of .NET MAUI that this needs: without it, only the BindingContext gets its binding back
	[Test]
	public void KeptViewWithABoundBindingContext_FollowsItsItemAfterARebuild()
	{
		// Arrange
		var item = new OrderViewModel();
		var selection = new ContentView { BindingContext = item };
		var label = new Label().Bind(Label.TextProperty, static (OrderViewModel order) => order.Note);
		label.SetBinding(BindableObject.BindingContextProperty, new Binding(nameof(BindableObject.BindingContext), source: selection));
		var page = new RebuildablePage { BindingContext = new OrderViewModel(), Content = new Grid { label } };
		page.AssignContent = () => page.Content = new Grid { label };
		OpenWindow(page);
		ApplyHotReload();

		// Act
		item.Note = "changed";

		// Assert
		Assert.That(label.Text, Is.EqualTo("changed"));
	}

	// Such as a form for the selected item, while nothing is selected
	[Test]
	public void KeptInputWhoseBoundBindingContextIsNullDuringTheEdit_FollowsTheNextItem()
	{
		// Arrange
		var item = new OrderViewModel();
		var selection = new ContentView();
		var entry = (Entry)inputs.Single(static input => input.Name is "Entry").Create();
		entry.SetBinding(BindableObject.BindingContextProperty, new Binding(nameof(BindableObject.BindingContext), source: selection));
		var page = new RebuildablePage { Content = new Grid { entry } };
		page.AssignContent = () => page.Content = new Grid { entry };
		OpenWindow(page);
		ApplyHotReload();

		// Act
		selection.BindingContext = item;

		// Assert
		Assert.That(entry.Text, Is.EqualTo("note"));
	}

	// The app's handler of SelectionChanged often clears its details for an empty selection
	[Test]
	public void Rebuild_RaisesNoSelectionChangedForAnEmptySelection([Values(SelectionMode.Single, SelectionMode.Multiple)] SelectionMode selectionMode, [Values] bool isKeptByThePage)
	{
		// Arrange
		var emptySelections = 0;
		var list = new CollectionView { SelectionMode = selectionMode };
		list.SetBinding(CollectionView.ItemsSourceProperty, new Binding(nameof(OrderViewModel.Sizes)));
		list.SetBinding(
			selectionMode is SelectionMode.Single ? CollectionView.SelectedItemProperty : CollectionView.SelectedItemsProperty,
			new Binding(selectionMode is SelectionMode.Single ? nameof(OrderViewModel.Size) : nameof(OrderViewModel.SelectedSizes)));
		var page = new RebuildablePage { BindingContext = new OrderViewModel(), Content = new Grid { list } };
		page.AssignContent = () => page.Content = new Grid { isKeptByThePage ? list : new Label() };
		OpenWindow(page);
		list.SelectionChanged += (_, args) => emptySelections += args.CurrentSelection.Count is 0 ? 1 : 0;

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(emptySelections, Is.Zero);
	}

	// Its native list would go on following the collection
	[Test]
	public void OldList_HasNoItems()
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var list = new CollectionView();
		list.SetBinding(CollectionView.ItemsSourceProperty, new Binding(nameof(OrderViewModel.Sizes)));
		var page = new RebuildablePage { BindingContext = viewModel, Content = new Grid { list } };
		page.AssignContent = () => page.Content = new Label();
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(list.ItemsSource, Is.Null);
	}

	[Test]
	public void ListThatThePageKeeps_KeepsItsItems()
	{
		// Arrange
		var itemsChanges = 0;
		var viewModel = new OrderViewModel();
		var list = (CollectionView)inputs.Single(static input => input.Name is "CollectionView").Create();
		var page = new RebuildablePage { BindingContext = viewModel, Content = new Grid { list } };
		page.AssignContent = () => page.Content = new Grid { list };
		OpenWindow(page);
		list.PropertyChanged += (_, args) => itemsChanges += args.PropertyName is nameof(CollectionView.ItemsSource) ? 1 : 0;

		// Act
		ApplyHotReload();
		viewModel.Size = "L";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(itemsChanges, Is.Zero);
			Assert.That(list.ItemsSource, Is.SameAs(viewModel.Sizes));
			Assert.That(list.SelectedItem, Is.EqualTo("L"));
		});
	}

	[Test]
	public void ListWithItsOwnBindingContext_HasItsItemsWhenThePageShowsItAgainLater()
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var list = (CollectionView)inputs.Single(static input => input.Name is "CollectionView").Create();
		list.BindingContext = viewModel;
		var page = new RebuildablePage { BindingContext = new object(), Content = new Grid { list } };
		page.AssignContent = () => page.Content = new Label();
		OpenWindow(page);
		ApplyHotReload();

		// Act
		page.Content = new Grid { list };

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(list.ItemsSource, Is.SameAs(viewModel.Sizes));
			Assert.That(list.SelectedItem, Is.EqualTo("M"));
		});
	}

	[Test]
	public void InputThatThePageKeeps_FollowsTheNextBindingContext([Values] bool hasBoundBindingContext)
	{
		// Arrange
		var firstViewModel = new OrderViewModel();
		var secondViewModel = new OrderViewModel { Size = "S" };
		var picker = (Picker)inputsThatResetTheirValue[0].Create();
		var page = new RebuildablePage { BindingContext = firstViewModel };
		page.AssignContent = () => page.Content = new Grid { picker };
		page.AssignContent();
		if (hasBoundBindingContext)
		{
			picker.SetBinding(BindableObject.BindingContextProperty, new Binding(nameof(BindableObject.BindingContext), source: page));
		}

		OpenWindow(page);
		ApplyHotReload();
		ApplyHotReload();

		// Act
		page.BindingContext = secondViewModel;

		// Assert
		Assert.That(picker.SelectedItem, Is.EqualTo("S"));

		// Act
		picker.SelectedItem = "L";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstViewModel.Size, Is.EqualTo("M"));
			Assert.That(secondViewModel.Size, Is.EqualTo("L"));
		});
	}

	[Test]
	public void ViewThatTheAppRemovesAfterARebuild_StillFollowsItsSource()
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var label = new Label();
		label.SetBinding(Label.TextProperty, new Binding(nameof(OrderViewModel.Note), source: viewModel));
		var layout = new Grid { label };
		var page = new RebuildablePage { Content = layout };
		OpenWindow(page);
		ApplyHotReload();

		// Act
		layout.Remove(label);
		viewModel.Note = "loaded";

		// Assert
		Assert.That(label.Text, Is.EqualTo("loaded"));
	}

	// Such as the content of a tab, when the rebuilt page starts with its first tab
	[Test]
	public void ViewThatThePageShowsAgainLater_HasItsBindings([Values] bool hasItsOwnBindingContext)
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var entry = (Entry)inputs.Single(static input => input.Name is "Entry").Create();
		var secondTab = new ContentView { Content = entry };
		if (hasItsOwnBindingContext)
		{
			secondTab.BindingContext = viewModel;
		}

		var page = new RebuildablePage { BindingContext = hasItsOwnBindingContext ? null : viewModel, Content = secondTab };
		page.AssignContent = () => page.Content = new Label();
		OpenWindow(page);
		ApplyHotReload();

		// Act
		page.Content = secondTab;
		entry.Text = "typed";

		// Assert
		Assert.That(viewModel.Note, Is.EqualTo("typed"));

		// Act
		viewModel.Note = "loaded";

		// Assert
		Assert.That(entry.Text, Is.EqualTo("loaded"));
	}

	[Test]
	public void ListInACachedTab_StillSelects_WhenTheUserChoosesTheTabAgain()
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var page = new TabStripPage(viewModel);
		OpenWindow(page);
		page.Strip.SelectedIndex = 0;
		var list = (CollectionView)page.Host.Content;
		ApplyHotReload();

		// Act
		page.Strip.SelectedIndex = 0;
		list.SelectedItem = "L";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Host.Content, Is.SameAs(list));
			Assert.That(list.ItemsSource, Is.SameAs(viewModel.Sizes));
			Assert.That(viewModel.Size, Is.EqualTo("L"));
		});
	}

	[Test]
	public void ListThatThePageShowsAgainAfterItsPlaceholder_StillSelects([Values] bool usesMarkup)
	{
		// Arrange
		var viewModel = new OrderViewModel();
		var page = new PlaceholderPage(viewModel, usesMarkup);
		OpenWindow(page);
		page.ShowSizes();
		ApplyHotReload();

		// Act
		page.ShowSizes();
		page.Sizes.SelectedItem = "L";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Sizes.ItemsSource, Is.SameAs(viewModel.Sizes));
			Assert.That(viewModel.Size, Is.EqualTo("L"));
		});

		// Act
		viewModel.Size = "S";

		// Assert
		Assert.That(page.Sizes.SelectedItem, Is.EqualTo("S"));
	}

	[Test]
	public void CellOfAListThatThePageKeeps_StaysBoundToItsItem()
	{
		// Arrange
		var item = new OrderViewModel();
		var cell = (Entry)inputs.Single(static input => input.Name is "Entry").Create();
		cell.BindingContext = item;
		var list = new CollectionView();
		list.AddLogicalChild(cell);
		var page = new RebuildablePage { Content = new Grid { list } };
		page.AssignContent = () => page.Content = new Grid { list };
		OpenWindow(page);
		ApplyHotReload();

		// Act
		cell.Text = "typed";

		// Assert
		Assert.That(item.Note, Is.EqualTo("typed"));
	}

	[Test]
	public void InputWithItsOwnBindingContext_KeepsItOnAPageWithAnotherOne([Values("child", "cell")] string place)
	{
		// Arrange
		var item = new OrderViewModel();
		var entry = (Entry)inputs.Single(static input => input.Name is "Entry").Create();
		entry.BindingContext = item;
		var list = new CollectionView();
		View kept = place is "cell" ? list : entry;
		if (place is "cell")
		{
			list.AddLogicalChild(entry);
		}

		var page = new RebuildablePage { BindingContext = new OrderViewModel(), Content = new Grid { kept } };
		page.AssignContent = () => page.Content = new Grid { kept };
		OpenWindow(page);

		// Act
		ApplyHotReload();
		entry.Text = "typed";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.BindingContext, Is.SameAs(item));
			Assert.That(item.Note, Is.EqualTo("typed"));
		});
	}

	// A cached input with its own BindingContext, while the page has the same one for now
	[Test]
	public void InputWithItsOwnBindingContext_KeepsIt_WhenThePageHadTheSameOneDuringTheEdit([Values] bool wasRebuiltBefore)
	{
		// Arrange
		var ownViewModel = new OrderViewModel();
		var nextViewModel = new OrderViewModel();
		var entry = (Entry)inputs.Single(static input => input.Name is "Entry").Create();
		var page = new RebuildablePage { BindingContext = ownViewModel, Content = new Grid { entry } };
		page.AssignContent = () => page.Content = new Grid { entry };
		OpenWindow(page);
		if (wasRebuiltBefore)
		{
			page.BindingContext = new OrderViewModel();
			ApplyHotReload();
			page.BindingContext = ownViewModel;
		}

		entry.BindingContext = ownViewModel;

		// Act
		ApplyHotReload();
		page.BindingContext = nextViewModel;
		entry.Text = "typed";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(ownViewModel.Note, Is.EqualTo("typed"));
			Assert.That(nextViewModel.Note, Is.EqualTo(new OrderViewModel().Note));
		});
	}

	[Test]
	public void RebuildThatThrows_LeavesTheBindingsOfTheUIOnScreen()
	{
		// Arrange
		using var errorConsole = new RecordingErrorConsole();
		var viewModel = new OrderViewModel();
		var picker = (Picker)inputsThatResetTheirValue[0].Create();
		var page = new RebuildablePage { BindingContext = viewModel, Content = new Grid { picker } };
		page.AssignContent = static () => throw new InvalidOperationException("The edit has a mistake");
		OpenWindow(page);
		ApplyHotReload();

		// Act
		picker.SelectedItem = "L";

		// Assert
		Assert.That(viewModel.Size, Is.EqualTo("L"));
	}

	static Picker CreateBoundSizePicker(params string[] sizes) => new Picker { ItemsSource = sizes }.Bind(
		Picker.SelectedItemProperty,
		getter: static (OrderViewModel order) => order.Size,
		setter: static (OrderViewModel order, string? size) => order.Size = size);

	// With two bound Pickers, the new one writes the choice and null in turns without end. An exception from its event ends that, so that a regression fails instead of hanging
	static void FailWhenTheSelectionNeverSettles(Picker picker)
	{
		var changeCount = 0;
		picker.SelectedIndexChanged += (_, _) =>
		{
			if (++changeCount > 20)
			{
				throw new InvalidOperationException("The selection never settles");
			}
		};
	}

	public sealed record BoundInput(string Name, Func<View> CreateUnbound, params (BindableProperty Property, string Path)[] Bindings)
	{
		// Markup's own Bind already ignores a value that a control resets while it loses its BindingContext. SetBinding doesn't
		public View Create()
		{
			var view = CreateUnbound();
			foreach (var (property, path) in Bindings)
			{
				view.SetBinding(property, new Binding(path));
			}

			return view;
		}

		public override string ToString() => Name;
	}

	[RebuildOnHotReload]
	sealed partial class TabStripPage : ContentPage
	{
		readonly Picker strip;

		readonly ContentView host;
		CollectionView? sizesTab;

		public TabStripPage(OrderViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout
			{
				new Picker { ItemsSource = new[] { "Sizes", "About" } }.Assign(out strip),
				new ContentView().Assign(out host)
			};
			strip.SelectedIndexChanged += ShowTab;
		}

		public Picker Strip => strip;

		public ContentView Host => host;

		void ShowTab(object? sender, EventArgs args) => host.Content = strip.SelectedIndex switch
		{
			0 => sizesTab ??= new CollectionView { SelectionMode = SelectionMode.Single }
				.Bind(CollectionView.ItemsSourceProperty, static (OrderViewModel order) => order.Sizes)
				.Bind(CollectionView.SelectedItemProperty, static (OrderViewModel order) => order.Size, static (OrderViewModel order, string? size) => order.Size = size),
			_ => null
		};
	}

	[RebuildOnHotReload]
	sealed partial class PlaceholderPage : ContentPage
	{
		public PlaceholderPage(OrderViewModel viewModel, bool usesMarkup)
		{
			BindingContext = viewModel;
			Sizes = new CollectionView { SelectionMode = SelectionMode.Single };
			if (usesMarkup)
			{
				Sizes.Bind(CollectionView.ItemsSourceProperty, static (OrderViewModel order) => order.Sizes)
					.Bind(CollectionView.SelectedItemProperty, static (OrderViewModel order) => order.Size, static (OrderViewModel order, string? size) => order.Size = size);
			}
			else
			{
				Sizes.SetBinding(CollectionView.ItemsSourceProperty, new Binding(nameof(OrderViewModel.Sizes)));
				Sizes.SetBinding(CollectionView.SelectedItemProperty, new Binding(nameof(OrderViewModel.Size)));
			}

			Content = new ActivityIndicator { IsRunning = true };
		}

		public CollectionView Sizes { get; }

		public void ShowSizes() => Content = Sizes;
	}

	sealed class SizeView : ContentView
	{
		public static readonly BindableProperty SizesProperty = BindableProperty.Create(nameof(Sizes), typeof(IList), typeof(SizeView));
		public static readonly BindableProperty SizeProperty = BindableProperty.Create(nameof(Size), typeof(string), typeof(SizeView), defaultBindingMode: BindingMode.TwoWay);

		public SizeView()
		{
			var picker = new Picker();
			picker.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(Sizes), source: this));
			picker.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(Size), source: this));
			Content = picker;
		}

		public IList? Sizes
		{
			get => (IList?)GetValue(SizesProperty);
			set => SetValue(SizesProperty, value);
		}

		public string? Size
		{
			get => (string?)GetValue(SizeProperty);
			set => SetValue(SizeProperty, value);
		}
	}

	sealed class OrderViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public (string? Size, int SizeIndex, double Amount) Order => (Size, SizeIndex, Amount);

		public string[] Sizes { get; } = ["S", "M", "L"];

		public ObservableCollection<object> SelectedSizes { get; } = ["S", "M"];

		public double MaximumAmount { get; } = 100;

		public string? Size { get; set => SetProperty(ref field, value); } = "M";

		public int SizeIndex { get; set => SetProperty(ref field, value); } = 1;

		public double Amount { get; set => SetProperty(ref field, value); } = 50;

		public bool IsGift { get; set => SetProperty(ref field, value); } = true;

		public string? Note { get; set => SetProperty(ref field, value); } = "note";

		public DateTime? DeliveryDate { get; set => SetProperty(ref field, value); } = new DateTime(2026, 7, 5);

		public TimeSpan? DeliveryTime { get; set => SetProperty(ref field, value); } = new TimeSpan(9, 30, 0);

		void SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = "")
		{
			if (!EqualityComparer<T>.Default.Equals(field, value))
			{
				field = value;
				PropertyChanged?.Invoke(this, new(propertyName));
			}
		}
	}
}