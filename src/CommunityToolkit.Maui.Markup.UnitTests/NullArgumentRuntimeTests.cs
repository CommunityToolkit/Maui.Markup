using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Why MCTM018 reports null for some parameters and not for others
class NullArgumentRuntimeTests : BaseMarkupTestFixture
{
	[Test]
	public void BindableLayout_NullAfterAValue_ClearsIt()
	{
		// Arrange
		var template = new DataTemplate(static () => new Label());
		var layout = new VerticalStackLayout()
			.EmptyView("Nothing here")
			.EmptyViewTemplate(template)
			.ItemTemplate(template)
			.ItemTemplateSelector(new RowTemplateSelector())
			.ItemsSource(new[] { "Ada" });

		// Act
		layout
			.EmptyView(null)
			.EmptyViewTemplate((DataTemplate?)null)
			.ItemTemplate((DataTemplate?)null)
			.ItemTemplateSelector(null)
			.ItemsSource(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(BindableLayout.GetEmptyView(layout), Is.Null);
			Assert.That(BindableLayout.GetEmptyViewTemplate(layout), Is.Null);
			Assert.That(BindableLayout.GetItemTemplate(layout), Is.Null);
			Assert.That(BindableLayout.GetItemTemplateSelector(layout), Is.Null);
			Assert.That(BindableLayout.GetItemsSource(layout), Is.Null);
			// .NET MAUI shows an empty label where nothing else is left
			Assert.That(layout.Children.Cast<Label>().Select(static label => label.Text), Is.All.Null.Or.Empty);
		}
	}

	[Test]
	public void Style_NullAfterAStyle_ClearsIt()
	{
		// Arrange
		var mauiStyled = new Label().Style(new Style(typeof(Label)) { Setters = { new Setter { Property = Label.TextProperty, Value = "styled" } } });
		var markupStyled = new Label().Style(new Style<Label>(Label.TextProperty, "styled"));

		// Act
		mauiStyled.Style((Style?)null);
		markupStyled.Style((Style<Label>?)null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((mauiStyled.Style, mauiStyled.Text), Is.EqualTo(((Style?)null, (string?)null)));
			Assert.That((markupStyled.Style, markupStyled.Text), Is.EqualTo(((Style?)null, (string?)null)));
		}
	}

	[Test]
	public void AutomationId_NullOnANewElement_LeavesItUnset()
	{
		// Arrange
		var label = new Label();

		// Act
		label.AutomationId(null).AutomationId("Title");

		// Assert
		Assert.That(label.AutomationId, Is.EqualTo("Title"));
	}

	[TestCase(AppTheme.Light)]
	[TestCase(AppTheme.Dark)]
	public void AppThemeColorBinding_NullForOneTheme_SetsNoColorInThatTheme(AppTheme appTheme)
	{
		// Act & Assert
		ApplicationTestHelpers.PerformAppThemeBasedTest(
			appTheme,
#pragma warning disable MCTM101 // AppThemeColorBinding is obsolete, and has to work until .NET 12
			static () => new Label().AppThemeColorBinding(Label.TextColorProperty, null, Colors.White),
#pragma warning restore MCTM101
			label => Assert.That(label.TextColor, Is.EqualTo(appTheme is AppTheme.Dark ? Colors.White : null)));
	}

	[TestCase(AppTheme.Light)]
	[TestCase(AppTheme.Dark)]
	public void AddAppThemeBinding_NullForOneTheme_SetsNoColorInThatTheme(AppTheme appTheme)
	{
		// Act & Assert
		ApplicationTestHelpers.PerformAppThemeBasedTest(
			appTheme,
			static () => new Label().Style(new Style<Label>().AddAppThemeBinding(Label.TextColorProperty, null, Colors.White)),
			label => Assert.That(label.TextColor, Is.EqualTo(appTheme is AppTheme.Dark ? Colors.White : null)));
	}

