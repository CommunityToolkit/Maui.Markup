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
		var story = new Story("Story");
		var stories = new List<Story>();
		var asyncStories = new List<Story>();
		var label = new Label { BindingContext = new Story("Set before the call") }
			.OnBindingContextChanged((Label _, Story newStory) => stories.Add(newStory))
			.OnBindingContextChanged((Label _, Story newStory) =>
			{
				asyncStories.Add(newStory);
				return Task.CompletedTask;
			});

		// Act
		label.BindingContext = null;
		label.BindingContext = "another type";
		label.BindingContext = story;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(stories, Is.EqualTo(new[] { story }));
			Assert.That(asyncStories, Is.EqualTo(new[] { story }));
		}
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