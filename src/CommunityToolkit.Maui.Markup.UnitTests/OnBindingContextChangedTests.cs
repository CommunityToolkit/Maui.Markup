using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class OnBindingContextChangedTests : BaseMarkupTestFixture
{
	[Test]
	public void OnBindingContextChanged_TypedHandler_GetsTheElementAndItsNewContext()
	{
		// Arrange
		var label = new Label().OnBindingContextChanged(static (Label label, Story story) => label.Text = story.Title);

		// Act
		label.BindingContext = new Story("First");
		var firstText = label.Text;
		label.BindingContext = new Story("Second");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(firstText, Is.EqualTo("First"));
			Assert.That(label.Text, Is.EqualTo("Second"));
		}
	}

	[Test]
	public void OnBindingContextChanged_NullOrOtherContext_DoesNotRunTheTypedHandler()
	{
		// Arrange
		var titles = new List<string>();
		var label = new Label { BindingContext = new Story("Set before the call") }
			.OnBindingContextChanged((Label _, Story story) => titles.Add(story.Title));

		// Act
		label.BindingContext = null;
		label.BindingContext = "another type";
		label.BindingContext = new Story("Story");

		// Assert
		Assert.That(titles, Is.EqualTo(new[] { "Story" }));
	}

	[Test]
	public void OnBindingContextChanged_TypedAsyncHandlerThrowsAfterAwait_ExceptionSurfaces()
	{
		// Arrange
		using var context = new RecordingSynchronizationContext();
		var loadSource = new TaskCompletionSource();
		var label = new Label().OnBindingContextChanged(async (Label _, Story story) =>
		{
			await loadSource.Task;
			throw new InvalidOperationException(story.Title);
		});

		// Act
		label.BindingContext = new Story("Story");
		loadSource.SetResult();

		// Assert
		Assert.That(context.Exceptions.Select(static exception => exception.Message), Is.EqualTo(new[] { "Story" }));
	}

	[Test]
	public void OnBindingContextChanged_NullTypedHandler_ThrowsArgumentNullException()
	{
		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(static () => new Label().OnBindingContextChanged((Action<Label, Story>)null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("handleBindingContextChanged"));
			Assert.That(static () => new Label().OnBindingContextChanged((Func<Label, Story, Task>)null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("handleBindingContextChangedAsync"));
		}
	}

	sealed record Story(string Title);
}