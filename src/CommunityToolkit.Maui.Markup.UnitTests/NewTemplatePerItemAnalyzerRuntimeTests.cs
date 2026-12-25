using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>Runs the selector that MCTM016 reports, and what its code fix writes, in .NET MAUI's <see cref="DataTemplateSelector.SelectTemplate"/>, which every list calls for each row.</summary>
[TestFixture]
class NewTemplatePerItemAnalyzerRuntimeTests : BaseMarkupTestFixture
{
	[Test]
	public void SelectorLambdaThatCreatesItsTemplate_ReturnsAnotherTemplateForTheSameItem()
	{
		// Arrange
		var person = new Person(true);
#pragma warning disable MCTM016 // The mistake that this test shows
		var collectionView = new CollectionView().ItemTemplateSelector((Person item) => item.IsOnline
			? new DataTemplate(() => new Label())
			: new DataTemplate(() => new BoxView()));
#pragma warning restore MCTM016
		var selector = (DataTemplateSelector)collectionView.ItemTemplate;

		// Act
		var first = selector.SelectTemplate(person, collectionView);
		var second = selector.SelectTemplate(person, collectionView);

		// Assert
		Assert.That(second, Is.Not.SameAs(first));
	}

	[TestCase(true, typeof(Label))]
	[TestCase(false, typeof(BoxView))]
	public void FixedCode_ReturnsTheSameTemplateForTheSameItem(bool isOnline, Type rowType)
	{
		// Arrange
		var person = new Person(isOnline);
		var collectionView = new CollectionView().ItemTemplate(new TemplateSelector<Person>()
			.When(item => item.IsOnline, () => new Label())
			.Default(() => new BoxView()));
		var selector = (DataTemplateSelector)collectionView.ItemTemplate;

		// Act
		var first = selector.SelectTemplate(person, collectionView);
		var second = selector.SelectTemplate(person, collectionView);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(second, Is.SameAs(first));
			Assert.That(first.CreateContent(), Is.TypeOf(rowType));
		}
	}

	sealed record Person(bool IsOnline);
}
