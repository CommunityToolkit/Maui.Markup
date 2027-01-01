using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class RadioButtonGroupExtensionsTests : BaseMarkupTestFixture<VerticalStackLayout>
{
	const string groupName = "size";

	enum ShirtSize { Small, Large }

	[Test]
	public void RadioButtonGroupName_Name_SetsTheAttachedProperty()
	{
		// Arrange
		VerticalStackLayout? actual = null;

		// Act & Assert
		TestPropertiesSet(layout => actual = layout.RadioButtonGroupName(groupName), (RadioButtonGroup.GroupNameProperty, groupName));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void RadioButtonGroupSelectedValue_Value_SetsTheAttachedProperty()
	{
		// Arrange
		VerticalStackLayout? actual = null;

		// Act & Assert
		TestPropertiesSet(layout => actual = layout.RadioButtonGroupSelectedValue(ShirtSize.Large), (RadioButtonGroup.SelectedValueProperty, (object)ShirtSize.Large));
		Assert.That(actual, Is.SameAs(Bindable));
	}

	[Test]
	public void RadioButtonGroupName_ChildrenAlreadyAdded_NamesNestedRadioButtonsToo()
	{
		// Arrange
		var direct = new RadioButton();
		var nested = new RadioButton();
		Bindable.Children(direct, new Grid { Children = { nested } });

		// Act
		Bindable.RadioButtonGroupName(groupName);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(direct.GroupName, Is.EqualTo(groupName));
			Assert.That(nested.GroupName, Is.EqualTo(groupName));
		}
	}

	[Test]
	public void RadioButtonGroupName_ChildrenAddedLater_NamesNestedRadioButtonsToo()
	{
		// Arrange
		var direct = new RadioButton();
		var nested = new RadioButton();
		Bindable.RadioButtonGroupName(groupName);

		// Act
		Bindable.Children(direct, new Grid { Children = { nested } });

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(direct.GroupName, Is.EqualTo(groupName));
			Assert.That(nested.GroupName, Is.EqualTo(groupName));
		}
	}

	[Test]
	public void RadioButtonGroupName_RadioButtonWithItsOwnName_KeepsIt()
	{
		// Arrange
		var radioButton = new RadioButton().GroupName("color");
		Bindable.Children(radioButton);

		// Act
		Bindable.RadioButtonGroupName(groupName);

		// Assert
		Assert.That(radioButton.GroupName, Is.EqualTo("color"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void RadioButtonGroupSelectedValue_NamedGroup_ChecksTheMatchingRadioButton(bool areChildrenAddedFirst)
	{
		// Arrange
		var (small, large) = CreateRadioButtons();
		View[] children = [small, new Grid { Children = { large } }];
		Bindable.RadioButtonGroupName(groupName);

		// Act
		if (areChildrenAddedFirst)
		{
			Bindable.Children(children).RadioButtonGroupSelectedValue(ShirtSize.Large);
		}
		else
		{
			Bindable.RadioButtonGroupSelectedValue(ShirtSize.Large).Children(children);
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(small.IsChecked, Is.False);
			Assert.That(large.IsChecked, Is.True);
		}
	}

	[Test]
	public void RadioButtonGroupSelectedValue_Null_UnchecksTheCheckedRadioButton()
	{
		// Arrange
		var (small, large) = CreateRadioButtons();
		Bindable.RadioButtonGroupName(groupName).Children(small, large).RadioButtonGroupSelectedValue(ShirtSize.Large);

		// Act
		Bindable.RadioButtonGroupSelectedValue(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(small.IsChecked, Is.False);
			Assert.That(large.IsChecked, Is.False);
		}
	}

	[Test]
	public void RadioButtonGroupName_RadioButtonChecked_UpdatesTheSelectedValue()
	{
		// Arrange
		var (small, large) = CreateRadioButtons();
		Bindable.RadioButtonGroupName(groupName).Children(small, large);

		// Act
		large.IsChecked = true;

		// Assert
		Assert.That(RadioButtonGroup.GetSelectedValue(Bindable), Is.EqualTo(ShirtSize.Large));
	}

	[Test]
	public void RadioButtonGroupName_TwoWayBinding_UpdatesBothDirections()
	{
		// Arrange
		var viewModel = new ShirtViewModel { Size = ShirtSize.Large };
		var (small, large) = CreateRadioButtons();
		Bindable.RadioButtonGroupName(groupName)
			.Children(small, large)
			.Bind(RadioButtonGroup.SelectedValueProperty, static (ShirtViewModel vm) => vm.Size, static (vm, size) => vm.Size = size);

		// Act
		Bindable.BindingContext = viewModel;

		// Assert
		Assert.That(large.IsChecked, Is.True);

		// Act
		small.IsChecked = true;

		// Assert
		Assert.That(viewModel.Size, Is.EqualTo(ShirtSize.Small));
	}

	[Test]
	public void GroupName_Null_ClearsTheName()
	{
		// Arrange
		var radioButton = new RadioButton().GroupName(groupName);

		// Act
		radioButton.GroupName(null);

		// Assert
		Assert.That(radioButton.GroupName, Is.Null);
	}

	[Test]
	public void RadioButtonGroupName_NullAfterAName_RemovesItFromTheLayoutAndItsRadioButtons()
	{
		// Arrange
		var radioButton = new RadioButton();
		Bindable.Children(radioButton).RadioButtonGroupName(groupName);

		// Act
		Bindable.RadioButtonGroupName(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(RadioButtonGroup.GetGroupName(Bindable), Is.Null);
			Assert.That(radioButton.GroupName, Is.Null);
		}
	}

	[Test]
	public void SupportDerivedFromLayout()
	{
		// Arrange
		var layout = new DerivedGrid();

		// Act
		DerivedGrid actual = layout.RadioButtonGroupName(groupName).RadioButtonGroupSelectedValue(ShirtSize.Small);

		// Assert
		Assert.That(actual, Is.SameAs(layout));
	}

	static (RadioButton Small, RadioButton Large) CreateRadioButtons()
		=> (new RadioButton().Value(ShirtSize.Small), new RadioButton().Value(ShirtSize.Large));

	class ShirtViewModel
	{
		public ShirtSize Size { get; set; }
	}
}