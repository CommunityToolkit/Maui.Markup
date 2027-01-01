using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class PickerExtensionsTests : BaseMarkupTestFixture<Picker>
{
	static readonly Person ada = new("Ada", new Home("London"), 36);
	static readonly Person nobody = new("Nobody", null, 7);

	enum Size { Small, Medium, Large }

	[Test]
	public void Items_SeveralTexts_AddsThemInOrder()
	{
		// Act
		var actual = Bindable.Items("Small", "Medium", "Large");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(Bindable.Items, Is.EqualTo(new[] { "Small", "Medium", "Large" }));
		}
	}

	[Test]
	public void Items_NullText_SkipsIt()
	{
		// Act
		Bindable.Items("a", null, "b");

		// Assert
		Assert.That(Bindable.Items, Is.EqualTo(new[] { "a", "b" }));
	}

	[TestCase(true, new[] { "Small", "Large" })]
	[TestCase(false, new[] { "Small" })]
	public void Items_ListChosenByACondition_AddsTheTextsOfThatList(bool isLarge, string[] expected)
	{
		// Act
		Bindable.Items(isLarge ? ["Small", "Large"] : ["Small"]);

		// Assert
		Assert.That(Bindable.Items, Is.EqualTo(expected));
	}

	[Test]
	public void Items_CalledTwice_AddsBothTimes()
	{
		// Act
		Bindable.Items("a").Items("a", "b");

		// Assert
		Assert.That(Bindable.Items, Is.EqualTo(new[] { "a", "a", "b" }));
	}

	[Test]
	public void Items_SpreadOfAList_AddsEveryText()
	{
		// Arrange
		List<string> names = ["a", "b"];

		// Act
		Bindable.Items([.. names]);

		// Assert
		Assert.That(Bindable.Items, Is.EqualTo(names));
	}

	[Test]
	public void Items_WithItemsSource_ThrowsAndKeepsTheItems()
	{
		// Arrange
		Bindable.ItemsSource(new[] { "a" });

		// Act & Assert
		Assert.That(() => Bindable.Items("b"), Throws.InvalidOperationException);
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "a" }));
	}

	[Test]
	public void Items_AfterSelectedIndex_SelectsThatText()
	{
		// Act
		Bindable.SelectedIndex(1).Items("Small", "Medium", "Large");

		// Assert
		Assert.That(Bindable.SelectedItem, Is.EqualTo("Medium"));
	}

	[Test]
	public void Items_AfterSelectedItem_LosesTheSelectedItem()
	{
		// Act
		Bindable.SelectedItem("Medium").Items("Small", "Medium");

		// Assert
		Assert.That(Bindable.SelectedItem, Is.Null);
	}

	[Test]
	public void ItemDisplayBinding_Getter_ShowsItsTextForEachItem()
	{
		// Act
		var actual = Bindable.ItemsSource(new[] { ada, nobody })
			.ItemDisplayBinding(static (Person person) => person.Name);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "Ada", "Nobody" }));
		}
	}

	[Test]
	public void ItemDisplayBinding_NestedPathWithANullLevel_ShowsAnEmptyText()
	{
		// Act
		Bindable.ItemsSource(new[] { ada, nobody })
			.ItemDisplayBinding(static (Person person) => person.Home?.City);

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "London", "" }));
	}

	[Test]
	public void ItemDisplayBinding_GetterWithLogic_ShowsWhatItReturns()
	{
		// Act
		Bindable.ItemsSource(new[] { ada, nobody })
			.ItemDisplayBinding(static (Person person) => $"{person.Name} ({person.Home?.City ?? "-"}, {person.Age switch { < 18 => "child", _ => "adult" }})");

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "Ada (London, adult)", "Nobody (-, child)" }));
	}

	[Test]
	public void ItemDisplayBinding_EnumItems_ShowsWhatTheGetterReturns()
	{
		// Act
		Bindable.ItemsSource(Enum.GetValues<Size>())
			.ItemDisplayBinding(static (Size size) => size switch { Size.Small => "S", Size.Medium => "M", _ => "L" });

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "S", "M", "L" }));
	}

	[Test]
	public void ItemDisplayBinding_IntItems_ShowsWhatTheGetterReturns()
	{
		// Act
		Bindable.ItemsSource(new[] { 1, 2 })
			.ItemDisplayBinding(static (int number) => $"#{number}");

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "#1", "#2" }));
	}

	[TestCase("en-US", "1.5")]
	[TestCase("tr-TR", "1,5")]
	[TestCase("de-DE", "1,5")]
	public void ItemDisplayBinding_GetterReturnsANumberOrADate_ShowsItInTheCurrentCulture(string cultureName, string expectedPrice)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);
		var arrival = new DateOnly(2026, 1, 2);

		// Act
		var doubles = new Picker().ItemsSource(new[] { ada }).ItemDisplayBinding(static (Person _) => 1.5);
		var decimals = new Picker().ItemsSource(new[] { ada }).ItemDisplayBinding(static (Person _) => 1.5m);
		var ages = new Picker().ItemsSource(new[] { ada }).ItemDisplayBinding(static (Person person) => person.Age);
		var dates = new Picker().ItemsSource(new[] { arrival }).ItemDisplayBinding(static (DateOnly day) => day);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetTexts(doubles), Is.EqualTo(new[] { expectedPrice }));
			Assert.That(GetTexts(decimals), Is.EqualTo(new[] { expectedPrice }));
			Assert.That(GetTexts(ages), Is.EqualTo(new[] { "36" }));
			Assert.That(GetTexts(dates), Is.EqualTo(new[] { arrival.ToString(CultureInfo.CurrentCulture) }));
		}
	}

	[Test]
	public void ItemDisplayBinding_NullItem_ShowsAnEmptyText()
	{
		// Act
		Bindable.ItemsSource(new[] { ada, null })
			.ItemDisplayBinding(static (Person person) => person.Name);

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "Ada", "" }));
	}

	[Test]
	public void ItemDisplayBinding_ItemOfAnotherType_ShowsAnEmptyText()
	{
		// Act
		Bindable.ItemsSource(new object[] { ada, 7 })
			.ItemDisplayBinding(static (Person person) => person.Name);

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "Ada", "" }));
	}

	[Test]
	public void ItemDisplayBinding_GetterThatThrows_ShowsAnEmptyText()
	{
		// Act
		Bindable.ItemsSource(new[] { ada, nobody })
			.ItemDisplayBinding(static (Person person) => person.Home is null ? throw new InvalidOperationException() : person.Home.City);

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "London", "" }));
	}

	[Test]
	public void ItemDisplayBinding_NullGetter_ThrowsArgumentNullException()
	{
		// Act & Assert
		Assert.That(() => Bindable.ItemDisplayBinding((Func<Person, string>)null!),
			Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("getter"));
	}

	[Test]
	public void ItemDisplayBinding_BindingCreateInTheChain_ShowsTheProperty()
	{
		// Act
		Bindable.ItemsSource(new[] { ada })
			.ItemDisplayBinding(Binding.Create(static (Person person) => person.Name));

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "Ada" }));
	}

	[Test]
	public void ItemDisplayBinding_NullBindingAfterAGetter_ShowsToStringAgain()
	{
		// Arrange
		Bindable.ItemsSource(new[] { ada })
			.ItemDisplayBinding(static (Person person) => person.Name);

		// Act
		Bindable.ItemDisplayBinding(null);

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { ada.ToString() }));
	}

	[Test]
	public void ItemDisplayBinding_ObservableCollectionThatGrows_ShowsTheNewItem()
	{
		// Arrange
		var people = new ObservableCollection<Person> { ada };
		Bindable.ItemsSource(people)
			.ItemDisplayBinding(static (Person person) => person.Name);

		// Act
		people.Add(nobody);

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "Ada", "Nobody" }));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public void ItemDisplayBinding_TextWithDottedAndDotlessI_ShowsItUnchanged(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);

		// Act
		Bindable.ItemsSource(new[] { "iIıİ" })
			.ItemDisplayBinding(static (string item) => $"{item} title TITLE");

		// Assert
		Assert.That(GetTexts(Bindable), Is.EqualTo(new[] { "iIıİ title TITLE" }));
	}

	[Test]
	public void Title_NullAfterAValue_ClearsIt()
	{
		// Arrange
		Bindable.Title("Size").TitleColor(Colors.Red);

		// Act
		Bindable.Title(null).TitleColor(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Title, Is.Null);
			Assert.That(Bindable.TitleColor, Is.Null);
		}
	}

	[Test]
	public void ItemsSource_NullAfterAValue_ClearsTheItemsAndTheSelection()
	{
		// Arrange
		Bindable.ItemsSource(new[] { "a" }).SelectedItem("a");

		// Act
		Bindable.ItemsSource(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.ItemsSource, Is.Null);
			Assert.That(Bindable.Items, Is.Empty);
			Assert.That(Bindable.SelectedItem, Is.Null);
		}
	}

	[Test]
	public void SelectedItem_NullAfterAValue_ClearsTheSelection()
	{
		// Arrange
		Bindable.Items("a", "b").SelectedItem("b");

		// Act
		Bindable.SelectedItem(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.SelectedItem, Is.Null);
			Assert.That(Bindable.SelectedIndex, Is.EqualTo(-1));
		}
	}

	[Test]
	public void SelectedItem_BoundWhileItemsSourceIsEmpty_IsLostUntilItIsSetAfterTheListHasLoaded()
	{
		// Arrange
		var viewModel = new TeamViewModel { Leader = ada };
		var people = new ObservableCollection<Person>();
		Bindable.BindingContext = viewModel;
		Bindable.ItemsSource(people)
			.Bind(Picker.SelectedItemProperty, static (TeamViewModel vm) => vm.Leader, static (TeamViewModel vm, Person? leader) => vm.Leader = leader);

		// Act
		Bindable.Handler = new ViewHandlerStub<Picker>();
		var leaderWhileTheListIsEmpty = viewModel.Leader;
		people.Add(nobody);
		people.Add(ada);
		var selectedItemAfterLoading = Bindable.SelectedItem;
		viewModel.Leader = ada;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(leaderWhileTheListIsEmpty, Is.Null);
			Assert.That(selectedItemAfterLoading, Is.Null);
			Assert.That(Bindable.SelectedItem, Is.EqualTo(ada));
			Assert.That(Bindable.SelectedIndex, Is.EqualTo(1));
		}
	}

	[Test]
	public void IsOpen_SetBeforeTheHandler_RaisesOpenedOnceWhenTheHandlerIsAttached()
	{
		// Arrange
		var openedCount = 0;
		Bindable.OnOpened(() => openedCount++).IsOpen(true);
		var openedCountWithoutHandler = openedCount;

		// Act
		Bindable.Handler = new ViewHandlerStub<Picker>();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(openedCountWithoutHandler, Is.Zero);
			Assert.That(openedCount, Is.EqualTo(1));
		}
	}

	[Test]
	public void SupportDerivedFromPicker()
	{
		// Arrange
		var picker = new DerivedPicker();

		// Act
		DerivedPicker actual = picker
			.ItemsSource(new[] { ada })
			.ItemDisplayBinding(static (Person person) => person.Name)
			.SelectedIndex(0);
		DerivedPicker actualWithTexts = new DerivedPicker().Items("a", "b").SelectedIndex(1);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(picker));
			Assert.That(GetTexts(actual), Is.EqualTo(new[] { "Ada" }));
			Assert.That(actualWithTexts.SelectedItem, Is.EqualTo("b"));
		}
	}

	// Reads the texts as a handler does
	static List<string> GetTexts(IPicker picker) => [.. Enumerable.Range(0, picker.GetCount()).Select(picker.GetItem)];

	internal record Home(string City);

	internal record Person(string Name, Home? Home, int Age);

	internal sealed class TeamViewModel : System.ComponentModel.INotifyPropertyChanged
	{
		Person? leader;

		public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

		public Person? Leader
		{
			get => leader;
			set
			{
				leader = value;
				PropertyChanged?.Invoke(this, new(nameof(Leader)));
			}
		}
	}

	class DerivedPicker : Picker;
}