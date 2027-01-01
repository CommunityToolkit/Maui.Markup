using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// The template and the page that uses it are in different files, like the Sample's StoryDataTemplate and NewsPage.
[TestFixture]
public class TypedBindingContextTypeTemplateSubclassTests
{
	const string commentTemplate =
		"""
		class StoryDataTemplate() : DataTemplate(CreateLabel)
		{
			static Label CreateLabel() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Title);
		}
		""";

	const string newsPage =
		"""
		class NewsPage : ContentPage
		{
			public NewsPage()
			{
				Content = new CollectionView()
					.ItemTemplate({|#2:new StoryDataTemplate()|})
					.Bind(ItemsView.ItemsSourceProperty, {|#1:static (PersonViewModel vm) => vm.Stories|});
			}
		}
		""";

	const string newsPageOrigin = "an item of the ItemsSource of the CollectionView that uses StoryDataTemplate in NewsPage";

	static DiagnosticDescriptor TemplateBindingRule => new TypedBindingContextTypeAnalyzer().SupportedDiagnostics[1];
	static DiagnosticDescriptor TemplateUseRule => new TypedBindingContextTypeAnalyzer().SupportedDiagnostics[2];

	[Test]
	public void SupportedDiagnostics_OnlyTemplateSubclassRules_AreMCTM002AndTaggedCompilationEnd()
	{
		// Arrange
		var analyzer = new TypedBindingContextTypeAnalyzer();

		// Act
		var descriptors = analyzer.SupportedDiagnostics;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(descriptors.Select(static descriptor => descriptor.Id), Is.EqualTo(["MCTM001", "MCTM002", "MCTM002"]));
			Assert.That(descriptors.Select(static descriptor => descriptor.CustomTags.Contains(WellKnownDiagnosticTags.CompilationEnd)), Is.EqualTo([false, true, true]));
			Assert.That(descriptors.Select(static descriptor => descriptor.DefaultSeverity), Is.All.EqualTo(DiagnosticSeverity.Error));
			Assert.That(descriptors.Select(static descriptor => descriptor.Category), Is.All.EqualTo("Usage"));
			Assert.That(descriptors.Select(static descriptor => descriptor.IsEnabledByDefault), Is.All.True);
			Assert.That(descriptors.Skip(1).Select(static descriptor => descriptor.Title.ToString(CultureInfo.InvariantCulture)), Is.All.StartsWith("DataTemplate subclass"));
			Assert.That(descriptors.Skip(1).Select(static descriptor => descriptor.Description.ToString(CultureInfo.InvariantCulture)), Is.All.StartsWith("A DataTemplate subclass"));
		}
	}

	[TestCase(TypedBindingContextTypeAnalyzer.DiagnosticId, DiagnosticSeverity.Warning, DiagnosticSeverity.Error, TestName = "Bind_EditorConfigLowersMCTM001_KeepsMCTM002AnError")]
	[TestCase(TypedBindingContextTypeAnalyzer.TemplateSubclassDiagnosticId, DiagnosticSeverity.Error, DiagnosticSeverity.Warning, TestName = "Bind_EditorConfigLowersMCTM002_KeepsMCTM001AnError")]
	public async Task Bind_EditorConfigLowersOneId_ChangesTheSeverityOfThatIdOnly(string loweredDiagnosticId, DiagnosticSeverity mctm001Severity, DiagnosticSeverity mctm002Severity)
	{
		// Arrange
		const string templates =
			"""
			class CommentTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#2:CommentModel|} item) => item.Title));

			class StoryTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#7:StoryModel|} item) => item.Title));
			""";

		const string pages =
			"""
			class Pages(PersonViewModel person, List<StoryModel> stories, List<CommentModel> comments)
			{
				Label Header { get; } = new Label { BindingContext = {|#1:person|} }.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				View Stories { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#4:new CommentTemplate()|}, ItemsSource = {|#3:stories|} } };
				View StoryRows { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new StoryTemplate(), ItemsSource = stories } };
				View CommentRows { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#5:new StoryTemplate()|}, ItemsSource = {|#6:comments|} } };
			}
			""";

		var editorConfig =
			$"""
			root = true

			[*.cs]
			dotnet_diagnostic.{loweredDiagnosticId}.severity = warning
			""";

		DiagnosticResult[] expected =
		[
			CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label").WithSeverity(mctm001Severity),
			new DiagnosticResult(TemplateBindingRule).WithLocation(2).WithLocation(3).WithLocation(4)
				.WithArguments("Bind getter", "CommentModel", "StoryModel", "an item of the ItemsSource of the CollectionView that uses CommentTemplate in Pages", "source", AdviseAncestorBindingContext("CommentModel"))
				.WithSeverity(mctm002Severity),
			new DiagnosticResult(TemplateUseRule).WithLocation(5).WithLocation(6).WithLocation(7)
				.WithArguments("StoryTemplate", "Bind getter", "StoryModel", "CollectionView", "CommentModel")
				.WithSeverity(mctm002Severity)
		];

		// Act & Assert
		await VerifyAnalyzerWithEditorConfigAsync(CreateSource(templates), CreateOtherSource(pages), editorConfig, expected);
	}

	[Test]
	public async Task Bind_PrimaryConstructorPassesViewFactory_ReportsBindingThatCannotTakeTheItems()
	{
		// Arrange
		const string template =
			"""
			class StoryDataTemplate() : DataTemplate(CreateGrid)
			{
				static Grid CreateGrid() => new()
				{
					RowSpacing = 1,
					Children =
					{
						new Label { MaxLines = 1 }.Row(0).Font(size: 16)
							.Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Title, mode: BindingMode.OneTime),
						new Label().Row(1).Bind(Label.TextProperty, static (StoryModel story) => story.Title, mode: BindingMode.OneTime)
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(newsPage), CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", newsPageOrigin));
	}

	[TestCase("class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Text));")]
	[TestCase("class StoryDataTemplate : DataTemplate { public StoryDataTemplate() : base(() => new ContentView { Content = new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Text) }) { } }")]
	[TestCase("class StoryDataTemplate : DataTemplate { public StoryDataTemplate() : base(CreateView) { } static View CreateView() { const int spacing = 8; return new VerticalStackLayout { Spacing = spacing, Children = { new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Text) } }; } }")]
	[TestCase("class StoryDataTemplate() : DataTemplate(() => CreateCell()) { static ViewCell CreateCell() => new() { View = new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Text) }; }")]
	public async Task Bind_EachWayAConstructorCreatesItsView_ReportsBindingThatCannotTakeTheItems(string template)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(newsPage), CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", newsPageOrigin));
	}

	// Set and Bind keep the items, so this page is right and the one that lists comments is wrong
	[TestCase("new StoryDataTemplate()")]
	[TestCase("new StoryDataTemplate().Set(VisualElement.HeightRequestProperty, 40d)")]
	[TestCase("new StoryDataTemplate().Set(VisualElement.HeightRequestProperty, 40d).Bind(SemanticProperties.DescriptionProperty, BindingBase.Create(static (StoryModel story) => story.Title))")]
	public async Task Bind_TemplateSubclassPlacedRightWithSetAndBindAndWrongElsewhere_ReportsTheWrongPlacement(string rightTemplate)
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#2:StoryModel|} story) => story.Title));";

		var pages = $$"""
			class StoriesPage : ContentPage
			{
				public StoriesPage(List<StoryModel> stories)
				{
					Content = new CollectionView().ItemsSource(stories).ItemTemplate({{rightTemplate}});
				}
			}

			class CommentsPage : ContentPage
			{
				public CommentsPage(List<CommentModel> comments)
				{
					Content = new CollectionView().ItemsSource({|#1:comments|}).ItemTemplate({|#0:new StoryDataTemplate()|});
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(pages),
			CreateExpectedTemplateUseDiagnostic("StoryDataTemplate", "StoryModel", "CommentModel"));
	}

	// The selector gives each of these templates only stories, so this page is right and the one that lists comments is wrong
	[TestCase("ItemTemplateSelector((StoryModel story) => new StoryDataTemplate())")]
	[TestCase("ItemTemplateSelector((StoryModel story) => { return story.Title is \"A\" ? new StoryDataTemplate().Set(VisualElement.HeightRequestProperty, 40d) : otherTemplate; })")]
	[TestCase("ItemTemplate(new FuncDataTemplateSelector<StoryModel>(story => new StoryDataTemplate()))")]
	[TestCase("ItemTemplate(new TemplateSelector<object>().Case<StoryModel>(new StoryDataTemplate()))")]
	[TestCase("ItemTemplate(new TemplateSelector<StoryModel>().When(static story => story.Title is \"A\", new StoryDataTemplate().Set(VisualElement.HeightRequestProperty, 40d)))")]
	[TestCase("ItemTemplate(new TemplateSelector<StoryModel>().Default(new StoryDataTemplate()))")]
	public async Task Bind_TemplateSubclassPlacedRightInASelectorAndWrongElsewhere_ReportsTheWrongPlacement(string rightPlacement)
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#2:StoryModel|} story) => story.Title));";

		var pages = $$"""
			class StoriesPage : ContentPage
			{
				public StoriesPage(DataTemplate otherTemplate)
				{
					Content = new CollectionView().{{rightPlacement}};
				}
			}

			class CommentsPage : ContentPage
			{
				public CommentsPage(List<CommentModel> comments)
				{
					Content = new CollectionView().ItemsSource({|#1:comments|}).ItemTemplate({|#0:new StoryDataTemplate()|});
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(pages),
			CreateExpectedTemplateUseDiagnostic("StoryDataTemplate", "StoryModel", "CommentModel"));
	}

	[TestCase(".Set(VisualElement.HeightRequestProperty, 40d)")]
	[TestCase(".Bind(SemanticProperties.DescriptionProperty, BindingBase.Create(static (CommentModel comment) => comment.Title))")]
	public async Task Bind_TemplateSubclassPlacedWrongWithSetOrBind_ReportsBindingThatCannotTakeTheItems(string template)
	{
		// Arrange
		var page = newsPage.Replace("{|#2:new StoryDataTemplate()|}", "{|#2:new StoryDataTemplate()|}" + template, StringComparison.Ordinal);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(commentTemplate), CreateOtherSource(page), CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", newsPageOrigin));
	}

	[TestCase("CollectionView", "new CollectionView { ItemTemplate = {|#2:new StoryDataTemplate()|}, ItemsSource = {|#1:stories|} }")]
	[TestCase("CarouselView", "new CarouselView { ItemsSource = {|#1:stories|} }.ItemTemplate({|#2:new StoryDataTemplate()|})")]
	[TestCase("ListView", "new ListView { ItemTemplate = {|#2:new StoryDataTemplate()|}, ItemsSource = {|#1:stories|} }")]
	[TestCase("VerticalStackLayout", "new VerticalStackLayout().ItemTemplate({|#2:new StoryDataTemplate()|}).ItemsSource({|#1:stories|})")]
	public async Task Bind_EachPlacementOfATemplateSubclass_ReportsBindingThatCannotTakeTheItems(string itemsViewType, string itemsView)
	{
		// Arrange
		var page = $$"""
			class StoriesView
			{
				View Create(List<StoryModel> stories) => new ContentView { Content = {{itemsView}} };
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(commentTemplate), CreateOtherSource(page),
			CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", $"an item of the ItemsSource of the {itemsViewType} that uses StoryDataTemplate in StoriesView"));
	}

	[TestCase("BindCommand getter", "source", "new Button().BindCommand(static ({|#0:CompanyViewModel|} vm) => vm.SaveCommand!)")]
	[TestCase("BindCommand parameterGetter", "parameterSource", "new Button().BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, source: new PersonViewModel(), parameterGetter: static ({|#0:CompanyViewModel|} vm) => vm.Name)")]
	[TestCase("BindTapGesture getter", "source", "new Label().BindTapGesture(static ({|#0:CompanyViewModel|} vm) => vm.SaveCommand!)")]
	public async Task Bind_CommandAndGestureBindingsInATemplateSubclass_NameTheMethodAndGetter(string methodAndGetter, string sourceParameterName, string view)
	{
		// Arrange
		var template = $"class StoryDataTemplate() : DataTemplate(CreateView) {{ static View CreateView() => {view}; }}";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(newsPage), CreateExpectedTemplateBindingDiagnostic("CompanyViewModel", "StoryModel", newsPageOrigin, methodAndGetter, sourceParameterName));
	}

	[Test]
	public async Task Bind_TwoConstructorsShareAViewFactoryAndEachIsUsed_ReportsTheBindingOnceWithBothUses()
	{
		// Arrange
		const string template =
			"""
			class StoryDataTemplate : DataTemplate
			{
				public StoryDataTemplate() : base(() => CreateLabel(1))
				{
				}

				public StoryDataTemplate(int maxLines) : base(() => CreateLabel(maxLines))
				{
				}

				static Label CreateLabel(int maxLines) => new Label { MaxLines = maxLines }.Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Title);
			}
			""";

		const string pages =
			"""
			class NewsPage(List<StoryModel> stories)
			{
				View Top { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#2:new StoryDataTemplate()|}, ItemsSource = {|#1:stories|} } };
				View All { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#4:new StoryDataTemplate(3)|}, ItemsSource = {|#3:stories|} } };
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(pages),
			CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", newsPageOrigin).WithLocation(3).WithLocation(4));
	}

	[Test]
	public async Task Bind_GenericTemplateSubclassWithConcreteGetterType_ReportsBindingThatCannotTakeTheItems()
	{
		// Arrange
		const string template =
			"""
			class ItemTemplate<TItem>() : DataTemplate(CreateLabel)
			{
				static Label CreateLabel() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Title);
			}
			""";

		var page = newsPage.Replace("StoryDataTemplate", "ItemTemplate<StoryModel>", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(page),
			CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", "an item of the ItemsSource of the CollectionView that uses ItemTemplate<StoryModel> in NewsPage"));
	}

	[Test]
	public async Task Bind_TemplateSubclassWithItemsOfAnotherTypeInOnePlace_ReportsThatPlaceOnce()
	{
		// Arrange
		const string template =
			"""
			class StoryDataTemplate() : DataTemplate(CreateLayout)
			{
				static VerticalStackLayout CreateLayout() => new()
				{
					new Label().Bind(Label.TextProperty, static ({|#2:StoryModel|} story) => story.Title),
					new Label().Bind(Label.TextProperty, static ({|#3:StoryModel|} story) => story.Title)
				};
			}
			""";

		const string pages =
			"""
			class Pages(List<StoryModel> stories, List<CommentModel> comments)
			{
				View Stories { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories } };
				View Comments { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#0:new StoryDataTemplate()|}, ItemsSource = {|#1:comments|} } };
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(pages), CreateExpectedTemplateUseDiagnostic("StoryDataTemplate", "StoryModel", "CommentModel").WithLocation(3));
	}

	[TestCase("View Stories(List<StoryModel> stories) => new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories };", TestName = "Bind_AnotherPlaceReturnsItsItemsView_ReportsOnlyThePlaceWithTheWrongItems")]
	[TestCase("void Show(CollectionView storiesView) => storiesView.ItemTemplate = new StoryDataTemplate();", TestName = "Bind_AnotherPlaceSetsItemTemplateInAStatement_ReportsOnlyThePlaceWithTheWrongItems")]
	public async Task Bind_TemplateSubclassAlsoPlacedWhereItsItemsAreUnknown_ReportsThePlaceNotTheBinding(string otherPlacement)
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#2:StoryModel|} story) => story.Title));";
		var pages = $$"""
			class Pages(List<CommentModel> comments)
			{
				View Comments { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#0:new StoryDataTemplate()|}, ItemsSource = {|#1:comments|} } };
				{{otherPlacement}}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(pages), CreateExpectedTemplateUseDiagnostic("StoryDataTemplate", "StoryModel", "CommentModel"));
	}

	[Test]
	public async Task Bind_TemplateRootWithItsOwnBindingContext_ReportsOnlyAgainstThatContext()
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Label { BindingContext = {|#1:new PersonViewModel()|} }.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name));";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(RemoveMarkers(newsPage)), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[TestCase("static (StoryModel item) => item.Title")]
	[TestCase("static (object item) => item.ToString()")]
	[TestCase("static (INamed item) => item.Name")]
	[TestCase("static (CommentModel item) => item.Title, source: new CommentModel()")]
	[TestCase("static (CommentModel item) => item.Title, mode: BindingMode.OneWayToSource")]
	public async Task Bind_TemplateSubclassBindingThatCanTakeTheItems_ReportsNothing(string getterAndOptions)
	{
		// Arrange
		var template = $"class StoryDataTemplate() : DataTemplate(CreateLabel) {{ static Label CreateLabel() => new Label().Bind(Label.TextProperty, {getterAndOptions}); }}";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(RemoveMarkers(newsPage)));
	}

	[TestCase("class StoryDataTemplate : DataTemplate { public StoryDataTemplate() : base(CreateLabel) { LoadTemplate = static () => new Label(); } static Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); }", TestName = "Bind_ConstructorBodyReplacesLoadTemplate_ReportsNothing")]
	[TestCase("class StoryDataTemplate : DataTemplate { public StoryDataTemplate() : base(CreateLabel) { SetValue(BindableObject.BindingContextProperty, new CommentModel()); } static Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); }", TestName = "Bind_ConstructorBodySetsTheBindingContextOfEveryView_ReportsNothing")]
	[TestCase("class StoryDataTemplate : DataTemplate { public StoryDataTemplate() : this(static () => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text)) { } StoryDataTemplate(Func<object> unused) : base(static () => new Label()) { } }", TestName = "Bind_ConstructorCallsAnotherConstructorOfTheTemplate_ReportsNothing")]
	[TestCase("class StoryDataTemplate(bool isComment = false) : DataTemplate(() => CreateLabel(isComment)) { static Label CreateLabel(bool isComment) { if (isComment) { return new Label(); } return new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); } }", TestName = "Bind_ViewFactoryWithTwoReturns_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(() => Wrap(CreateLabel())) { static Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); static View Wrap(View view) => new Border { Content = view, BindingContext = new CommentModel() }; }", TestName = "Bind_ViewFactoryWhoseViewIsWrapped_ReportsNothing")]
	[TestCase("class BaseTemplate(Func<object> unused) : DataTemplate(static () => new Label()); class StoryDataTemplate() : BaseTemplate(CreateLabel) { static Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); }", TestName = "Bind_TemplateOfAnAppBaseClass_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(CreateLabel) { static Label CreateLabel() => new Label().Bind(BindableObject.BindingContextProperty, static (StoryModel story) => story.Title).Bind(Label.TextProperty, static (CommentModel item) => item.Text); }", TestName = "Bind_TemplateRootBindsItsBindingContext_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(CreateView) { static View CreateView() => new ContentView { Content = new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text) }.Bind(BindableObject.BindingContextProperty, static (StoryModel story) => story.Title); }", TestName = "Bind_ParentInTheTemplateBindsItsBindingContext_ReportsNothing")]
	[TestCase("class StoryDataTemplate(bool isComment = false) : DataTemplate(() => CreateLabel(isComment)) { static Label CreateLabel(bool isComment) => isComment ? new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text) : new Label(); }", TestName = "Bind_ViewFactoryChoosesBetweenTwoViews_ReportsNothing")]
	[TestCase("class StoryDataTemplate(bool isComment = false) : DataTemplate(isComment ? CreateComment : CreateStory) { static Label CreateComment() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); static Label CreateStory() => new Label(); }", TestName = "Bind_ConstructorChoosesBetweenTwoViewFactories_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(CreateLabel) { static Label CreateLabel() => new Label(); static Label CreateLabel(int maxLines) => new Label { MaxLines = maxLines }.Bind(Label.TextProperty, static (CommentModel item) => item.Text); }", TestName = "Bind_UnusedOverloadOfTheViewFactory_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(() => { return new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); });", TestName = "Bind_LambdaWithABlockBody_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(CreateLabel) { static Label CreateLabel() { var label = new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); return label; } }", TestName = "Bind_ViewFactoryKeepsTheViewInALocal_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(typeof(CommentCell)); class CommentCell : ViewCell { public CommentCell() => View = new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); }", TestName = "Bind_TemplateOfAViewType_ReportsNothing")]
	[TestCase("class StoryDataTemplate : DataTemplateSelector { static readonly DataTemplate commentTemplate = new(() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text)); protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => commentTemplate; }", TestName = "Bind_TemplateSelector_ReportsNothing")]
	[TestCase("class StoryDataTemplate() : DataTemplate(CreateGrid) { static Grid CreateGrid() => new() { new CommentCard().Bind(ContentView.IsVisibleProperty, static (CommentModel comment) => comment.Text.Length > 0) }; } class CommentCard : ContentView { public CommentCard() => InitializeComponent(); void InitializeComponent() => Microsoft.Maui.Controls.Xaml.Extensions.LoadFromXaml(this, typeof(CommentCard)); }", TestName = "Bind_ControlWithXamlMissingFromItsCodeInTheTemplate_ReportsNothing")]
	public async Task Bind_TemplateSubclassWhoseViewTheCodeDoesNotProve_ReportsNothing(string template)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(RemoveMarkers(newsPage)));
	}

	[TestCase("Content = new CollectionView { ItemTemplate = new StoryDataTemplate { LoadTemplate = static () => new Label() }, ItemsSource = stories };", TestName = "Bind_ObjectInitializerOnTheNewTemplate_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = Configure(new StoryDataTemplate()), ItemsSource = stories }; static DataTemplate Configure(DataTemplate template) => template;", TestName = "Bind_TemplateSubclassPassedToAHelper_ReportsNothing")]
	[TestCase("var template = new StoryDataTemplate(); Content = new CollectionView { ItemTemplate = template, ItemsSource = stories };", TestName = "Bind_TemplateSubclassInALocal_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories }.Assign(out CollectionView storiesView);", TestName = "Bind_ItemsViewOfTheTemplateSubclassIsAssignedToALocal_ReportsNothing")]
	[TestCase("CollectionView storiesView; storiesView = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories }; storiesView.ItemsSource = new List<CommentModel>(); Content = storiesView;", TestName = "Bind_ItemsViewOfTheTemplateSubclassGetsOtherItemsInALaterStatement_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = stories.Count > 0 ? new StoryDataTemplate() : new DataTemplate(() => new Label()), ItemsSource = stories };", TestName = "Bind_ConditionalItemTemplate_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories }.ItemTemplate(new DataTemplate(() => new Label()));", TestName = "Bind_SecondItemTemplate_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), IsGrouped = true, ItemsSource = stories };", TestName = "Bind_GroupedItemsOfTheTemplateSubclass_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = (IEnumerable)stories };", TestName = "Bind_UntypedItemsSourceOfTheTemplateSubclass_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = new StoryDataTemplate() }.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories, convert: static (System.Collections.ObjectModel.ObservableCollection<StoryModel>? stories) => stories ?? []);", TestName = "Bind_ConvertedItemsSourceOfTheTemplateSubclass_ReportsNothing")]
	[TestCase("Content = new CollectionView { ItemTemplate = new(), ItemsSource = stories };", TestName = "Bind_TargetTypedNewItemTemplate_ReportsNothing")]
	public async Task Bind_TemplateSubclassPlacementTheCodeDoesNotProve_ReportsNothing(string statement)
	{
		// Arrange
		var page = $"class NewsPage : ContentPage {{ public NewsPage(List<StoryModel> stories) {{ {statement} }} }}";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(RemoveMarkers(commentTemplate)), CreateOtherSource(page));
	}

	[Test]
	public async Task Bind_TemplateSubclassesInsideTemplateSubclasses_ReportsNothing()
	{
		// Arrange
		const string templates =
			"""
			class PeopleTemplate() : DataTemplate(CreateLayout)
			{
				static VerticalStackLayout CreateLayout() => new()
				{
					new Label().Bind(Label.TextProperty, static (PersonViewModel person) => person.Name),
					new CollectionView { ItemTemplate = new StoryDataTemplate() }.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel person) => person.Stories),
					new VerticalStackLayout().ItemTemplate(new StoryDataTemplate()).Bind(BindableLayout.ItemsSourceProperty, static (PersonViewModel person) => person.Stories)
				};
			}

			class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title));
			""";

		const string page = "class PeoplePage(List<EmployeeViewModel> people) { View List { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new PeopleTemplate(), ItemsSource = people } }; }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(templates), CreateOtherSource(page));
	}

	[Test]
	public async Task Bind_TwoPagesEachWithATemplateSubclassOfTheSameName_ReportsNothing()
	{
		// Arrange
		const string storiesPage = "class StoriesPage(List<StoryModel> stories) { View List { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new RowTemplate(), ItemsSource = stories } }; class RowTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)); }";
		const string commentsPage = "class CommentsPage(List<CommentModel> comments) { View List { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new RowTemplate(), ItemsSource = comments } }; class RowTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text)); }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(storiesPage), CreateOtherSource(commentsPage));
	}

	[TestCase("class CommentCards : FlexLayout { public List<StoryModel> ItemsSource { set => BindableLayout.SetItemsSource(this, value.Select(static story => new CommentModel { Text = story.Title }).ToList()); } public DataTemplate ItemTemplate { set => BindableLayout.SetItemTemplate(this, value); } }", TestName = "Bind_AppLayoutThatWrapsItsItems_ReportsNothing")]
	[TestCase("class CommentCards : CollectionView { public new List<StoryModel> ItemsSource { set => base.ItemsSource = value.Select(static story => new CommentModel { Text = story.Title }).ToList(); } }", TestName = "Bind_AppCollectionViewThatWrapsItsItems_ReportsNothing")]
	public async Task Bind_AppControlWithItsOwnItemsSource_ReportsNothing(string commentCards)
	{
		// Arrange
		const string template = "class CommentTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text));";
		var page = $"class NewsPage : ContentPage {{ public NewsPage(List<StoryModel> stories) {{ Content = new CommentCards {{ ItemTemplate = new CommentTemplate(), ItemsSource = stories }}; }} }} {commentCards}";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(page));
	}

	[TestCase(".ItemTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text))", TestName = "Bind_GeneratedItemsSourceOfAWrappingLayoutAndALambda_ReportsNothing")]
	[TestCase(".ItemTemplate(new CommentTemplate())", TestName = "Bind_GeneratedItemsSourceOfAWrappingLayoutAndATemplateSubclass_ReportsNothing")]
	public async Task Bind_GeneratedItemsSourceOfAWrappingLayout_ReportsNothing(string itemTemplateCall)
	{
		// Arrange
		var page =
			$$"""
			class NewsPage : ContentPage
			{
				public NewsPage(List<StoryModel> stories)
				{
					Content = new CommentCards().ItemsSource(stories){{itemTemplateCall}};
				}
			}

			class CommentCards : FlexLayout
			{
				public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(nameof(ItemsSource), typeof(List<StoryModel>), typeof(CommentCards),
					propertyChanged: static (cards, _, stories) => BindableLayout.SetItemsSource(cards, ((List<StoryModel>?)stories)?.Select(static story => new CommentModel { Text = story.Title }).ToList()));

				public List<StoryModel>? ItemsSource
				{
					get => (List<StoryModel>?)GetValue(ItemsSourceProperty);
					set => SetValue(ItemsSourceProperty, value);
				}
			}

			class CommentTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text));
			""";
		var source = CreateSource(page).Replace("namespace Sample;", "[assembly: GenerateMarkupExtensions(typeof(Sample.CommentCards))]\n\nnamespace Sample;", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(source, typeof(GenerateMarkupExtensionsGenerator));
	}

	[Test]
	public async Task Bind_AppLayoutThatPlacesItsItemTemplateInAnotherView_ReportsNothing()
	{
		// Arrange
		const string template = "class CommentTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text));";
		const string page =
			"""
			class NewsPage : ContentPage
			{
				public NewsPage(List<StoryModel> stories)
				{
					Content = new CommentCards { ItemTemplate = new CommentTemplate() }.ItemsSource(stories);
				}
			}

			class CommentCards : FlexLayout
			{
				public DataTemplate ItemTemplate
				{
					set => BindableLayout.SetItemTemplate(this, new DataTemplate(() => new ContentView
					{
						BindingContext = new CommentModel(),
						Content = (View)value.CreateContent()
					}));
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(page));
	}

	[Test]
	public async Task Bind_AppCollectionViewThatInheritsItsItemsSource_ReportsBindingThatCannotTakeTheItems()
	{
		// Arrange
		const string page = "class NewsPage : ContentPage { public NewsPage(List<StoryModel> stories) { Content = new StoriesView { ItemTemplate = {|#2:new StoryDataTemplate()|}, ItemsSource = {|#1:stories|} }; } } class StoriesView : CollectionView { public StoriesView() => ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem; }";

		// Act & Assert
		await VerifyAnalyzerAsync(
			CreateSource(commentTemplate),
			CreateOtherSource(page),
			CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", "an item of the ItemsSource of the StoriesView that uses StoryDataTemplate in NewsPage"));
	}

	[Test]
	public async Task Bind_TemplateSubclassForADerivedItemTypeOfTheItems_ReportsNothing()
	{
		// Arrange
		const string template = "class EmployeeTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static (EmployeeViewModel employee) => employee.Name));";
		const string page = "class PeoplePage(List<PersonViewModel> people) { View List { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new EmployeeTemplate(), ItemsSource = people } }; }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(page));
	}

	[Test]
	public async Task Bind_ItemTypeWithTheSameNameAsTheGetterType_ReportsQualifiedNames()
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:StoryModel|} story) => story.Title));";
		const string page = "class NewsPage : ContentPage { public NewsPage(List<Api.StoryModel> stories) { Content = new CollectionView { ItemTemplate = {|#2:new StoryDataTemplate()|}, ItemsSource = {|#1:stories|} }; } } static class Api { public class StoryModel; }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(page), new DiagnosticResult(TemplateBindingRule).WithLocation(0).WithLocation(1).WithLocation(2)
			.WithArguments("Bind getter", "Sample.StoryModel", "Sample.Api.StoryModel", newsPageOrigin, "source", AdviseAncestorBindingContext("StoryModel")));
	}

	[Test]
	public async Task Bind_PlaceWhoseItemTypeHasTheSameNameAsTheGetterType_ReportsQualifiedNames()
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#2:StoryModel|} story) => story.Title));";
		const string pages =
			"""
			class Pages(List<StoryModel> stories, List<Api.StoryModel> apiStories)
			{
				View Stories { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories } };
				View ApiStories { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#0:new StoryDataTemplate()|}, ItemsSource = {|#1:apiStories|} } };
			}

			static class Api { public class StoryModel; }
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(pages), CreateExpectedTemplateUseDiagnostic("StoryDataTemplate", "Sample.StoryModel", "Sample.Api.StoryModel"));
	}

	[Test]
	public async Task Bind_PlacementCallsAConstructorThatCreatesAnotherView_ReportsNothing()
	{
		// Arrange
		const string template =
			"""
			class StoryDataTemplate : DataTemplate
			{
				public StoryDataTemplate() : base(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title))
				{
				}

				public StoryDataTemplate(int maxLines) : base(() => new Label { MaxLines = maxLines }.Bind(Label.TextProperty, static (CommentModel comment) => comment.Text))
				{
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(RemoveMarkers(newsPage)));
	}

	[Test]
	public async Task Bind_PartialTemplateSubclassWithItsConstructorInAnotherFile_ReportsNothing()
	{
		// Arrange
		const string viewFactory = "partial class StoryDataTemplate { static Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text); }";
		const string constructorAndPage = "partial class StoryDataTemplate() : DataTemplate(CreateLabel); class NewsPage : ContentPage { public NewsPage(List<StoryModel> stories) { Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories }; } }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(viewFactory), CreateOtherSource(constructorAndPage));
	}

	[TestCase("class StoryDataTemplate() : DataTemplate({|CS0103:CreateLabels|}) { static Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); }")]
	[TestCase("class StoryDataTemplate() : DataTemplate({|CS1503:CreateLabel|}) { Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); }")]
	[TestCase("class StoryDataTemplate : DataTemplate { public {|CS0501:StoryDataTemplate|}() : base(CreateLabel) {|CS1002:static|} Label CreateLabel() => new Label().Bind(Label.TextProperty, static (CommentModel item) => item.Text); }")]
	public async Task Bind_TemplateSubclassThatDoesNotCompile_ReportsNothing(string template)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(template), CreateOtherSource(RemoveMarkers(newsPage)));
	}

	[Test]
	public async Task Bind_HundredTemplateSubclassesWithMatchingItems_ReportsNothing()
	{
		// Arrange
		var templates = string.Concat(Enumerable.Range(0, 100).Select(static index =>
			$$"""
			class StoryTemplate{{index}}() : DataTemplate(CreateGrid)
			{
				static Grid CreateGrid() => new()
				{
					Children =
					{
						new Label().Row(0).Bind(Label.TextProperty, static (StoryModel story) => story.Title, mode: BindingMode.OneTime),
						new Label().Row(1).Bind(Label.TextProperty, static (StoryModel story) => story.Title)
					}
				};
			}

			"""));

		var pages = string.Concat(Enumerable.Range(0, 100).Select(static index =>
			$$"""
			class Page{{index}} : ContentPage
			{
				public Page{{index}}()
				{
					Content = new CollectionView()
						.ItemTemplate(new StoryTemplate{{index}}())
						.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories);
				}
			}

			"""));

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(templates), CreateOtherSource(pages));
	}

	[Test]
	public async Task CodeFix_TemplateSubclassBinding_ChangesTypeInTheTemplateFile()
	{
		// Arrange
		var fixedTemplate = RemoveMarkers(commentTemplate).Replace("CommentModel", "StoryModel", StringComparison.Ordinal);

		// Act & Assert
		await VerifyCompilationEndCodeFixAsync(CreateSource(commentTemplate), CreateOtherSource(newsPage), [CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", newsPageOrigin)], CreateSource(fixedTemplate));
	}

	[Test]
	public async Task CodeFix_TemplateSubclassWithThePagesCommand_PassesTheRelativeSource()
	{
		// Arrange
		const string template =
			"""
			class StoryDataTemplate() : DataTemplate(CreateButton)
			{
				static Button CreateButton() => new Button().BindCommand(static ({|#0:PersonViewModel|} vm) => vm.SaveCommand!, parameterGetter: static (StoryModel story) => story);
			}
			""";

		var fixedTemplate = RemoveMarkers(template).Replace("=> story)", "=> story, source: Relative.AncestorBindingContext<PersonViewModel>())", StringComparison.Ordinal);
		var expected = CreateExpectedTemplateBindingDiagnostic("PersonViewModel", "StoryModel", newsPageOrigin, "BindCommand getter");

		// Act & Assert
		await VerifyCompilationEndCodeFixAsync(CreateSource(template), CreateOtherSource(newsPage), [expected], CreateSource(fixedTemplate));
	}

	[Test]
	public async Task CodeFix_TwoWrongBindingsInATemplateSubclass_FixAllChangesBoth()
	{
		// Arrange
		const string template =
			"""
			class StoryDataTemplate() : DataTemplate(CreateGrid)
			{
				static Grid CreateGrid() => new()
				{
					Children =
					{
						new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} item) => item.Title),
						new Label().Bind(Label.TextProperty, static ({|#3:CommentModel|} item) => item.Title)
					}
				};
			}
			""";

		var fixedTemplate = RemoveMarkers(template).Replace("CommentModel", "StoryModel", StringComparison.Ordinal);

		DiagnosticResult[] expected =
		[
			CreateExpectedTemplateBindingDiagnostic("CommentModel", "StoryModel", newsPageOrigin),
			new DiagnosticResult(TemplateBindingRule).WithLocation(3).WithLocation(1).WithLocation(2).WithArguments("Bind getter", "CommentModel", "StoryModel", newsPageOrigin, "source", AdviseAncestorBindingContext("CommentModel"))
		];

		// Act & Assert
		await VerifyCompilationEndCodeFixAsync(CreateSource(template), CreateOtherSource(newsPage), expected, CreateSource(fixedTemplate));
	}

	[Test]
	public async Task CodeFix_TemplateSubclassWithItemsOfTwoTypesThatNeverFit_PassesTheRelativeSource()
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:HeaderInfo|} item) => item.ToString()));";
		const string pages =
			"""
			class NewsPage(List<StoryModel> stories, List<CommentModel> comments)
			{
				View Stories { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#2:new StoryDataTemplate()|}, ItemsSource = {|#1:stories|} } };
				View Comments { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#4:new StoryDataTemplate()|}, ItemsSource = {|#3:comments|} } };
			}
			""";

		var fixedTemplate = RemoveMarkers(template).Replace("item.ToString()", "item.ToString(), source: Relative.AncestorBindingContext<HeaderInfo>()", StringComparison.Ordinal);

		// Act & Assert
		await VerifyCompilationEndCodeFixAsync(CreateSource(template), CreateOtherSource(pages),
			[CreateExpectedTemplateBindingDiagnostic("HeaderInfo", "StoryModel", newsPageOrigin).WithLocation(3).WithLocation(4)], CreateSource(fixedTemplate));
	}

	[Test]
	public async Task CodeFix_SharedTemplateSubclassWithThePagesCommand_PassesTheRelativeSource()
	{
		// Arrange
		const string template = "class StoryDataTemplate() : DataTemplate(() => new Button().BindCommand(static ({|#0:PersonViewModel|} vm) => vm.SaveCommand!));";
		const string pages =
			"""
			class NewsPage(List<StoryModel> stories, List<CommentModel> comments)
			{
				View Stories { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#2:new StoryDataTemplate()|}, ItemsSource = {|#1:stories|} } };
				View Comments { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#4:new StoryDataTemplate()|}, ItemsSource = {|#3:comments|} } };
			}
			""";

		var fixedTemplate = RemoveMarkers(template).Replace("vm.SaveCommand!", "vm.SaveCommand!, source: Relative.AncestorBindingContext<PersonViewModel>()", StringComparison.Ordinal);
		var expected = CreateExpectedTemplateBindingDiagnostic("PersonViewModel", "StoryModel", newsPageOrigin, "BindCommand getter").WithLocation(3).WithLocation(4);

		// Act & Assert
		await VerifyCompilationEndCodeFixAsync(CreateSource(template), CreateOtherSource(pages), [expected], CreateSource(fixedTemplate));
	}

	[Test]
	public async Task CodeFix_PlaceThatGivesATemplateSubclassTheWrongItems_OffersNoFix()
	{
		// Arrange
		var template = CreateOtherSource("class StoryDataTemplate() : DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#2:StoryModel|} item) => item.Title));");
		var pages = CreateSource(
			"""
			class Pages(List<StoryModel> stories, List<CommentModel> comments)
			{
				View Stories { get; } = new ContentView { Content = new CollectionView { ItemTemplate = new StoryDataTemplate(), ItemsSource = stories } };
				View Comments { get; } = new ContentView { Content = new CollectionView { ItemTemplate = {|#0:new StoryDataTemplate()|}, ItemsSource = {|#1:comments|} } };
			}
			""");

		// Act & Assert
		await VerifyCompilationEndCodeFixAsync(pages, template, [CreateExpectedTemplateUseDiagnostic("StoryDataTemplate", "StoryModel", "CommentModel")], pages);
	}

	static DiagnosticResult CreateExpectedTemplateBindingDiagnostic(string getterType, string itemType, string origin, string methodAndGetter = "Bind getter", string sourceParameterName = "source")
		=> new DiagnosticResult(TemplateBindingRule).WithLocation(0).WithLocation(1).WithLocation(2).WithArguments(methodAndGetter, getterType, itemType, origin, sourceParameterName, AdviseAncestorBindingContext(getterType));

	static DiagnosticResult CreateExpectedTemplateUseDiagnostic(string templateType, string getterType, string itemType)
		=> new DiagnosticResult(TemplateUseRule).WithLocation(0).WithLocation(1).WithLocation(2).WithArguments(templateType, "Bind getter", getterType, "CollectionView", itemType);

	static string RemoveMarkers(string source)
		=> Regex.Replace(source, @"\{\|#\d+:|\|\}", string.Empty);
}