	[Test]
	public void StyleOfT_NullValue_OverridesTheBaseStyle()
	{
		// Arrange
		var redText = new Style<Label>(Label.TextColorProperty, Colors.Red);

		// Act
		var label = new Label().Style(new Style<Label>(Label.TextColorProperty, null).BasedOn(redText));
		var otherLabel = new Label().Style(new Style<Label>().Add(Label.TextColorProperty, null).BasedOn(redText));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.TextColor, Is.Null);
			Assert.That(otherLabel.TextColor, Is.Null);
		}
	}

	[Test]
	public void StyleOfT_NullForAPropertyThatCannotBeNull_KeepsTheBaseStylesValue()
	{
		// Arrange
		var bigText = new Style<Label>(Label.FontSizeProperty, 40.0);

		// Act
		var label = new Label().Style(new Style<Label>(Label.FontSizeProperty, null).BasedOn(bigText));

		// Assert
		Assert.That(label.FontSize, Is.EqualTo(40));
	}

	[Test]
	public void BasedOn_Null_RemovesTheBaseStyle()
	{
		// Arrange
		Style<Label>? noStyle = null;
		var redText = new Style<Label>(Label.TextColorProperty, Colors.Red);
		var style = new Style<Label>().BasedOn(redText);
		var otherStyle = new Style<Label>().BasedOn(redText);

		// Act
		style.BasedOn(null);
		otherStyle.BasedOn(noStyle);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(style.MauiStyle.BasedOn, Is.Null);
			Assert.That(otherStyle.MauiStyle.BasedOn, Is.Null);
		}
	}

	[Test]
	public void Bind_NullConverterWithStringFormat_FormatsTheValues()
	{
		// Arrange
		var label = new Label();

		// Act
		label.Bind(Label.TextProperty, [new Binding(".", source: "Ada"), new Binding(".", source: "Lima")], converter: null, stringFormat: "{0} from {1}");

		// Assert
		Assert.That(label.Text, Is.EqualTo("Ada from Lima"));
	}

	[Test]
	public void FuncMultiConverter_NullForWhatItDoesNotUse_Converts()
	{
		// Arrange
		var converter = new FuncMultiConverter<string, object>(static values => string.Join(' ', values), static name => name?.Split(' ') ?? []);

		// Act
		var name = converter.Convert(["Ada", "Lovelace"], null, null, null);
		var parts = converter.ConvertBack("Ada Lovelace", null, null, null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(name, Is.EqualTo("Ada Lovelace"));
			Assert.That(parts, Is.EqualTo(new[] { "Ada", "Lovelace" }));
		}
	}

	[Test]
	[SetCulture("en-US")]
	[SetUICulture("tr-TR")]
	public void FuncMultiConverter_NullCulture_UsesTheUICultureLikeMultiBinding()
	{
		// Arrange
		var converter = new FuncMultiConverter<string, object>(
			static (values, _, culture) => ((double)values[0]).ToString("N1", culture.NumberFormat),
			static (text, _, culture) => [double.Parse(text ?? "0", culture.NumberFormat)]);

		var label = new Label();
		label.SetBinding(Label.TextProperty, new MultiBinding { Bindings = { new Binding(".", source: 3.5) }, Converter = converter });

		// Act
		var text = converter.Convert([3.5], null, null, null);
		var values = converter.ConvertBack("3,5", null, null, null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(text, Is.EqualTo("3,5"));
			Assert.That(text, Is.EqualTo(label.Text));
			Assert.That(values, Is.EqualTo(new object[] { 3.5 }));
		}
	}

	[Test]
	public void ItemTemplate_NullOnATabbedPage_Throws()
	{
		// Act & Assert
		Assert.That(static () => new TabbedPage().ItemTemplate((DataTemplate)null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("template"));
	}

	// Why ItemTemplate takes no null: on a device the app crashes with these pages, https://github.com/dotnet/maui/issues/42438
	[Test]
	public void ItemsSource_OnATabbedPageWithoutATemplate_CreatesPlainPages()
	{
		// Act
		var tabbedPage = new TabbedPage { ItemTemplate = null }.ItemsSource(new[] { "Inbox" });

		// Assert
		// .NET MAUI's fix dotnet/maui#42649 creates a ContentPage instead, so a version with it fails this exact type
		Assert.That(tabbedPage.Children.Single(), Is.TypeOf<Page>());
	}

	[TestCase(true)]
	[TestCase(false)]
	public void Invoke_CallOnlyWithAValue_SetsItOnlyThen(bool isWide)
	{
		// Arrange
		var template = new DataTemplate(static () => new ContentPage());

		// Act
		var tabbedPage = new TabbedPage().Invoke(multiPage => { if (isWide) { multiPage.ItemTemplate(template); } });

		// Assert
		Assert.That(tabbedPage.ItemTemplate, isWide ? Is.SameAs(template) : Is.Null);
	}

	[TestCase(true)]
	[TestCase(false)]
	public void List_ChosenByACondition_AddsOneItemOrNone(bool isNew)
	{
		// Arrange
		var behavior = new EmptyBehavior();
		var effect = new RoundEffect();
		var span = new Span();
		var view = new Label();
		var page = new ContentPage();
		var styleBehavior = new EmptyBehavior();

		// Act
		var label = new Label()
			.Behaviors(isNew ? [behavior] : [])
			.Effects(isNew ? [effect] : [])
			.FormattedText(isNew ? [span] : []);
		var style = new Style<Label>().Add(isNew ? [styleBehavior] : []);
		var layout = new VerticalStackLayout().Children(isNew ? [view] : []);
		var tabbedPage = new TabbedPage().Children(isNew ? [page] : []);

		// Assert
		var count = isNew ? 1 : 0;
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.Behaviors, Has.Count.EqualTo(count));
			Assert.That(label.Effects, Has.Count.EqualTo(count));
			Assert.That(label.FormattedText.Spans, Has.Count.EqualTo(count));
			Assert.That(style.MauiStyle.Behaviors, Has.Count.EqualTo(count));
			Assert.That(layout.Children, Has.Count.EqualTo(count));
			Assert.That(tabbedPage.Children, Has.Count.EqualTo(count));
		}
	}

	// Why MCTM018 follows these conversions: a parameter that takes the result never gets the null
	[Test]
	public void ShellConversion_Null_Throws()
	{
		// Arrange
		Action[] conversions =
		[
			static () => _ = (ShellItem)(ShellContent)null!,
			static () => _ = (ShellItem)(ShellSection)null!,
			static () => _ = (ShellItem)(ContentPage)null!,
			static () => _ = (ShellItem)(MenuItem)null!,
			static () => _ = (ShellSection)(ShellContent)null!,
			static () => _ = (ShellSection)(ContentPage)null!,
			static () => _ = (ShellContent)(ContentPage)null!
		];

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			foreach (var convert in conversions)
			{
				Assert.That(() => convert(), Throws.TypeOf<NullReferenceException>());
			}
		}
	}

	sealed class EmptyBehavior : Behavior<Label>;

	sealed class RoundEffect : RoutingEffect;

	sealed class RowTemplateSelector : DataTemplateSelector
	{
		protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => new(static () => new Label());
	}
}