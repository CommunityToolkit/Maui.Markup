using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TemplateSelectorTests : BaseMarkupTestFixture
{
	[Test]
	public void TemplateSelector_SeveralCases_TheFirstMatchWinsAndKeepsItsTemplate()
	{
		// Arrange
		var assistantTemplate = new DataTemplate(() => new Label { Text = "assistant" });
		var selector = new TemplateSelector<ChatMessage>()
			.Default(assistantTemplate)
			.Case<UserMessage>(() => new Label { Text = "user" })
			.When(static message => message.IsSystem, () => new Label { Text = "system" });
		var container = new CollectionView();

		// Act
		var user = selector.SelectTemplate(new UserMessage(true), container);
		var system = selector.SelectTemplate(new ChatMessage(true), container);
		var assistant = selector.SelectTemplate(new ChatMessage(false), container);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((Label)user.CreateContent()).Text, Is.EqualTo("user"));
			Assert.That(((Label)system.CreateContent()).Text, Is.EqualTo("system"));
			Assert.That(assistant, Is.SameAs(assistantTemplate));
			Assert.That(selector.SelectTemplate(new UserMessage(false), container), Is.SameAs(user));
			Assert.That(selector.SelectTemplate(null!, container), Is.SameAs(assistantTemplate));
			Assert.That(selector.SelectTemplate("not a message", container), Is.SameAs(assistantTemplate));
		}
	}

	[Test]
	public void TemplateSelector_ValueTypeItems_ChoosesByValue()
	{
		// Arrange
		var selector = new TemplateSelector<int>()
			.When(static page => page is 0, () => new Label())
			.When(static page => page is 1, new DataTemplate<Button>());

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(selector.SelectTemplate(0, new CarouselView()).CreateContent(), Is.TypeOf<Label>());
			Assert.That(selector.SelectTemplate(1, new CarouselView()).CreateContent(), Is.TypeOf<Button>());
		}
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public void TemplateSelector_NoCaseMatches_ThrowsAndNamesTheItemsType()
	{
		// Arrange
		var selector = new TemplateSelector<object>().Case<string>(() => new Label());

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => selector.SelectTemplate(new InvoiceLine(), new CollectionView()), Throws.InvalidOperationException.With.Message.EqualTo("No case of TemplateSelector<System.Object> matches an item of type CommunityToolkit.Maui.Markup.UnitTests.TemplateSelectorTests+InvoiceLine. Add a Case or When for it, or a Default."));
			Assert.That(() => selector.SelectTemplate(null!, new CollectionView()), Throws.InvalidOperationException.With.Message.Contains("an item of type null"));
		}
	}

	[Test]
	public void TemplateSelector_NullArguments_Throw()
	{
		// Arrange
		var selector = new TemplateSelector<ChatMessage>();

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => selector.Case<UserMessage>(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("template"));
			Assert.That(() => selector.Case<UserMessage>((Func<object>)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("loadTemplate"));
			Assert.That(() => selector.When(null!, () => new Label()), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("isMatch"));
			Assert.That(() => selector.Default(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("template"));
		}
	}

	[Test]
	public void Default_CalledTwice_UsesTheSecondTemplate()
	{
		// Arrange
		var firstTemplate = new DataTemplate(() => new Label());
		var secondTemplate = new DataTemplate(() => new Label());
		var selector = new TemplateSelector<ChatMessage>().Default(firstTemplate).Default(secondTemplate);

		// Act
		var template = selector.SelectTemplate(new ChatMessage(false), new CollectionView());

		// Assert
		Assert.That(template, Is.SameAs(secondTemplate));
	}

	[Test]
	public void TemplateSelector_CaseHoldsAnotherSelector_ThrowsFromMaui()
	{
		// Arrange
		var selector = new TemplateSelector<ChatMessage>().Default(new TemplateSelector<ChatMessage>().Default(() => new Label()));

		// Act & Assert
		Assert.That(() => selector.SelectTemplate(new ChatMessage(true), new CollectionView()), Throws.TypeOf<NotSupportedException>().With.Message.EqualTo("DataTemplateSelector.OnSelectTemplate must not return another DataTemplateSelector"));
	}

	[Test]
	public void FuncDataTemplateSelector_BothConstructors_ChooseTheTemplate()
	{
		// Arrange
		var evenTemplate = new DataTemplate(() => new Label());
		var oddTemplate = new DataTemplate(() => new Label());
		string[] items = ["zero", "one"];
		var collectionView = new CollectionView { ItemsSource = items };

		// Act
		var byItem = new FuncDataTemplateSelector<string>(item => item is "zero" ? evenTemplate : oddTemplate);
		var byContainer = new FuncDataTemplateSelector<string>((item, container) => ((string[])((ItemsView)container).ItemsSource).IndexOf(item) % 2 is 0 ? evenTemplate : oddTemplate);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(byItem.SelectTemplate("one", collectionView), Is.SameAs(oddTemplate));
			Assert.That(byContainer.SelectTemplate("zero", collectionView), Is.SameAs(evenTemplate));
			Assert.That(byContainer.SelectTemplate("one", collectionView), Is.SameAs(oddTemplate));
			Assert.That(() => byItem.SelectTemplate(new InvoiceLine(), collectionView), Throws.InvalidOperationException.With.Message.EqualTo("FuncDataTemplateSelector<System.String> can't choose a template for an item of type CommunityToolkit.Maui.Markup.UnitTests.TemplateSelectorTests+InvoiceLine."));
			Assert.That(static () => new FuncDataTemplateSelector<string>((Func<string, DataTemplate>)null!), Throws.ArgumentNullException);
			Assert.That(static () => new FuncDataTemplateSelector<string>((Func<string, BindableObject, DataTemplate>)null!), Throws.ArgumentNullException);
		}
	}

	record ChatMessage(bool IsSystem);

	record UserMessage(bool IsSystem) : ChatMessage(IsSystem);

	class InvoiceLine;
}