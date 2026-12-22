using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

class SetTests : BaseMarkupTestFixture<Label>
{
	[Test]
	public void Set_NormalProperty_SetsValue()
	{
		// Act
		Bindable.Set(Label.TextProperty, "Hello");

		// Assert
		Assert.That(Bindable.Text, Is.EqualTo("Hello"));
	}

	[Test]
	public void Set_AttachedProperty_SetsValue()
	{
		// Act
		Bindable.Set(SemanticProperties.DescriptionProperty, "A label");

		// Assert
		Assert.That(SemanticProperties.GetDescription(Bindable), Is.EqualTo("A label"));
	}

	[Test]
	public void Set_Null_ClearsValue()
	{
		// Arrange
		Bindable.Text = "Hello";

		// Act
		Bindable.Set(Label.TextProperty, null);

		// Assert
		Assert.That(Bindable.Text, Is.Null);
	}

	[Test]
	public void Set_ReturnsTheSameInstance()
	{
		// Act
		var result = Bindable.Set(Label.TextProperty, "Hello");

		// Assert
		Assert.That(result, Is.SameAs(Bindable));
	}

	[Test]
	public void Set_NullProperty_ThrowsArgumentNullException()
	{
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => Bindable.Set(null!, "Hello"));
	}

	[Test]
	public void Set_DerivedLabel_ChainsWithTheDerivedType()
	{
		// Act
		DerivedFromLabel label = new DerivedFromLabel()
			.Set(Label.TextProperty, "Hello")
			.Set(Grid.RowProperty, 2);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.Text, Is.EqualTo("Hello"));
			Assert.That(Grid.GetRow(label), Is.EqualTo(2));
		}
	}

	class DerivedFromLabel : Label;
}