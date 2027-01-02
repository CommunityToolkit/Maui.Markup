using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Bindings in the lambdas of Markup's template methods, on a page that has a BindingContext of its own.</summary>
[TestFixture]
public class TypedBindingContextTypeTemplateTests
{
	const string items = "CollectionView's ItemsSource";

	[TestCase("new CollectionView().ItemsSource({|#1:person.Stories|}).ItemTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "StoryModel", "an item of the " + items)]
	[TestCase("new CollectionView().ItemTemplate(() => new Grid { new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name) }).Bind(ItemsView.ItemsSourceProperty, {|#1:static (PersonViewModel vm) => vm.Stories|})", "PersonViewModel", "StoryModel", "an item of the " + items)]
	[TestCase("new CollectionView { ItemsSource = {|#1:person.Stories|}, ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)) }.HeaderTemplate(() => new Label()).IsGrouped(false)", "PersonViewModel", "StoryModel", "an item of the " + items)]
	[TestCase("new CollectionView().ItemsSource({|#1:person.Groups|}).IsGrouped(true).ItemTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:StoryGroup|} group) => group.Title))", "StoryGroup", "StoryModel", "an item of the " + items)]
	[TestCase("new CollectionView { IsGrouped = true }.ItemsSource({|#1:person.Groups|}).GroupHeaderTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:StoryModel|} story) => story.Title))", "StoryModel", "StoryGroup", "a group of the " + items)]
	[TestCase("new CollectionView().ItemsSource({|#1:person.Groups|}).IsGrouped(true).GroupFooterTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "StoryGroup", "a group of the " + items)]
	[TestCase("new CollectionView().ItemsSource(person.Stories).Header({|#1:person.Header|}).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "HeaderInfo", "the CollectionView's Header")]
	[TestCase("new CollectionView { Footer = {|#1:\"The end\"|}, FooterTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)) }", "PersonViewModel", "string", "the CollectionView's Footer")]
	[TestCase("new CollectionView().EmptyView({|#1:\"No stories\"|}).EmptyViewTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "string", "the CollectionView's EmptyView")]
	[TestCase("new CollectionView().Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories).Header({|#1:person.Header|}).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "HeaderInfo", "the CollectionView's Header")]
	[TestCase("new CollectionView().Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories).Footer({|#1:\"The end\"|}).FooterTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "string", "the CollectionView's Footer")]
	[TestCase("new CollectionView().Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories).EmptyView({|#1:\"No stories\"|}).EmptyViewTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "string", "the CollectionView's EmptyView")]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<object>().{|#1:Case<StoryModel>|}(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Title)))", "CommentModel", "StoryModel", "an item that Case<StoryModel> matches")]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<StoryModel>().{|#1:When|}(static story => story.Title is \"A\", () => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)))", "PersonViewModel", "StoryModel", "an item that When matches")]
	[TestCase("new CollectionView().{|#1:ItemTemplateSelector|}((StoryModel story) => new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)))", "PersonViewModel", "StoryModel", "an item that ItemTemplateSelector matches")]
	[TestCase("new CollectionView().{|#1:ItemTemplateSelector|}((StoryModel story) => { if (isGrouped) { return new(() => new Label()); } return story.Title is \"A\" ? new DataTemplate(() => new Label()) : new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)); })", "PersonViewModel", "StoryModel", "an item that ItemTemplateSelector matches")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).{|#1:ItemTemplateSelector|}((StoryModel story) => story.Title switch { \"a\" => new DataTemplate(() => new Label()), _ => (new(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))) })", "PersonViewModel", "StoryModel", "an item that ItemTemplateSelector matches")]
	[TestCase("new CollectionView().{|#1:ItemTemplateSelector|}((StoryModel story) => new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)).Set(VisualElement.HeightRequestProperty, 40d))", "PersonViewModel", "StoryModel", "an item that ItemTemplateSelector matches")]
	[TestCase("new VerticalStackLayout().ItemsSource({|#1:person.Stories|}).ItemTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))", "PersonViewModel", "StoryModel", "an item of the VerticalStackLayout's ItemsSource")]
	[TestCase("new CollectionView().ItemsSource({|#1:person.Stories|}).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)).Set(VisualElement.HeightRequestProperty, 40d))", "PersonViewModel", "StoryModel", "an item of the " + items)]
	[TestCase("new CollectionView().ItemsSource({|#1:person.Stories|}).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name)).Set(VisualElement.HeightRequestProperty, 40d).Bind(SemanticProperties.DescriptionProperty, BindingBase.Create(static (StoryModel story) => story.Title)))", "PersonViewModel", "StoryModel", "an item of the " + items)]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<object>().{|#1:Case<StoryModel>|}(new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Title)).Set(VisualElement.HeightRequestProperty, 40d)))", "CommentModel", "StoryModel", "an item that Case<StoryModel> matches")]
	public async Task Bind_InTemplateWithOtherContext_ReportsError(string view, string getterType, string contextType, string origin)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(view), CreateExpectedDiagnostic(getterType, contextType, origin));
	}

	[Test]
	public async Task Bind_InItemTemplateOfAnExpressionBodiedConstructor_ReportsError()
	{
		// Arrange
		var source = CreateSource(
			"""
			class PeoplePage : ContentPage
			{
				public PeoplePage() => Content = new CollectionView()
					.ItemTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name))
					.Bind(ItemsView.ItemsSourceProperty, {|#1:static (PersonViewModel vm) => vm.Stories|});
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(source, CreateExpectedDiagnostic("PersonViewModel", "StoryModel", "an item of the " + items));
	}

	[Test]
	public async Task Bind_InHeaderOfAnExpressionBodiedPage_ReportsError()
	{
		// Arrange
		var source = CreateSource(
			"""
			class PeoplePage : ContentPage
			{
				public PeoplePage(PersonViewModel person) => Content = new CollectionView()
					.Header({|#1:person.Header|})
					.HeaderTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:PersonViewModel|} vm) => vm.Name));
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(source, CreateExpectedDiagnostic("PersonViewModel", "HeaderInfo", "the CollectionView's Header"));
	}

	[TestCase("new ContentView().ControlTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:StoryModel|} story) => story.Title))")]
	[TestCase("new ContentView { ControlTemplate = new ControlTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:StoryModel|} story) => story.Title)) }")]
	[TestCase("new VerticalStackLayout().ItemsSource(person.Stories).EmptyViewTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:StoryModel|} story) => story.Title))")]
	public async Task Bind_InTemplateThatInheritsThePagesContext_ReportsError(string view)
	{
		// Arrange
		var source = CreatePage(view).Replace("BindingContext = person;", "BindingContext = {|#1:person|};", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAnalyzerAsync(source, CreateExpectedDiagnostic("StoryModel", "PersonViewModel", "set in the PeoplePage constructor"));
	}

	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplateSelector((StoryModel item) => new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)))")]
	[TestCase("new CollectionView().ItemsSource(person.Groups).IsGrouped(true).ItemTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)).GroupHeaderTemplate(() => new Label().Bind(Label.TextProperty, static (StoryGroup group) => group.Title)).GroupFooterTemplate(() => new Label().Bind(Label.TextProperty, static (StoryGroup group) => group.Count))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).Header(person.Header).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (HeaderInfo header) => header.Text))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).Header(person).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new CollectionView().EmptyView(\"No stories\").EmptyViewTemplate(() => new Label().Bind(Label.TextProperty, static (string text) => text))")]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<object>().Case<StoryModel>(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)).When(static item => item is CommentModel, () => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Title)).Default(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)))")]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<ViewModelBase>().When(static item => item is DerivedViewModel, () => new Label().Bind(Label.TextProperty, static (DerivedViewModel item) => item.Name)))")]
	[TestCase("new ContentView().ControlTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new ContentView().ControlTemplate(() => new ContentPresenter()).Content(new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new VerticalStackLayout().ItemsSource(person.Stories).ItemTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)).EmptyViewTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new CollectionView().Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories).Header(person.Header).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (HeaderInfo header) => header.Text))")]
	[TestCase("new CollectionView().Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories).Footer(\"The end\").FooterTemplate(() => new Label().Bind(Label.TextProperty, static (string text) => text))")]
	[TestCase("new CollectionView().Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories).EmptyView(\"No stories\").EmptyViewTemplate(() => new Label().Bind(Label.TextProperty, static (string text) => text))")]
	public async Task Bind_InTemplateWithItsContext_ReportsNothing(string view)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(view));
	}

	// Each of these can give the template a context that the code here doesn't show
	[TestCase("new CollectionView().ItemsSource(person.Groups).IsGrouped(isGrouped).ItemTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new CollectionView().ItemsSource(person.Groups).ItemTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new CollectionView().ItemsSource(person.Groups).GroupHeaderTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new CollectionView().ItemTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)).ItemTemplate(new FuncDataTemplateSelector<StoryModel>(story => new DataTemplate(() => new Label()))).ItemsSource(person.Stories)")]
	[TestCase("new CollectionView().ItemTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)).ItemTemplateSelector((StoryModel story) => new DataTemplate(() => new Label())).ItemsSource(person.Stories)")]
	[TestCase("new CollectionView().ItemTemplateSelector((object item) => new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)))")]
	[TestCase("new CollectionView().ItemTemplateSelector((ViewModelBase item) => new DataTemplate(() => new Label().Bind(Label.TextProperty, static (DerivedViewModel derived) => derived.Name)))")]
	[TestCase("new CollectionView().ItemTemplateSelector((StoryModel story) => { var template = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)); return template; })")]
	[TestCase("new CollectionView().HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))")]
	[TestCase("new CollectionView().Header(new Label()).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))")]
	[TestCase("new CollectionView().Header(person).Header(person.Header).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))")]
	[TestCase("new CollectionView().Header(person.Header).Bind(StructuredItemsView.HeaderProperty, static (PersonViewModel vm) => vm.Selected).HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))")]
	[TestCase("new CollectionView().ItemTemplate(new TemplateSelector<StoryModel>().Default(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)))")]
	[TestCase("new IndicatorView().IndicatorTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))")]
	[TestCase("new ContentView().BindingContextOf(person.Selected).ControlTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate<StoryRow>())")]
	[TestCase("new CollectionView().Header(\"Stories\").HeaderTemplate(() => new Label().Bind(Label.TextProperty, static (HeaderInfo header) => header.Text))")]
	[TestCase("new VerticalStackLayout().ItemTemplateSelector((StoryModel story) => new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)))")]
	public async Task Bind_InTemplateWithUnknownContext_ReportsNothing(string view)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(view));
	}

	// The usual ways to show the control's own properties in its ControlTemplate
	[TestCase("new ContentView().ControlTemplate(() => new Label().Bind(Label.TextProperty, BindingBase.Create(static (ContentView card) => card.AutomationId, source: RelativeBindingSource.TemplatedParent)))")]
	[TestCase("new ContentView().ControlTemplate(() => new Border().Bind(BindableObject.BindingContextProperty, new Binding(\".\", source: RelativeBindingSource.TemplatedParent)).Content(new Label().Bind(Label.TextProperty, static (ContentView card) => card.AutomationId)))")]
	public async Task Bind_ToTheTemplatedParent_ReportsNothing(string view)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(view));
	}

	// Set and Bind on a template act on the rows, whose BindingContext is the item, not the page's view model
	[TestCase("new CollectionView().ItemTemplate(new DataTemplate<PersonRow>().Set(VisualElement.HeightRequestProperty, 40d).Bind(PersonRow.NameProperty, BindingBase.Create(static (StoryModel story) => story.Title)))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate<PersonRow>().Bind(PersonRow.NameProperty, BindingBase.Create(static (StoryModel story) => story.Title)))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(sharedTemplate.Set(VisualElement.HeightRequestProperty, 40d).Bind(PersonRow.NameProperty, BindingBase.Create(static (StoryModel story) => story.Title)))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate(typeof(PersonRow)).Set(VisualElement.HeightRequestProperty, 40d).Bind(PersonRow.NameProperty, BindingBase.Create(static (StoryModel story) => story.Title)))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)).Set(VisualElement.HeightRequestProperty, 40d))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new TemplateSelector<StoryModel>().Default(new DataTemplate<PersonRow>().Bind(PersonRow.NameProperty, BindingBase.Create(static (StoryModel story) => story.Title))))")]
	[TestCase("new VerticalStackLayout().ItemsSource(person.Stories).ItemTemplate(new DataTemplate<PersonRow>().Set(VisualElement.HeightRequestProperty, 40d).Bind(PersonRow.NameProperty, BindingBase.Create(static (StoryModel story) => story.Title)))")]
	[TestCase("new VerticalStackLayout().ItemsSource(person.Stories).EmptyViewTemplate(new DataTemplate<PersonRow>().Bind(PersonRow.NameProperty, BindingBase.Create(static (PersonViewModel vm) => vm.Name)))")]
	public async Task Bind_OnADataTemplate_ReportsNothing(string view)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(view));
	}

	// A layout's empty view keeps a BindingContext that its template sets, and an app's own method can return another template
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)).Set(BindableObject.BindingContextProperty, person))")]
	[TestCase("new CollectionView().ItemTemplateSelector((StoryModel story) => new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)).Set(BindableObject.BindingContextProperty, person))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)).Bind(BindableObject.BindingContextProperty, BindingBase.Create(static (StoryModel story) => story, source: new StoryModel())))")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)).Replaced())")]
	[TestCase("new CollectionView().ItemsSource(person.Stories).ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)).Set(VisualElement.HeightRequestProperty, 40d).Replaced())")]
	public async Task Bind_InTemplateThatCanHaveAnotherContext_ReportsNothing(string view)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreatePage(view));
	}

	// Of .NET MAUI's templated controls, only ContentView gives its BindingContext to what its ControlTemplate creates
	[TestCase("new RadioButton { BindingContext = person }")]
	[TestCase("new ContentPage { BindingContext = person }")]
	public async Task Bind_InControlTemplateWithoutContext_ReportsNothing(string control)
	{
		// Arrange
		var source = CreateSource($$"""class Controls { public static object Create(PersonViewModel person) => {{control}}.ControlTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)); }""");

		// Act & Assert
		await VerifyAnalyzerAsync(source);
	}

	static string CreatePage(string view) => CreateSource(
		$$"""
		class PeoplePage : ContentPage
		{
			readonly DataTemplate sharedTemplate = new DataTemplate<PersonRow>();

			public PeoplePage(PersonViewModel person, bool isGrouped)
			{
				BindingContext = person;
				Content = {{view}};
			}
		}

		class PersonRow : ContentView
		{
			public static readonly BindableProperty NameProperty = BindableProperty.Create("Name", typeof(string), typeof(PersonRow));
		}

		class StoryRow : ContentView
		{
			public StoryRow() => Content = new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title);
		}

		static class AppExtensions
		{
			public static DataTemplate Replaced(this DataTemplate template) => new(() => new Label());

			public static TView BindingContextOf<TView>(this TView view, object? bindingContext) where TView : View
			{
				view.BindingContext = bindingContext;
				return view;
			}

			public static VerticalStackLayout ItemTemplateSelector<TItem>(this VerticalStackLayout view, Func<TItem, DataTemplate> select) => view;

			public static CollectionView Header(this CollectionView view, string title)
			{
				view.Header = new HeaderInfo { Text = title };
				return view;
			}
		}
		""");
}