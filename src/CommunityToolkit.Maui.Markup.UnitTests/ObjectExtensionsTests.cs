using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class ObjectExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void AssignLabel()
	{
		var createdLabel = new Label().Assign(out Label assignedLabel);
		Assert.That(ReferenceEquals(createdLabel, assignedLabel));
	}

	[Test]
	public void AssignCustomLabel()
	{
		var createdLabel = new CustomLabel().Assign(out Label assignedLabel).Assign(out CustomLabel assignedCustomLabel);

		Assert.Multiple(() =>
		{
			Assert.That(ReferenceEquals(createdLabel, assignedLabel));
			Assert.That(ReferenceEquals(assignedCustomLabel, assignedLabel));
		});
	}

	[Test]
	public void AssignString()
	{
		string? testString = null;
		const string text = "Hello World";

		var createdString = text.Invoke(_ => testString = text).Assign(out string assignedString);

		Assert.Multiple(() =>
		{
			Assert.That(testString, Is.Not.Null);
			Assert.That(testString, Is.EqualTo(text));
			Assert.That(assignedString, Is.EqualTo(text));
			Assert.That(createdString, Is.EqualTo(text));
			Assert.That(ReferenceEquals(createdString, assignedString));
		});
	}

	[Test]
	public void Assign_OutVar_InfersTheTypeOfTheObject()
	{
		// Arrange
		var customLabel = new CustomLabel();

		// Act
		var returnedLabel = customLabel.Assign(out var label).Assign(out Label baseLabel);
		CustomLabel sameTypeLabel = label;
		var text = "Hello World".Assign(out var assignedText);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(returnedLabel, Is.SameAs(customLabel));
			Assert.That(sameTypeLabel, Is.SameAs(customLabel));
			Assert.That(baseLabel, Is.SameAs(customLabel));
			Assert.That(assignedText, Is.SameAs(text));
		}
	}

	[Test]
	public void Invoke()
	{
		const string text = nameof(Invoke);

		var createdLabel = new Label().Invoke(l => l.Text = text);
		Assert.That(createdLabel.Text, Is.EqualTo(text));
	}

	[Test]
	public void InvokeCustomEntry()
	{
		const string text = nameof(Invoke);

		var createdLabel = new CustomEntry().Invoke(l => l.Text = text);
		Assert.That(createdLabel.Text, Is.EqualTo(text));
	}

	[Test]
	public void InvokeNullThrowsArgumentNullException()
	{
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
		Assert.Throws<ArgumentNullException>(() => new Label().Invoke(null));
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.
	}

	class CustomLabel : Label
	{

	}

	class CustomEntry : Entry
	{

	}
}