using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class TitleBarExtensionsTests : BaseMarkupTestFixture<TitleBar>
{
	[Test]
	public void IconAndForegroundColor_Values_SetThem()
	{
		// Act
		Bindable.Icon("app.png").ForegroundColor(Colors.Red);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((Bindable.Icon as FileImageSource)?.File, Is.EqualTo("app.png"));
			Assert.That(Bindable.ForegroundColor, Is.EqualTo(Colors.Red));
		}
	}

	[Test]
	public void Icon_NullAfterAValue_ClearsTheIcon()
	{
		// Arrange
		Bindable.Icon("app.png");
		Assume.That(Bindable.Icon, Is.Not.Null);

		// Act
		Bindable.Icon(null);

		// Assert
		Assert.That(Bindable.Icon, Is.Null);
	}

	[Test]
	public void Title_NullAfterAValue_ClearsTheTitle()
	{
		// Arrange
		Bindable.Title("Notes");
		Assume.That(Bindable.Title, Is.EqualTo("Notes"));

		// Act
		Bindable.Title(null);

		// Assert
		Assert.That(Bindable.Title, Is.Null);
	}

	[Test]
	public void Subtitle_NullAfterAValue_ClearsTheSubtitle()
	{
		// Arrange
		Bindable.Subtitle("Drafts");
		Assume.That(Bindable.Subtitle, Is.EqualTo("Drafts"));

		// Act
		Bindable.Subtitle(null);

		// Assert
		Assert.That(Bindable.Subtitle, Is.Null);
	}

	[Test]
	public void ForegroundColor_NullAfterAValue_ClearsTheColor()
	{
		// Arrange
		Bindable.ForegroundColor(Colors.Red);
		Assume.That(Bindable.ForegroundColor, Is.EqualTo(Colors.Red));

		// Act
		Bindable.ForegroundColor(null);

		// Assert
		Assert.That(Bindable.ForegroundColor, Is.Null);
	}

	[Test]
	public void TitleAndSubtitle_TurkishCulture_KeepEveryI()
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");

		// Act
		Bindable.Title("iIıİ").Subtitle("TITLE title ıİ");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Title, Is.EqualTo("iIıİ"));
			Assert.That(Bindable.Subtitle, Is.EqualTo("TITLE title ıİ"));
		}
	}

	[Test]
	public void PassthroughElements_Elements_AppendsThemAfterTheDefaultElements()
	{
		// Arrange
		var first = new Label();
		var second = new Button();
		var third = new Entry();
		var defaultElements = Bindable.PassthroughElements.ToList();
		Assume.That(defaultElements, Has.Count.EqualTo(3));

		// Act
		Bindable.PassthroughElements(first, second).PassthroughElements(third);

		// Assert
		Assert.That(Bindable.PassthroughElements, Is.EqualTo(defaultElements.Concat([first, second, third])));
	}

	[Test]
	public void SupportDerivedFromTitleBar()
	{
		// Arrange
		var titleBar = new DerivedTitleBar();

		// Act
		DerivedTitleBar actual = titleBar.Icon("app.png").Title("Notes").Subtitle("Drafts").ForegroundColor(Colors.Red).PassthroughElements(new Label());

		// Assert
		Assert.That(actual, Is.SameAs(titleBar));
	}

	sealed class DerivedTitleBar : TitleBar;
}