using System.ComponentModel;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Internals;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// .NET MAUI has its own DataTemplateExtensions in Microsoft.Maui.Controls.Internals, so this file also shows that both usings compile
class DataTemplateExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void Set_CreatedObjects_GetTheValue()
	{
		// Arrange
		var template = new DataTemplate(() => new Label { FontSize = 10 }).Set(Label.FontSizeProperty, 20d);

		// Act
		var first = (Label)template.CreateContent();
		var second = (Label)template.CreateContent();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(first, Is.Not.SameAs(second));
			Assert.That(first.FontSize, Is.EqualTo(20));
			Assert.That(second.FontSize, Is.EqualTo(20));
		}
	}

	[Test]
	public void Bind_CreatedObjects_FollowTheirOwnItem()
	{
		// Arrange
		var template = new DataTemplate<PersonRow>()
			.Set(VisualElement.HeightRequestProperty, 40d)
			.Bind(PersonRow.NameProperty, BindingBase.Create(static (Person person) => person.Name));
		var firstPerson = new Person { Name = "Ada" };
		var secondPerson = new Person { Name = "Grace" };
		var otherPerson = new Person { Name = "Katherine" };
		var first = (PersonRow)template.CreateContent();
		var second = (PersonRow)template.CreateContent();

		// Act
		first.BindingContext = firstPerson;
		second.BindingContext = secondPerson;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((first.Name, first.HeightRequest), Is.EqualTo(("Ada", 40d)));
			Assert.That((second.Name, second.HeightRequest), Is.EqualTo(("Grace", 40d)));
		}

		// Act
		firstPerson.Name = "Hedy";
		second.BindingContext = otherPerson;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(first.Name, Is.EqualTo("Hedy"));
			Assert.That(second.Name, Is.EqualTo("Katherine"));
		}
	}

	[Test]
	public void Bind_PropertySetByTheLambda_ReplacesIt()
	{
		// Arrange
		var template = new DataTemplate(static () => new Label { Text = "from the lambda" })
			.Bind(Label.TextProperty, BindingBase.Create(static (Person person) => person.Name));

		// Act
		var label = (Label)template.CreateContent();
		label.BindingContext = new Person { Name = "Ada" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("Ada"));
	}

	[Test]
	public void Bind_AfterSet_UsesTheBinding()
	{
		// Arrange
		var template = new DataTemplate<Label>();

		// Act
		template.Set(Label.TextProperty, "value").Bind(Label.TextProperty, BindingBase.Create(static (Person person) => person.Name));
		var label = (Label)template.CreateContent();
		label.BindingContext = new Person { Name = "Ada" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("Ada"));
	}

	[Test]
	public void Set_AfterBind_UsesTheValue()
	{
		// Arrange
		var template = new DataTemplate<Label>();

		// Act
		template.Bind(Label.TextProperty, BindingBase.Create(static (Person person) => person.Name)).Set(Label.TextProperty, "value");
		var label = (Label)template.CreateContent();
		label.BindingContext = new Person { Name = "Ada" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("value"));
	}

	[Test]
	public void Set_NullValue_ClearsTheValueOfTheCreatedObject()
	{
		// Arrange
		var template = new DataTemplate(static () => new Label { Text = "from the lambda" }).Set(Label.TextProperty, null);

		// Act
		var label = (Label)template.CreateContent();

		// Assert
		Assert.That(label.Text, Is.Null);
	}

	[Test]
	public void SetAndBind_Null_ThrowArgumentNullException()
	{
		// Arrange
		var template = new DataTemplate<Label>();

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => template.Set(null!, 1), Throws.ArgumentNullException);
			Assert.That(() => template.Bind(null!, BindingBase.Create(static (Person person) => person.Name)), Throws.ArgumentNullException);
			Assert.That(() => template.Bind(Label.TextProperty, null!), Throws.ArgumentNullException);
		}
	}

	[Test]
	public void SetAndBind_SupportDerivedFromDataTemplate_ReturnTheSameInstanceAsItsOwnType()
	{
		// Arrange
		var template = new DataTemplate<Label>();

		// Act
		DataTemplate<Label> afterSet = template.Set(Label.FontSizeProperty, 20d);
		DataTemplate<Label> afterBind = template.Bind(Label.TextProperty, BindingBase.Create(static (Person person) => person.Name));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(afterSet, Is.SameAs(template));
			Assert.That(afterBind, Is.SameAs(template));
		}
	}

	[Test]
	public void SetAndBind_DataTemplateSelector_AreIgnoredByMaui()
	{
		// Arrange
		var selector = new TemplateSelector<Person>().Default(() => new Label { FontSize = 10 });
		var person = new Person { Name = "Ada" };

		// Act
		selector.Set(Label.FontSizeProperty, 20d).Bind(Label.TextProperty, BindingBase.Create(static (Person item) => item.Name));
		var label = (Label)selector.CreateContent(person, new CollectionView());
		label.BindingContext = person;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.FontSize, Is.EqualTo(10));
			Assert.That(label.Text, Is.Null.Or.Empty);
		}
	}

	internal class PersonRow : ContentView
	{
		public static readonly BindableProperty NameProperty = BindableProperty.Create(nameof(Name), typeof(string), typeof(PersonRow));

		public string? Name
		{
			get => (string?)GetValue(NameProperty);
			set => SetValue(NameProperty, value);
		}
	}

	internal class Person : INotifyPropertyChanged
	{
		string name = string.Empty;

		public event PropertyChangedEventHandler? PropertyChanged;

		public string Name
		{
			get => name;
			set
			{
				name = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
			}
		}
	}
}